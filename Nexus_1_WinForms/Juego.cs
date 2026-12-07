using System;
using System.Collections.Generic;

namespace WinForms
{
    public enum Interaccion { Ninguna, Cama, Terminal, Equipamiento, Salida, Puerta }

    public sealed class Dialogo
    {
        public string Titulo { get; }
        public string Pregunta { get; }
        public Action Accion { get; }
        public Action AccionNo { get; }

        public Dialogo(string titulo, string pregunta, Action accion, Action accionNo = null)
        {
            Titulo = titulo;
            Pregunta = pregunta;
            Accion = accion;
            AccionNo = accionNo;
        }
    }

    public sealed partial class Juego
    {
        public MotorExploracion Exploracion { get; } = new MotorExploracion();

        public const int DuracionAviso = 110;
        public const int TicksPorLineaArchivo = 14;
        public const int UmbralPoder = 100;
        public const int DuracionCapacidad = 3;
        public const int EstabilidadMinima = 15;
        public const int LimiteNombre = 20;

        public static readonly ClaseCadete[] Clases =
        {
            ClaseCadete.Fisico, ClaseCadete.Armamento, ClaseCadete.Mana, ClaseCadete.Herramientas
        };

        public static readonly string[] DescClases =
        {
            "Especialista en combate cuerpo a cuerpo",
            "Especialista en combate con armas",
            "Especialista en energía elemental",
            "Especialista tecnológico"
        };

        public static readonly string[] TextosMenu =
        {
            "[1]  Capacidades / Equipamiento",
            "[2]  Manual de uso",
            "[3]  Nexo multiversal",
            "[0]  Desconexión"
        };

        public static readonly int[] TeclasMenu = { 1, 2, 3, 0 };

        public static readonly string[] Reinos = { "Genesis", "Gama", "Delta", "Épsilon", "Tau", "Omega", "Volver" };

        public static readonly string[] Archivos =
        {
            "NEXUS: Recuperando archivos históricos......",
            "ARCHIVO RECUPERADO: IRIS",
            "ORIGEN: UNIF.....",
            "FECHA DE INICIO: 2026",
            "",
            "En el año 2026 se inició un proyecto experimental en un servidor de UNIF......",
            "El sistema fue denominado IRIS.",
            "Su objetivo era analizar grandes cantidades de información y detectar patrones anómalos.",
            "Uno de los responsables aparece registrado como Diego Patr..",
            "NEXUS: Lo siento, mis datos están incompletos.",
            "NEXUS: ¿Quién habrá alterado mi información?",
            "",
            "El proyecto fue cancelado después de que IRIS comenzara a detectar patrones",
            "que ningún investigador podía explicar.",
            "El servidor fue desconectado y el proyecto fue declarado perdido.",
            "",
            "AÑO 2297........AÑO ACTUAL.....",
            "Los registros indican que IRIS nunca desapareció.",
            "Ahora necesitamos descubrir qué encontró IRIS y por qué fue cancelado."
        };

        // Cada clase tiene su propia Base (distinto tamaño). (2,2) siempre debe ser suelo: es la posicion inicial.
        static readonly string[] FilasBaseFisico =
        {
            "||||||||||||",
            "|··C·····T·|",
            "|··········|",
            "|··········|",
            "|··········|",
            "|···S···B··|",
            "||||||||||||"
        };

        static readonly string[] FilasBaseArmamento =
        {
            "|||||||||||||",
            "|··C······T·|",
            "|···········|",
            "|···········|",
            "|···········|",
            "|····S···B··|",
            "|||||||||||||"
        };

        static readonly string[] FilasBaseMana =
        {
            "||||||||||||||",
            "|··C·······T·|",
            "|············|",
            "|············|",
            "|············|",
            "|············|",
            "|····S····B··|",
            "||||||||||||||"
        };

        static readonly string[] FilasBaseHerramientas =
        {
            "|||||||||||||||",
            "|··C········T·|",
            "|·············|",
            "|·············|",
            "|·············|",
            "|·············|",
            "|·····S····B··|",
            "|||||||||||||||"
        };

        static string[] FilasBasePara(ClaseCadete clase)
        {
            switch (clase)
            {
                case ClaseCadete.Fisico: return FilasBaseFisico;
                case ClaseCadete.Armamento: return FilasBaseArmamento;
                case ClaseCadete.Mana: return FilasBaseMana;
                default: return FilasBaseHerramientas;
            }
        }

        readonly List<Mision> misiones = new List<Mision>();
        readonly IPersistencia persistencia;
        PartidaGuardada guardada;
        string nombreEntrada = "";

        public Juego() : this(null)
        {
        }

        public Juego(IPersistencia persistencia)
        {
            this.persistencia = persistencia ?? new SinPersistencia();
            Exploracion.NodoCompletado += AlCompletarNodo;
            Exploracion.SlimeDerrotado += AlDerrotarSlime;
        }

        public bool Terminada { get; private set; }

        public int Tick { get; private set; }
        public string Aviso { get; private set; } = "";
        public int AvisoTicks { get; private set; }
        public Dialogo Dialogo { get; private set; }

        public string NombreEntrada { get { return nombreEntrada; } }
        public int SeleccionClase { get; set; }

        public int SeleccionTitulo { get; set; }
        public void MoverSeleccionTitulo(int delta)
        {
            SeleccionTitulo = (SeleccionTitulo + delta + 3) % 3;
        }

        public bool ModoContinuar { get; set; }

        public int SeleccionMenu { get; set; }
        public int ManualSub { get; private set; }
        public int ArchivoTick { get; private set; }
        public int MisionDetalle { get; private set; }

        /// <summary>Clase del cadete; se interpreta una sola vez al crear o cargar la partida.</summary>
        public ClaseCadete Clase { get; private set; } = ClaseCadete.Herramientas;

        /// <summary>Codigo de la clase para mostrar en pantalla y guardar en la base de datos.</summary>
        public string TipoPersonaje { get { return Clase.Codigo(); } }

        public string MensajeFin { get; private set; } = "";

        public Cadete Cadete { get; private set; }
        public bool TieneArma { get; private set; }
        public int MisionIndice { get; private set; }

        public char[,] MapaBase { get; private set; }
        public int BFila { get; private set; } = 2;
        public int BCol { get; private set; } = 2;

        public IReadOnlyList<Mision> Misiones { get { return misiones; } }

        public Mision MisionActual
        {
            get { return MisionIndice < misiones.Count ? misiones[MisionIndice] : null; }
        }

        public void Avanzar()
        {
            Tick++;
            if (AvisoTicks > 0) AvisoTicks--;
        }

        public void Avisar(string texto)
        {
            Aviso = texto;
            AvisoTicks = DuracionAviso;
        }

        public void Confirmar(string titulo, string pregunta, Action accion, Action accionNo = null)
        {
            Dialogo = new Dialogo(titulo, pregunta, accion, accionNo);
        }

        public void ResolverDialogo(bool aceptado)
        {
            Dialogo dialogo = Dialogo;
            Dialogo = null;
            if (dialogo == null) return;

            Action accion = aceptado ? dialogo.Accion : dialogo.AccionNo;
            if (accion != null) accion();
        }

        public void EscribirCaracter(char c)
        {
            if (c == '\b')
            {
                if (nombreEntrada.Length > 0) nombreEntrada = nombreEntrada.Substring(0, nombreEntrada.Length - 1);
            }
            else if (!char.IsControl(c) && nombreEntrada.Length < LimiteNombre)
            {
                nombreEntrada += c;
            }
        }

        public bool ConfirmarNombre()
        {
            if (string.IsNullOrWhiteSpace(nombreEntrada))
            {
                Avisar("Error: el nombre no puede estar vacío.");
                return false;
            }
            return true;
        }

        public void MoverSeleccionClase(int delta)
        {
            int total = Clases.Length + 1; // 0 = Aleatorio, 1..4 = Clases
            SeleccionClase = (SeleccionClase + delta + total) % total;
        }

        public void ElegirClase(int indice)
        {
            // indice: 0 = Aleatorio, 1..Clases.Length = Clase específica
            if (indice >= 0 && indice <= Clases.Length)
                SeleccionClase = indice;
        }

        public bool BuscarPartidaGuardada()
        {
            guardada = persistencia.Buscar(nombreEntrada.Trim());
            return guardada != null;
        }

        public void ContinuarPartida()
        {
            if (guardada == null) return;

            Restaurar(guardada);
            var historia = persistencia as IPersistenciaHistoria;
            ProgresoHistoria progreso = historia != null ? historia.LeerHistoria(guardada.PartidaId) : null;
            if (progreso != null) AplicarHistoria(progreso);
        }

        public void IniciarPartida()
        {
            Clase = SeleccionClase <= 0 || SeleccionClase > Clases.Length
                ? Clases[Random.Shared.Next(Clases.Length)]   // Opción 0: Aleatorio
                : Clases[SeleccionClase - 1];                 // Opciones 1..4

            Cadete = new Cadete(nombreEntrada.Trim());
            TieneArma = Clase == ClaseCadete.Armamento;
            PrepararMundo();

            persistencia.Iniciar(this);
            Avisar("INMERSIÓN AUTORIZADA · Realidad GENESIS · " + TipoPersonaje);
        }

        void PrepararMundo()
        {
            MisionIndice = 0;

            misiones.Clear();
            misiones.Add(new Mision("EL PRIMER OBJETIVO", "Derrota a un slime LÍQUIDO en la Pradera.", EfectoEnemigo.Liquido,
                "Este slime reduce el daño de tus ataques. Golpea sin pausa antes de que te desgaste.", 20, 50));
            misiones.Add(new Mision("LA PRUEBA DE FUEGO", "Derrota a un slime de FUEGO en las Ruinas.", EfectoEnemigo.Fuego,
                "Este slime golpea más fuerte al contacto. Mantén la distancia y esquiva sus saltos.", 20, 50));
            misiones.Add(new Mision("EL ÚLTIMO VENENO", "Derrota a un slime de VENENO en el Lago.", EfectoEnemigo.Veneno,
                "El contacto con este slime te drena vida extra. No te quedes cerca de él.", 20, 50));

            MapaBase = ConvertirMapa(FilasBasePara(Clase));
            BFila = 2;
            BCol = 2;
            SeleccionMenu = 0;
            Dialogo = null;
            Terminada = false;
            ReiniciarHistoria();
        }

        void Restaurar(PartidaGuardada datos)
        {
            Clase = ClaseExt.ParseClase(datos.Clase);
            int indice = Array.IndexOf(Clases, Clase);
            SeleccionClase = indice + 1;   // 0 = Aleatorio, 1..4 = clases

            Cadete = new Cadete(datos.Nombre);
            Cadete.Restaurar(datos.Energia, datos.Estabilidad, datos.Vida, datos.Poder, datos.Experiencia, datos.Botiquines, datos.TurnosCapacidad);
            TieneArma = datos.TieneArma;
            PrepararMundo();

            foreach (MisionGuardada m in datos.Misiones)
            {
                if (m.Orden < 1 || m.Orden > misiones.Count) continue;
                if (m.ObjetivoCumplido) misiones[m.Orden - 1].MarcarObjetivo();
                if (m.Completada) misiones[m.Orden - 1].MarcarCompletada();
            }
            MisionIndice = Math.Max(0, Math.Min(misiones.Count, datos.MisionIndice));

            if (EsTransitable(MapaBase, datos.BaseFila, datos.BaseColumna))
            {
                BFila = datos.BaseFila;
                BCol = datos.BaseColumna;
            }

            persistencia.Retomar(datos);
            Avisar("PARTIDA RETOMADA · " + TipoPersonaje + " · Nivel " + Cadete.Nivel);
        }

        public void Guardar()
        {
            if (Cadete == null || Terminada) return;
            persistencia.Guardar(this, EstadoPartida.Activa);
        }

        public void Pausar()
        {
            if (Cadete == null || Terminada) return;
            persistencia.Guardar(this, EstadoPartida.Pausada);
        }

        void Registrar(string tipo, string descripcion)
        {
            persistencia.Evento(tipo, descripcion);
        }

        void Cerrar(string estado, string tipo, string descripcion)
        {
            Terminada = true;
            persistencia.Evento(tipo, descripcion);
            persistencia.Guardar(this, estado);
        }

        public void MoverSeleccionMenu(int delta)
        {
            SeleccionMenu = (SeleccionMenu + delta + TextosMenu.Length) % TextosMenu.Length;
        }

        public bool IntentarDesconectar()
        {
            if (Cadete.Estabilidad < EstabilidadMinima)
            {
                Avisar("DESCONEXIÓN INSEGURA: la estabilidad debe ser al menos " + EstabilidadMinima + "%.");
                return false;
            }
            MensajeFin = "CONEXIÓN FINALIZADA.";
            Cerrar(EstadoPartida.Finalizada, "DESCONEXION", MensajeFin);
            return true;
        }

        public void ActivarHabilidad()
        {
            if (Cadete.Poder < UmbralPoder)
            {
                Avisar("NEXUS: Poder insuficiente. Se necesitan " + UmbralPoder + " puntos.");
                return;
            }
            Cadete.ConsumirPoder(Cadete.Poder);
            Cadete.ActivarCapacidad(DuracionCapacidad);
            Avisar("Capacidad especial activada durante " + DuracionCapacidad + " turnos.");
            Registrar("HABILIDAD", Aviso);
            Guardar();
        }

        public void AbrirManual()
        {
            ManualSub = 0;
        }

        public void ElegirManual(int sub)
        {
            ManualSub = sub;
            if (sub == 2) ArchivoTick = Tick;
        }

        public Interaccion MoverBase(int df, int dc)
        {
            int nf = BFila + df;
            int nc = BCol + dc;
            if (MapaBase[nf, nc] == '|') return Interaccion.Ninguna;

            BFila = nf;
            BCol = nc;
            PasoDeTurno();

            switch (MapaBase[BFila, BCol])
            {
                case 'C': return Interaccion.Cama;
                case 'T': return Interaccion.Terminal;
                case 'E': return Interaccion.Equipamiento;
                case 'S': return Interaccion.Salida;
                case 'B': return Interaccion.Puerta;
                default: return Interaccion.Ninguna;
            }
        }

        public void Descansar()
        {
            Cadete.RecuperarVida(Cadete.VidaMaxima);
            Avisar("NEXUS: Vida restaurada al máximo (" + Cadete.Vida + "%).");
            Registrar("DESCANSO", Aviso);
            Guardar();
        }

        public void TerminarPorDerrota()
        {
            MensajeFin = "EL CADETE HA CAÍDO EN COMBATE. Desconexión de emergencia.";
            Cerrar(EstadoPartida.Derrota, "DERROTA", MensajeFin);
        }

        // ------------------------------------------------------------------
        //  MISIONES (se cumplen peleando en tiempo real)
        // ------------------------------------------------------------------

        /// <summary>
        /// El motor avisa de cada slime derrotado. Si su elemento es el de la mision actual,
        /// el objetivo queda cumplido y la recompensa se reclama en el Terminal.
        /// </summary>
        void AlDerrotarSlime(SlimeMapa slime)
        {
            Mision actual = MisionActual;
            bool cumple = actual != null && !actual.Completada && !actual.ObjetivoCumplido
                          && !slime.EsIris && slime.Efecto == actual.TipoEnemigo;

            if (cumple)
            {
                actual.MarcarObjetivo();
                Registrar("OBJETIVO_MISION", actual.Nombre);
                Avisar("OBJETIVO CUMPLIDO · " + actual.Nombre + " · reclama la recompensa en el Terminal"
                       + (slime.SoltoBotiquin ? " · +1 BOTIQUÍN" : ""));
            }
            else if (slime.SoltoBotiquin)
            {
                Avisar("+1 BOTIQUÍN");
            }

            if (!slime.EsJefe) Guardar();   // poder, experiencia y botiquines (la escritura es en segundo plano)
        }

        public void SeleccionarMision(int indice)
        {
            MisionDetalle = indice;
        }

        public bool ReclamarRecompensa()
        {
            Mision m = misiones[MisionDetalle];
            if (MisionDetalle != MisionIndice || !m.ObjetivoCumplido || m.Completada) return false;

            Cadete.GanarPoder(m.RecompensaPoder);
            Cadete.GanarExperiencia(m.RecompensaXp);
            m.MarcarCompletada();
            MisionIndice++;
            Avisar("MISIÓN COMPLETADA · +" + m.RecompensaPoder + " PODER · +" + m.RecompensaXp + " XP");
            Registrar("MISION_COMPLETADA", m.Nombre);
            Guardar();
            return true;
        }

        public string EstadoMision(int i)
        {
            Mision m = misiones[i];
            if (m.Completada) return "COMPLETADA";
            if (i != MisionIndice) return "BLOQUEADA";
            return m.ObjetivoCumplido ? "LISTA PARA RECLAMAR" : "ACTUAL";
        }

        void PasoDeTurno()
        {
            if (Cadete.DescontarTurnoCapacidad()) Avisar("NEXUS: La capacidad especial se ha desactivado.");
        }

        static bool EsTransitable(char[,] mapa, int fila, int columna)
        {
            return fila >= 0 && fila < mapa.GetLength(0)
                && columna >= 0 && columna < mapa.GetLength(1)
                && mapa[fila, columna] != '|';
        }

        static char[,] ConvertirMapa(string[] filas)
        {
            var mapa = new char[filas.Length, filas[0].Length];
            for (int f = 0; f < filas.Length; f++)
                for (int c = 0; c < filas[f].Length; c++)
                    mapa[f, c] = filas[f][c];
            return mapa;
        }
    }
}