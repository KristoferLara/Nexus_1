using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace WinForms
{
    public sealed class RepositorioNexus : IPersistencia
    {
        const string NombreBd = "NEXUS_DB";
        const string RecursoEsquema = "NEXUS_DB.sql";
        const string ServidorPorDefecto = @".\SQLEXPRESS";
        const string VariableServidor = "NEXUS_SQL_SERVER";
        const int ErrorBaseInexistente = 4060;

        readonly object bloqueo = new object();
        readonly string servidor;
        bool inicializado;
        long partidaId;
        long combateId;
        int vidaJugadorInicio;
        int vidaEnemigoInicio;

        public RepositorioNexus() : this(null)
        {
        }

        public RepositorioNexus(string servidor)
        {
            this.servidor = !string.IsNullOrWhiteSpace(servidor)
                ? servidor
                : Environment.GetEnvironmentVariable(VariableServidor) ?? ServidorPorDefecto;
        }

        public bool Disponible { get; private set; }
        public string UltimoError { get; private set; }

        public void Inicializar()
        {
            lock (bloqueo)
            {
                if (inicializado) return;
                inicializado = true;

                try
                {
                    if (!EsquemaListo()) CrearEsquema();
                    Disponible = true;
                }
                catch (Exception ex)
                {
                    Registrar(ex);
                }
            }
        }
public PartidaGuardada Buscar(string nombre)
        {
            PartidaGuardada encontrada = null;
            Ejecutar((con, tx) => encontrada = LeerPartida(con, tx, nombre));
            return encontrada;
        }

        public void Iniciar(Juego juego)
        {
            partidaId = 0;
            combateId = 0;

            Ejecutar((con, tx) =>
            {
                Cadete cadete = juego.Cadete;
                object existente = Escalar(con, tx,
                    "SELECT TOP (1) CadeteId FROM dbo.Cadetes WHERE Nombre = @nombre AND Activo = 1 ORDER BY CadeteId",
                    "@nombre", cadete.Nombre);

                long cadeteId = existente != null
                    ? Convert.ToInt64(existente)
                    : Convert.ToInt64(Escalar(con, tx,
                        "INSERT INTO dbo.Cadetes (Nombre) OUTPUT INSERTED.CadeteId VALUES (@nombre)",
                        "@nombre", cadete.Nombre));

                long nueva = Convert.ToInt64(Escalar(con, tx,
                    "INSERT INTO dbo.Partidas (CadeteId, ClaseId) OUTPUT INSERTED.PartidaId " +
                    "SELECT @cadete, ClaseId FROM dbo.ClasesCadete WHERE Codigo = @clase",
                    "@cadete", cadeteId,
                    "@clase", juego.TipoPersonaje));

                NoConsulta(con, tx,
                    "INSERT INTO dbo.ProgresoMisiones (PartidaId, MisionId) SELECT @partida, MisionId FROM dbo.Misiones WHERE Activa = 1",
                    "@partida", nueva);

                foreach (Enemigo enemigo in juego.Enemigos)
                {
                    NoConsulta(con, tx,
                        "INSERT INTO dbo.EnemigosPartida (PartidaId, TipoEnemigoId, Fila, Columna, VidaActual) " +
                        "SELECT @partida, TipoEnemigoId, @fila, @columna, @vida FROM dbo.TiposEnemigo WHERE Codigo = @tipo",
                        "@partida", nueva,
                        "@fila", enemigo.Fila,
                        "@columna", enemigo.Columna,
                        "@vida", enemigo.Vida,
                        "@tipo", enemigo.Efecto);
                }

                EscribirEstado(con, tx, nueva, juego, EstadoPartida.Activa);
                InsertarEvento(con, tx, nueva, "INICIO", "Cadete " + cadete.Nombre + " · " + juego.TipoPersonaje);
                partidaId = nueva;
            });
        }

        public void Retomar(PartidaGuardada partida)
        {
            partidaId = partida.PartidaId;
            combateId = 0;

            Ejecutar((con, tx) =>
            {
                NoConsulta(con, tx,
                    "UPDATE dbo.HistorialCombates SET Resultado = 'HUIDA', Huyo = 1, FechaFin = SYSDATETIME() " +
                    "WHERE PartidaId = @partida AND Resultado = 'EN_CURSO'",
                    "@partida", partida.PartidaId);
                InsertarEvento(con, tx, partida.PartidaId, "RETOMADA", "Partida retomada por " + partida.Nombre);
            });
        }

        public void Guardar(Juego juego, string estado)
        {
            if (partidaId == 0) return;

            Ejecutar((con, tx) =>
            {
                bool cerrarCombate = estado == EstadoPartida.Pausada && combateId != 0;
                if (cerrarCombate) CerrarCombate(con, tx, juego, "HUIDA", true);
                EscribirEstado(con, tx, partidaId, juego, estado);
                if (cerrarCombate) combateId = 0;
            });
        }

        public void IniciarCombate(Juego juego)
        {
            if (partidaId == 0) return;
            combateId = 0;

            Ejecutar((con, tx) =>
            {
                Enemigo enemigo = juego.Combate.Enemigo;
                object id = Escalar(con, tx,
                    "INSERT INTO dbo.HistorialCombates (PartidaId, EnemigoPartidaId, EraObjetivoMision) OUTPUT INSERTED.CombateId " +
                    "SELECT @partida, EnemigoPartidaId, @objetivo FROM dbo.EnemigosPartida " +
                    "WHERE PartidaId = @partida AND Fila = @fila AND Columna = @columna",
                    "@partida", partidaId,
                    "@objetivo", juego.ObjetivoMision,
                    "@fila", enemigo.Fila,
                    "@columna", enemigo.Columna);

                if (id == null) return;
                vidaJugadorInicio = juego.Cadete.Vida;
                vidaEnemigoInicio = enemigo.Vida;
                combateId = Convert.ToInt64(id);
            });
        }

        public void FinalizarCombate(Juego juego, string resultado, bool huyo)
        {
            if (partidaId == 0 || combateId == 0) return;

            Ejecutar((con, tx) =>
            {
                CerrarCombate(con, tx, juego, resultado, huyo);
                combateId = 0;
            });
        }

        public void Evento(string tipo, string descripcion)
        {
            if (partidaId == 0) return;
            Ejecutar((con, tx) => InsertarEvento(con, tx, partidaId, tipo, descripcion));
        }

        void CerrarCombate(SqlConnection con, SqlTransaction tx, Juego juego, string resultado, bool huyo)
        {
            int danioJugador = Math.Max(0, vidaEnemigoInicio - juego.Combate.Enemigo.Vida);
            int danioEnemigo = Math.Max(0, vidaJugadorInicio - juego.Cadete.Vida);

            NoConsulta(con, tx,
                "UPDATE dbo.HistorialCombates SET FechaFin = SYSDATETIME(), DanioTotalJugador = @danioJugador, " +
                "DanioTotalEnemigo = @danioEnemigo, Resultado = @resultado, Huyo = @huyo WHERE CombateId = @combate",
                "@danioJugador", danioJugador,
                "@danioEnemigo", danioEnemigo,
                "@resultado", resultado,
                "@huyo", huyo,
                "@combate", combateId);
        }

        void EscribirEstado(SqlConnection con, SqlTransaction tx, long partida, Juego juego, string estado)
        {
            Cadete cadete = juego.Cadete;
            bool cerrada = estado == EstadoPartida.Finalizada || estado == EstadoPartida.Derrota;

            NoConsulta(con, tx,
                "UPDATE dbo.Partidas SET Estado = @estado, FechaActualizacion = SYSDATETIME(), " +
                "FechaFin = CASE WHEN @cerrada = 1 THEN SYSDATETIME() ELSE NULL END, " +
                "Energia = @energia, Estabilidad = @estabilidad, Vida = @vida, Poder = @poder, Experiencia = @experiencia, " +
                "TurnosCapacidad = @turnos, TieneArma = @arma, MisionIndice = @mision, Distancia = @distancia, " +
                "BaseFila = @baseFila, BaseColumna = @baseColumna, GenesisFila = @genesisFila, GenesisColumna = @genesisColumna, " +
                "Tick = @tick WHERE PartidaId = @partida",
                "@estado", estado,
                "@cerrada", cerrada,
                "@energia", cadete.Energia,
                "@estabilidad", cadete.Estabilidad,
                "@vida", cadete.Vida,
                "@poder", cadete.Poder,
                "@experiencia", cadete.Experiencia,
                "@turnos", cadete.TurnosCapacidad,
                "@arma", juego.TieneArma,
                "@mision", juego.MisionIndice,
                "@distancia", juego.Distancia,
                "@baseFila", juego.BFila,
                "@baseColumna", juego.BCol,
                "@genesisFila", juego.GFila,
                "@genesisColumna", juego.GCol,
                "@tick", (long)juego.Tick,
                "@partida", partida);

            EscribirMisiones(con, tx, partida, juego);
            EscribirEnemigos(con, tx, partida, juego);
            EscribirCeldas(con, tx, partida, juego);

            NoConsulta(con, tx,
                "UPDATE inv SET Cantidad = @cantidad FROM dbo.Inventario inv " +
                "INNER JOIN dbo.Items it ON it.ItemId = inv.ItemId WHERE inv.PartidaId = @partida AND it.Codigo = 'BOTIQUIN'; " +
                "IF @@ROWCOUNT = 0 INSERT INTO dbo.Inventario (PartidaId, ItemId, Cantidad) " +
                "SELECT @partida, ItemId, @cantidad FROM dbo.Items WHERE Codigo = 'BOTIQUIN'",
                "@cantidad", cadete.Recursos,
                "@partida", partida);
        }

        void EscribirMisiones(SqlConnection con, SqlTransaction tx, long partida, Juego juego)
        {
            for (int i = 0; i < juego.Misiones.Count; i++)
            {
                Mision mision = juego.Misiones[i];
                NoConsulta(con, tx,
                    "UPDATE pm SET ObjetivoCumplido = @objetivo, Completada = @completada, " +
                    "FechaObjetivo = CASE WHEN @objetivo = 1 AND pm.FechaObjetivo IS NULL THEN SYSDATETIME() ELSE pm.FechaObjetivo END, " +
                    "FechaCompletada = CASE WHEN @completada = 1 AND pm.FechaCompletada IS NULL THEN SYSDATETIME() ELSE pm.FechaCompletada END " +
                    "FROM dbo.ProgresoMisiones pm INNER JOIN dbo.Misiones m ON m.MisionId = pm.MisionId " +
                    "WHERE pm.PartidaId = @partida AND m.Orden = @orden",
                    "@objetivo", mision.ObjetivoCumplido,
                    "@completada", mision.Completada,
                    "@partida", partida,
                    "@orden", i + 1);
            }
        }

        void EscribirEnemigos(SqlConnection con, SqlTransaction tx, long partida, Juego juego)
        {
            NoConsulta(con, tx,
                "UPDATE dbo.EnemigosPartida SET Derrotado = 1, VidaActual = 0, FechaDerrota = SYSDATETIME() " +
                "WHERE PartidaId = @partida AND Derrotado = 0",
                "@partida", partida);

            foreach (Enemigo enemigo in juego.Enemigos)
            {
                NoConsulta(con, tx,
                    "UPDATE dbo.EnemigosPartida SET Derrotado = 0, VidaActual = @vida, FechaDerrota = NULL " +
                    "WHERE PartidaId = @partida AND Fila = @fila AND Columna = @columna",
                    "@vida", enemigo.Vida,
                    "@partida", partida,
                    "@fila", enemigo.Fila,
                    "@columna", enemigo.Columna);
            }
        }

        void EscribirCeldas(SqlConnection con, SqlTransaction tx, long partida, Juego juego)
        {
            for (int f = 0; f < juego.Explorada.GetLength(0); f++)
            {
                for (int c = 0; c < juego.Explorada.GetLength(1); c++)
                {
                    if (!juego.Explorada[f, c]) continue;

                    NoConsulta(con, tx,
                        "UPDATE dbo.ExploracionCeldas SET RecursoRecogido = @consumida " +
                        "WHERE PartidaId = @partida AND Fila = @fila AND Columna = @columna; " +
                        "IF @@ROWCOUNT = 0 INSERT INTO dbo.ExploracionCeldas (PartidaId, Fila, Columna, Explorada, RecursoRecogido) " +
                        "VALUES (@partida, @fila, @columna, 1, @consumida)",
                        "@consumida", juego.CeldaConsumida(f, c),
                        "@partida", partida,
                        "@fila", f,
                        "@columna", c);
                }
            }
        }

        static void InsertarEvento(SqlConnection con, SqlTransaction tx, long partida, string tipo, string descripcion)
        {
            NoConsulta(con, tx,
                "INSERT INTO dbo.EventosPartida (PartidaId, TipoEvento, Descripcion) VALUES (@partida, @tipo, @descripcion)",
                "@partida", partida,
                "@tipo", Recortar(tipo, 30),
                "@descripcion", Recortar(descripcion, 500));
        }

        static PartidaGuardada LeerPartida(SqlConnection con, SqlTransaction tx, string nombre)
        {
            PartidaGuardada partida = null;

            using (SqlCommand cmd = Comando(con, tx,
                "SELECT TOP (1) p.PartidaId, c.Nombre, cc.Codigo AS Clase, p.FechaActualizacion, p.Energia, p.Estabilidad, " +
                "p.Vida, p.Poder, p.Experiencia, p.TurnosCapacidad, p.TieneArma, p.MisionIndice, p.Distancia, " +
                "p.BaseFila, p.BaseColumna, p.GenesisFila, p.GenesisColumna " +
                "FROM dbo.Partidas p " +
                "INNER JOIN dbo.Cadetes c ON c.CadeteId = p.CadeteId " +
                "INNER JOIN dbo.ClasesCadete cc ON cc.ClaseId = p.ClaseId " +
                "WHERE c.Nombre = @nombre AND c.Activo = 1 AND p.Estado IN ('ACTIVA', 'PAUSADA') AND p.Vida > 0 " +
                "ORDER BY p.FechaActualizacion DESC, p.PartidaId DESC",
                "@nombre", nombre))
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
                    Distancia = Convert.ToInt32(r["Distancia"]),
                    BaseFila = Convert.ToInt32(r["BaseFila"]),
                    BaseColumna = Convert.ToInt32(r["BaseColumna"]),
                    GenesisFila = Convert.ToInt32(r["GenesisFila"]),
                    GenesisColumna = Convert.ToInt32(r["GenesisColumna"])
                };
            }

            partida.Botiquines = Convert.ToInt32(Escalar(con, tx,
                "SELECT ISNULL(SUM(i.Cantidad), 0) FROM dbo.Inventario i " +
                "INNER JOIN dbo.Items it ON it.ItemId = i.ItemId WHERE i.PartidaId = @partida AND it.Codigo = 'BOTIQUIN'",
                "@partida", partida.PartidaId));

            using (SqlCommand cmd = Comando(con, tx,
                "SELECT m.Orden, pm.ObjetivoCumplido, pm.Completada FROM dbo.ProgresoMisiones pm " +
                "INNER JOIN dbo.Misiones m ON m.MisionId = pm.MisionId WHERE pm.PartidaId = @partida ORDER BY m.Orden",
                "@partida", partida.PartidaId))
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

            using (SqlCommand cmd = Comando(con, tx,
                "SELECT e.Fila, e.Columna, t.Codigo, e.VidaActual FROM dbo.EnemigosPartida e " +
                "INNER JOIN dbo.TiposEnemigo t ON t.TipoEnemigoId = e.TipoEnemigoId " +
                "WHERE e.PartidaId = @partida AND e.Derrotado = 0 ORDER BY e.EnemigoPartidaId",
                "@partida", partida.PartidaId))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    partida.Enemigos.Add(new EnemigoGuardado
                    {
                        Fila = Convert.ToInt32(r["Fila"]),
                        Columna = Convert.ToInt32(r["Columna"]),
                        Efecto = Convert.ToString(r["Codigo"]),
                        Vida = Convert.ToInt32(r["VidaActual"])
                    });
                }
            }

            using (SqlCommand cmd = Comando(con, tx,
                "SELECT Fila, Columna, Explorada, RecursoRecogido FROM dbo.ExploracionCeldas WHERE PartidaId = @partida",
                "@partida", partida.PartidaId))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    partida.Celdas.Add(new CeldaGuardada
                    {
                        Fila = Convert.ToInt32(r["Fila"]),
                        Columna = Convert.ToInt32(r["Columna"]),
                        Explorada = Convert.ToBoolean(r["Explorada"]),
                        Consumida = Convert.ToBoolean(r["RecursoRecogido"])
                    });
                }
            }

            return partida;
        }

        bool Ejecutar(Action<SqlConnection, SqlTransaction> operacion)
        {
            lock (bloqueo)
            {
                if (!Disponible) return false;

                SqlConnection con;
                try
                {
                    con = Abrir(NombreBd);
                }
                catch (Exception ex)
                {
                    Disponible = false;
                    Registrar(ex);
                    return false;
                }

                using (con)
                {
                    try
                    {
                        using (SqlTransaction tx = con.BeginTransaction())
                        {
                            operacion(con, tx);
                            tx.Commit();
                        }
                        return true;
                    }
                    catch (Exception ex)
                    {
                        Registrar(ex);
                        return false;
                    }
                }
            }
        }

        bool EsquemaListo()
        {
            try
            {
                using (SqlConnection con = Abrir(NombreBd))
                using (SqlCommand cmd = new SqlCommand("SELECT OBJECT_ID(N'dbo.Partidas')", con))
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
                    using (SqlCommand cmd = new SqlCommand(lote, con))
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
            UltimoError = ex.Message;
            Debug.WriteLine("NEXUS BD: " + ex);
        }

        static SqlCommand Comando(SqlConnection con, SqlTransaction tx, string sql, params object[] pares)
        {
            var cmd = new SqlCommand(sql, con, tx);
            cmd.CommandTimeout = 10;
            for (int i = 0; i + 1 < pares.Length; i += 2)
                cmd.Parameters.AddWithValue((string)pares[i], pares[i + 1] ?? DBNull.Value);
            return cmd;
        }

        static int NoConsulta(SqlConnection con, SqlTransaction tx, string sql, params object[] pares)
        {
            using (SqlCommand cmd = Comando(con, tx, sql, pares))
                return cmd.ExecuteNonQuery();
        }

        static object Escalar(SqlConnection con, SqlTransaction tx, string sql, params object[] pares)
        {
            using (SqlCommand cmd = Comando(con, tx, sql, pares))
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
