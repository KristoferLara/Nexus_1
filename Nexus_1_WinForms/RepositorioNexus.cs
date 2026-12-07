using System;
using System.Collections.Concurrent;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Data.SqlClient;

namespace WinForms
{
    /// <summary>
    /// Persistencia en SQL Server. Las escrituras (Guardar, Evento, Iniciar, Retomar) NO bloquean el juego:
    /// se encolan y un hilo de segundo plano las ejecuta. Las lecturas (Buscar, LeerHistoria) son directas
    /// y no esperan a la inicializacion ni a un lock compartido.
    /// </summary>
    public sealed class RepositorioNexus : IPersistencia, IPersistenciaHistoria
    {
        const string NombreBd = "NEXUS_DB";
        const string RecursoEsquema = "NEXUS_DB.sql";
        const string ServidorPorDefecto = @".\SQLEXPRESS";
        const string VariableServidor = "NEXUS_SQL_SERVER";
        const int ErrorBaseInexistente = 4060;
        const int TrabajosPorLote = 32;
        const int EsperaLecturaMs = 600;
        const int EsperaCierreMs = 6000;

        // ---------------------------------------------------------------
        //  SQL de guardado: un unico lote (una sola ida al servidor) para estado,
        //  misiones (OPENJSON), historia e inventario.
        // ---------------------------------------------------------------

        const string SqlEstado =
            "UPDATE dbo.Partidas SET Estado = @estado, FechaActualizacion = SYSDATETIME(), " +
            "FechaFin = CASE WHEN @cerrada = 1 THEN SYSDATETIME() ELSE NULL END, " +
            "Energia = @energia, Estabilidad = @estabilidad, Vida = @vida, Poder = @poder, Experiencia = @experiencia, " +
            "TurnosCapacidad = @turnos, TieneArma = @arma, MisionIndice = @mision, " +
            "BaseFila = @baseFila, BaseColumna = @baseColumna, Tick = @tick{HISTORIA} " +
            "WHERE PartidaId = @partida; ";

        const string SqlHistoria =
            ", Acto = @acto, ReinoActual = @reino, ReinosMascara = @mascara, " +
            "NodosGenesis = @genesis, NodosOmega = @omega, IntroIris = @intro";

        const string SqlMisiones =
            "UPDATE pm SET ObjetivoCumplido = j.Objetivo, Completada = j.Completada, " +
            "FechaObjetivo = CASE WHEN j.Objetivo = 1 AND pm.FechaObjetivo IS NULL THEN SYSDATETIME() ELSE pm.FechaObjetivo END, " +
            "FechaCompletada = CASE WHEN j.Completada = 1 AND pm.FechaCompletada IS NULL THEN SYSDATETIME() ELSE pm.FechaCompletada END " +
            "FROM dbo.ProgresoMisiones pm " +
            "INNER JOIN dbo.Misiones m ON m.MisionId = pm.MisionId " +
            "INNER JOIN OPENJSON(@misiones) WITH (Orden INT '$.o', Objetivo BIT '$.ob', Completada BIT '$.c') j ON j.Orden = m.Orden " +
            "WHERE pm.PartidaId = @partida; ";

        const string SqlInventario =
            "UPDATE inv SET Cantidad = @cantidad FROM dbo.Inventario inv " +
            "INNER JOIN dbo.Items it ON it.ItemId = inv.ItemId WHERE inv.PartidaId = @partida AND it.Codigo = 'BOTIQUIN'; " +
            "IF @@ROWCOUNT = 0 INSERT INTO dbo.Inventario (PartidaId, ItemId, Cantidad) " +
            "SELECT @partida, ItemId, @cantidad FROM dbo.Items WHERE Codigo = 'BOTIQUIN'";

        /// <summary>Copia inmutable del estado, tomada en el hilo de juego para escribirla despues en el de fondo.</summary>
        sealed class Instantanea
        {
            public string Estado;
            public int Energia, Estabilidad, Vida, Poder, Experiencia, TurnosCapacidad, Recursos;
            public bool TieneArma;
            public int MisionIndice, BaseFila, BaseColumna;
            public long Tick;
            public string MisionesJson;
            public ProgresoHistoria Historia;
            public string Nombre, Clase;
        }

        readonly string servidor;
        readonly BlockingCollection<Action<SqlConnection, SqlTransaction>> cola =
            new BlockingCollection<Action<SqlConnection, SqlTransaction>>(new ConcurrentQueue<Action<SqlConnection, SqlTransaction>>());
        readonly object esperaCola = new object();

        Thread hilo;
        int inicializando;
        volatile bool disponible;
        volatile bool historiaLista;
        volatile string ultimoError;
        int pendientes;

        // Guardado "ultimo gana": si se piden varios Guardar seguidos solo se escribe el mas reciente.
        Instantanea guardadoPendiente;
        int marcadorEncolado;

        // Solo lo toca el hilo de fondo.
        long partidaId;

        public RepositorioNexus() : this(null)
        {
        }

        public RepositorioNexus(string servidor)
        {
            this.servidor = !string.IsNullOrWhiteSpace(servidor)
                ? servidor
                : Environment.GetEnvironmentVariable(VariableServidor) ?? ServidorPorDefecto;
        }

        public bool Disponible { get { return disponible; } }
        public string UltimoError { get { return ultimoError; } }

        // ---------------------------------------------------------------
        //  INICIALIZACION (no usa locks compartidos: Buscar no queda bloqueado)
        // ---------------------------------------------------------------

        public void Inicializar()
        {
            if (Interlocked.Exchange(ref inicializando, 1) != 0) return;

            try
            {
                if (!EsquemaListo()) CrearEsquema();
                disponible = true;
                AsegurarMigraciones();
                IniciarHilo();
            }
            catch (Exception ex)
            {
                Registrar(ex);
            }
        }

        void AsegurarMigraciones()
        {
            string[] lotes =
            {
                "IF COL_LENGTH(N'dbo.Partidas', N'Acto') IS NULL ALTER TABLE dbo.Partidas ADD " +
                "Acto INT NOT NULL CONSTRAINT DF_Partidas_Acto DEFAULT 0, " +
                "ReinoActual INT NOT NULL CONSTRAINT DF_Partidas_ReinoActual DEFAULT 0, " +
                "ReinosMascara INT NOT NULL CONSTRAINT DF_Partidas_ReinosMascara DEFAULT 1, " +
                "NodosGenesis INT NOT NULL CONSTRAINT DF_Partidas_NodosGenesis DEFAULT 0, " +
                "NodosOmega INT NOT NULL CONSTRAINT DF_Partidas_NodosOmega DEFAULT 0, " +
                "IntroIris BIT NOT NULL CONSTRAINT DF_Partidas_IntroIris DEFAULT 0",

                "DECLARE @sql NVARCHAR(MAX) = N''; " +
                "SELECT @sql += N'ALTER TABLE dbo.EventosPartida DROP CONSTRAINT ' + QUOTENAME(name) + N';' " +
                "FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.EventosPartida') " +
                "AND definition LIKE N'%TipoEvento%'; " +
                "IF LEN(@sql) > 0 EXEC sys.sp_executesql @sql"
            };

            try
            {
                using (SqlConnection con = Abrir(NombreBd))
                {
                    foreach (string lote in lotes)
                        using (var cmd = new SqlCommand(lote, con))
                        {
                            cmd.CommandTimeout = 30;
                            cmd.ExecuteNonQuery();
                        }
                }
                historiaLista = true;
            }
            catch (Exception ex)
            {
                Registrar(ex);
            }

            // Catalogo: elementos nuevos de slime y textos de mision por zona (bases creadas con la version anterior).
            try
            {
                using (SqlConnection con = Abrir(NombreBd))
                using (var cmd = new SqlCommand(SqlCatalogoElementos, con))
                {
                    cmd.CommandTimeout = 30;
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                Registrar(ex);
            }
        }

        const string SqlCatalogoElementos =
            "INSERT INTO dbo.TiposEnemigo (Codigo, Nombre, VidaMaxima) " +
            "SELECT v.Codigo, v.Nombre, 25 FROM (VALUES " +
            "('ELECTRICIDAD', N'Electricidad'), ('ROCA', N'Roca'), ('VAPOR', N'Vapor')) AS v(Codigo, Nombre) " +
            "WHERE NOT EXISTS (SELECT 1 FROM dbo.TiposEnemigo t WHERE t.Codigo = v.Codigo); " +
            "UPDATE dbo.Misiones SET Descripcion = N'Derrota a un slime LÍQUIDO en la Pradera.', " +
            "Consejo = N'Este slime reduce el daño de tus ataques. Golpea sin pausa antes de que te desgaste.' WHERE Codigo = 'MISION_01'; " +
            "UPDATE dbo.Misiones SET Descripcion = N'Derrota a un slime de FUEGO en las Ruinas.', " +
            "Consejo = N'Este slime golpea más fuerte al contacto. Mantén la distancia y esquiva sus saltos.' WHERE Codigo = 'MISION_02'; " +
            "UPDATE dbo.Misiones SET Descripcion = N'Derrota a un slime de VENENO en el Lago.', " +
            "Consejo = N'El contacto con este slime te drena vida extra. No te quedes cerca de él.' WHERE Codigo = 'MISION_03'";

        // ---------------------------------------------------------------
        //  LECTURAS (directas, sin cola)
        // ---------------------------------------------------------------

        public ProgresoHistoria LeerHistoria(long partida)
        {
            if (!historiaLista) return null;

            ProgresoHistoria progreso = null;
            Leer(con =>
            {
                using (SqlCommand cmd = Comando(con, null,
                    "SELECT Acto, ReinoActual, ReinosMascara, NodosGenesis, NodosOmega, IntroIris FROM dbo.Partidas WHERE PartidaId = @partida",
                    Parametro("@partida", SqlDbType.BigInt, partida)))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return;

                    progreso = new ProgresoHistoria
                    {
                        Acto = Convert.ToInt32(r["Acto"]),
                        Reino = Convert.ToInt32(r["ReinoActual"]),
                        ReinosMascara = Convert.ToInt32(r["ReinosMascara"]),
                        NodosGenesis = Convert.ToInt32(r["NodosGenesis"]),
                        NodosOmega = Convert.ToInt32(r["NodosOmega"]),
                        IntroIris = Convert.ToBoolean(r["IntroIris"])
                    };
                }
            });
            return progreso;
        }

        public PartidaGuardada Buscar(string nombre)
        {
            PartidaGuardada encontrada = null;
            Leer(con => encontrada = LeerPartida(con, nombre));
            return encontrada;
        }

        /// <summary>Ejecuta una lectura con su propia conexion. Si la BD aun no esta lista, no espera: devuelve sin datos.</summary>
        void Leer(Action<SqlConnection> lectura)
        {
            if (!disponible) return;

            EsperarEscriturasPendientes(EsperaLecturaMs);   // que lo recien guardado ya sea visible

            try
            {
                using (SqlConnection con = Abrir(NombreBd))
                    lectura(con);
            }
            catch (Exception ex)
            {
                Registrar(ex);
            }
        }

        void EsperarEscriturasPendientes(int maximoMs)
        {
            var reloj = Stopwatch.StartNew();
            lock (esperaCola)
            {
                while (Volatile.Read(ref pendientes) > 0)
                {
                    int restante = maximoMs - (int)reloj.ElapsedMilliseconds;
                    if (restante <= 0) return;
                    Monitor.Wait(esperaCola, restante);
                }
            }
        }

        // ---------------------------------------------------------------
        //  ESCRITURAS (encoladas)
        // ---------------------------------------------------------------

        public void Iniciar(Juego juego)
        {
            if (!disponible) return;

            Instantanea s = Capturar(juego, EstadoPartida.Activa);
            Encolar((con, tx) =>
            {
                object existente = Escalar(con, tx,
                    "SELECT TOP (1) CadeteId FROM dbo.Cadetes WHERE Nombre = @nombre AND Activo = 1 ORDER BY CadeteId",
                    Parametro("@nombre", SqlDbType.NVarChar, s.Nombre, 20));

                long cadeteId = existente != null
                    ? Convert.ToInt64(existente)
                    : Convert.ToInt64(Escalar(con, tx,
                        "INSERT INTO dbo.Cadetes (Nombre) OUTPUT INSERTED.CadeteId VALUES (@nombre)",
                        Parametro("@nombre", SqlDbType.NVarChar, s.Nombre, 20)));

                long nueva = Convert.ToInt64(Escalar(con, tx,
                    "INSERT INTO dbo.Partidas (CadeteId, ClaseId) OUTPUT INSERTED.PartidaId " +
                    "SELECT @cadete, ClaseId FROM dbo.ClasesCadete WHERE Codigo = @clase",
                    Parametro("@cadete", SqlDbType.BigInt, cadeteId),
                    Parametro("@clase", SqlDbType.VarChar, s.Clase, 20)));

                NoConsulta(con, tx,
                    "INSERT INTO dbo.ProgresoMisiones (PartidaId, MisionId) SELECT @partida, MisionId FROM dbo.Misiones WHERE Activa = 1",
                    Parametro("@partida", SqlDbType.BigInt, nueva));

                partidaId = nueva;
                EscribirEstado(con, tx, s);
                InsertarEvento(con, tx, nueva, "INICIO", "Cadete " + s.Nombre + " · " + s.Clase);
            });
        }

        public void Retomar(PartidaGuardada partida)
        {
            if (!disponible) return;

            long id = partida.PartidaId;
            string nombre = partida.Nombre;
            Encolar((con, tx) =>
            {
                partidaId = id;
                InsertarEvento(con, tx, id, "RETOMADA", "Partida retomada por " + nombre);
            });
        }

        public void Guardar(Juego juego, string estado)
        {
            if (!disponible) return;

            Volatile.Write(ref guardadoPendiente, Capturar(juego, estado));

            // Un solo marcador en cola por rafaga de guardados; al ejecutarse toma el estado mas reciente.
            if (Interlocked.Exchange(ref marcadorEncolado, 1) != 0) return;

            Encolar((con, tx) =>
            {
                Volatile.Write(ref marcadorEncolado, 0);
                Instantanea s = Interlocked.Exchange(ref guardadoPendiente, null);
                if (s != null && partidaId != 0) EscribirEstado(con, tx, s);
            });
        }

        public void Evento(string tipo, string descripcion)
        {
            if (!disponible) return;
            Encolar((con, tx) =>
            {
                if (partidaId != 0) InsertarEvento(con, tx, partidaId, tipo, descripcion);
            });
        }

        static Instantanea Capturar(Juego juego, string estado)
        {
            Cadete cadete = juego.Cadete;
            var json = new StringBuilder("[");
            for (int i = 0; i < juego.Misiones.Count; i++)
            {
                Mision m = juego.Misiones[i];
                if (i > 0) json.Append(',');
                json.Append("{\"o\":").Append(i + 1)
                    .Append(",\"ob\":").Append(m.ObjetivoCumplido ? 1 : 0)
                    .Append(",\"c\":").Append(m.Completada ? 1 : 0).Append('}');
            }
            json.Append(']');

            return new Instantanea
            {
                Estado = estado,
                Nombre = cadete.Nombre,
                Clase = juego.TipoPersonaje,
                Energia = cadete.Energia,
                Estabilidad = cadete.Estabilidad,
                Vida = cadete.Vida,
                Poder = cadete.Poder,
                Experiencia = cadete.Experiencia,
                TurnosCapacidad = cadete.TurnosCapacidad,
                Recursos = cadete.Recursos,
                TieneArma = juego.TieneArma,
                MisionIndice = juego.MisionIndice,
                BaseFila = juego.BFila,
                BaseColumna = juego.BCol,
                Tick = juego.Tick,
                MisionesJson = json.ToString(),
                Historia = juego.CapturarHistoria()
            };
        }

        // ---------------------------------------------------------------
        //  HILO DE FONDO
        // ---------------------------------------------------------------

        void IniciarHilo()
        {
            hilo = new Thread(Bucle) { IsBackground = true, Name = "NEXUS-BD" };
            hilo.Start();
        }

        void Encolar(Action<SqlConnection, SqlTransaction> trabajo)
        {
            Interlocked.Increment(ref pendientes);
            try
            {
                cola.Add(trabajo);
            }
            catch (InvalidOperationException)
            {
                // La cola ya se cerro (la aplicacion esta terminando).
                TerminoTrabajo();
            }
        }

        void TerminoTrabajo()
        {
            Interlocked.Decrement(ref pendientes);
            lock (esperaCola) Monitor.PulseAll(esperaCola);
        }

        void Bucle()
        {
            var lote = new System.Collections.Generic.List<Action<SqlConnection, SqlTransaction>>(TrabajosPorLote);

            foreach (var primero in cola.GetConsumingEnumerable())
            {
                lote.Clear();
                lote.Add(primero);

                Action<SqlConnection, SqlTransaction> otro;
                while (lote.Count < TrabajosPorLote && cola.TryTake(out otro))
                    lote.Add(otro);

                EjecutarLote(lote);
            }
        }

        /// <summary>Una sola conexion por lote de trabajos; cada trabajo en su propia transaccion.</summary>
        void EjecutarLote(System.Collections.Generic.List<Action<SqlConnection, SqlTransaction>> lote)
        {
            SqlConnection con = null;
            try
            {
                con = Abrir(NombreBd);
            }
            catch (Exception ex)
            {
                disponible = false;
                Registrar(ex);
            }

            foreach (var trabajo in lote)
            {
                try
                {
                    if (con != null)
                    {
                        using (SqlTransaction tx = con.BeginTransaction())
                        {
                            try
                            {
                                trabajo(con, tx);
                                tx.Commit();
                            }
                            catch
                            {
                                try { tx.Rollback(); } catch { }
                                throw;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Registrar(ex);
                }
                finally
                {
                    TerminoTrabajo();
                }
            }

            if (con != null) con.Dispose();
        }

        /// <summary>Espera a que se escriba lo pendiente y detiene el hilo. Llamar al cerrar la aplicacion.</summary>
        public void Detener()
        {
            cola.CompleteAdding();
            Thread t = hilo;
            if (t != null && t.IsAlive) t.Join(EsperaCierreMs);
        }

        // ---------------------------------------------------------------
        //  SENTENCIAS
        // ---------------------------------------------------------------

        void EscribirEstado(SqlConnection con, SqlTransaction tx, Instantanea s)
        {
            bool cerrada = s.Estado == EstadoPartida.Finalizada || s.Estado == EstadoPartida.Derrota;
            bool conHistoria = historiaLista;

            string sql = SqlEstado.Replace("{HISTORIA}", conHistoria ? SqlHistoria : "") + SqlMisiones + SqlInventario;

            using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.CommandTimeout = 10;
                P(cmd, "@estado", SqlDbType.VarChar, s.Estado, 15);
                P(cmd, "@cerrada", SqlDbType.Bit, cerrada);
                P(cmd, "@energia", SqlDbType.TinyInt, (byte)s.Energia);
                P(cmd, "@estabilidad", SqlDbType.TinyInt, (byte)s.Estabilidad);
                P(cmd, "@vida", SqlDbType.TinyInt, (byte)s.Vida);
                P(cmd, "@poder", SqlDbType.TinyInt, (byte)s.Poder);
                P(cmd, "@experiencia", SqlDbType.Int, s.Experiencia);
                P(cmd, "@turnos", SqlDbType.TinyInt, (byte)s.TurnosCapacidad);
                P(cmd, "@arma", SqlDbType.Bit, s.TieneArma);
                P(cmd, "@mision", SqlDbType.TinyInt, (byte)s.MisionIndice);
                P(cmd, "@baseFila", SqlDbType.SmallInt, (short)s.BaseFila);
                P(cmd, "@baseColumna", SqlDbType.SmallInt, (short)s.BaseColumna);
                P(cmd, "@tick", SqlDbType.BigInt, s.Tick);
                P(cmd, "@partida", SqlDbType.BigInt, partidaId);
                P(cmd, "@misiones", SqlDbType.NVarChar, s.MisionesJson, -1);
                P(cmd, "@cantidad", SqlDbType.Int, s.Recursos);

                if (conHistoria)
                {
                    ProgresoHistoria h = s.Historia;
                    P(cmd, "@acto", SqlDbType.Int, h.Acto);
                    P(cmd, "@reino", SqlDbType.Int, h.Reino);
                    P(cmd, "@mascara", SqlDbType.Int, h.ReinosMascara);
                    P(cmd, "@genesis", SqlDbType.Int, h.NodosGenesis);
                    P(cmd, "@omega", SqlDbType.Int, h.NodosOmega);
                    P(cmd, "@intro", SqlDbType.Bit, h.IntroIris);
                }

                cmd.ExecuteNonQuery();
            }
        }

        static void InsertarEvento(SqlConnection con, SqlTransaction tx, long partida, string tipo, string descripcion)
        {
            NoConsulta(con, tx,
                "INSERT INTO dbo.EventosPartida (PartidaId, TipoEvento, Descripcion) VALUES (@partida, @tipo, @descripcion)",
                Parametro("@partida", SqlDbType.BigInt, partida),
                Parametro("@tipo", SqlDbType.VarChar, Recortar(tipo, 30), 30),
                Parametro("@descripcion", SqlDbType.NVarChar, Recortar(descripcion, 500), 500));
        }

        static PartidaGuardada LeerPartida(SqlConnection con, string nombre)
        {
            PartidaGuardada partida = null;

            using (SqlCommand cmd = Comando(con, null,
                "SELECT TOP (1) p.PartidaId, c.Nombre, cc.Codigo AS Clase, p.FechaActualizacion, p.Energia, p.Estabilidad, " +
                "p.Vida, p.Poder, p.Experiencia, p.TurnosCapacidad, p.TieneArma, p.MisionIndice, " +
                "p.BaseFila, p.BaseColumna " +
                "FROM dbo.Partidas p " +
                "INNER JOIN dbo.Cadetes c ON c.CadeteId = p.CadeteId " +
                "INNER JOIN dbo.ClasesCadete cc ON cc.ClaseId = p.ClaseId " +
                "WHERE c.Nombre = @nombre AND c.Activo = 1 AND p.Estado IN ('ACTIVA', 'PAUSADA') AND p.Vida > 0 " +
                "ORDER BY p.FechaActualizacion DESC, p.PartidaId DESC",
                Parametro("@nombre", SqlDbType.NVarChar, nombre, 20)))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                if (!r.Read()) return null;

                partida = new PartidaGuardada
                {
                    PartidaId = Convert.ToInt64(r["PartidaId"]),
                    Nombre = Convert.ToString(r["Nombre"]),
                    Clase = Convert.ToString(r["Clase"]),
                    FechaActualizacion = Convert.ToDateTime(r["FechaActualizacion"]),
                    Energia = Convert.ToInt32(r["Energia"]),
                    Estabilidad = Convert.ToInt32(r["Estabilidad"]),
                    Vida = Convert.ToInt32(r["Vida"]),
                    Poder = Convert.ToInt32(r["Poder"]),
                    Experiencia = Convert.ToInt32(r["Experiencia"]),
                    TurnosCapacidad = Convert.ToInt32(r["TurnosCapacidad"]),
                    TieneArma = Convert.ToBoolean(r["TieneArma"]),
                    MisionIndice = Convert.ToInt32(r["MisionIndice"]),
                    BaseFila = Convert.ToInt32(r["BaseFila"]),
                    BaseColumna = Convert.ToInt32(r["BaseColumna"])
                };
            }

            partida.Botiquines = Convert.ToInt32(Escalar(con, null,
                "SELECT ISNULL(SUM(i.Cantidad), 0) FROM dbo.Inventario i " +
                "INNER JOIN dbo.Items it ON it.ItemId = i.ItemId WHERE i.PartidaId = @partida AND it.Codigo = 'BOTIQUIN'",
                Parametro("@partida", SqlDbType.BigInt, partida.PartidaId)));

            using (SqlCommand cmd = Comando(con, null,
                "SELECT m.Orden, pm.ObjetivoCumplido, pm.Completada FROM dbo.ProgresoMisiones pm " +
                "INNER JOIN dbo.Misiones m ON m.MisionId = pm.MisionId WHERE pm.PartidaId = @partida ORDER BY m.Orden",
                Parametro("@partida", SqlDbType.BigInt, partida.PartidaId)))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    partida.Misiones.Add(new MisionGuardada
                    {
                        Orden = Convert.ToInt32(r["Orden"]),
                        ObjetivoCumplido = Convert.ToBoolean(r["ObjetivoCumplido"]),
                        Completada = Convert.ToBoolean(r["Completada"])
                    });
                }
            }

            return partida;
        }

        // ---------------------------------------------------------------
        //  ESQUEMA Y CONEXION
        // ---------------------------------------------------------------

        bool EsquemaListo()
        {
            try
            {
                using (SqlConnection con = Abrir(NombreBd))
                using (var cmd = new SqlCommand("SELECT OBJECT_ID(N'dbo.Partidas')", con))
                {
                    object id = cmd.ExecuteScalar();
                    return id != null && id != DBNull.Value;
                }
            }
            catch (SqlException ex) when (ex.Number == ErrorBaseInexistente)
            {
                return false;
            }
        }

        void CrearEsquema()
        {
            using (SqlConnection con = Abrir("master"))
            {
                foreach (string lote in DividirLotes(LeerEsquema()))
                {
                    using (var cmd = new SqlCommand(lote, con))
                    {
                        cmd.CommandTimeout = 90;
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        static string LeerEsquema()
        {
            using (Stream flujo = Assembly.GetExecutingAssembly().GetManifestResourceStream(RecursoEsquema))
            {
                if (flujo == null) throw new FileNotFoundException("Falta el recurso embebido " + RecursoEsquema);
                using (var lector = new StreamReader(flujo))
                    return lector.ReadToEnd();
            }
        }

        internal static string[] DividirLotes(string script)
        {
            string normalizado = script.Replace("\r\n", "\n");
            string[] partes = Regex.Split(normalizado, @"^[ \t]*GO[ \t]*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            return Array.FindAll(partes, p => !string.IsNullOrWhiteSpace(p));
        }

        SqlConnection Abrir(string baseDeDatos)
        {
            var cadena = new SqlConnectionStringBuilder
            {
                DataSource = servidor,
                InitialCatalog = baseDeDatos,
                IntegratedSecurity = true,
                ConnectTimeout = 3,
                TrustServerCertificate = true,
                ApplicationName = "NEXUS"
            };

            var con = new SqlConnection(cadena.ConnectionString);
            try
            {
                con.Open();
                return con;
            }
            catch
            {
                con.Dispose();
                throw;
            }
        }

        void Registrar(Exception ex)
        {
            ultimoError = ex.Message;
            Debug.WriteLine("NEXUS BD: " + ex);
        }

        // ---------------------------------------------------------------
        //  PARAMETROS TIPADOS (sin AddWithValue)
        // ---------------------------------------------------------------

        static SqlParameter Parametro(string nombre, SqlDbType tipo, object valor, int tamano = 0)
        {
            var p = tamano != 0 ? new SqlParameter(nombre, tipo, tamano) : new SqlParameter(nombre, tipo);
            p.Value = valor ?? DBNull.Value;
            return p;
        }

        static void P(SqlCommand cmd, string nombre, SqlDbType tipo, object valor, int tamano = 0)
        {
            cmd.Parameters.Add(Parametro(nombre, tipo, valor, tamano));
        }

        static SqlCommand Comando(SqlConnection con, SqlTransaction tx, string sql, params SqlParameter[] parametros)
        {
            var cmd = new SqlCommand(sql, con, tx);
            cmd.CommandTimeout = 10;
            if (parametros.Length > 0) cmd.Parameters.AddRange(parametros);
            return cmd;
        }

        static int NoConsulta(SqlConnection con, SqlTransaction tx, string sql, params SqlParameter[] parametros)
        {
            using (SqlCommand cmd = Comando(con, tx, sql, parametros))
                return cmd.ExecuteNonQuery();
        }

        static object Escalar(SqlConnection con, SqlTransaction tx, string sql, params SqlParameter[] parametros)
        {
            using (SqlCommand cmd = Comando(con, tx, sql, parametros))
            {
                object valor = cmd.ExecuteScalar();
                return valor == DBNull.Value ? null : valor;
            }
        }

        static string Recortar(string texto, int maximo)
        {
            if (string.IsNullOrEmpty(texto)) return "";
            return texto.Length <= maximo ? texto : texto.Substring(0, maximo);
        }
    }
}