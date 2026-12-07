using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinForms
{
    public partial class Form1 : Form
    {
        readonly HashSet<Keys> teclasPulsadas = new HashSet<Keys>();
        readonly DetectorDobleToque dobleToque = new DetectorDobleToque();
        readonly RepositorioNexus repositorio = new RepositorioNexus();
        readonly Juego juego;
        readonly EstiloVisual estilo;
        readonly VistaMenus vistaMenus;
        readonly VistaBase vistaBase;
        readonly VistaGenesis vistaGenesis;
        VistaJuego vistaActiva;
        Pantalla pantalla = Pantalla.Titulo;
        Pantalla pantallaAnterior = Pantalla.Menu;
        bool ataquePulsado;

        public Form1()
        {
            InitializeComponent();
            KeyUp += Form1_KeyUp;

            juego = new Juego(repositorio);
            estilo = new EstiloVisual(Tema.Oscuro);
            components.Add(estilo);
            estilo.TemaCambiado += AlCambiarTema;

            vistaMenus = new VistaMenus(juego, estilo);
            vistaBase = new VistaBase(juego, estilo);
            vistaGenesis = new VistaGenesis(juego, estilo);
            Controls.AddRange(new Control[] { vistaMenus, vistaBase, vistaGenesis });

            // Los clics del menu llegan como una tecla Enter simulada (antes SendKeys).
            vistaMenus.TeclaSimulada += ProcesarTecla;

            juego.Exploracion.AlDesbloquearFragmento += AlDesbloquearFragmento;

            BackColor = estilo.Tema[Rol.Fondo];
            CambiarPantalla(Pantalla.Titulo);
            timerJuego.Start();
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            await Task.Run(() => repositorio.Inicializar());
            if (!IsDisposed && !repositorio.Disponible)
                juego.Avisar("SIN BASE DE DATOS · la partida no se guardará");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            juego.Pausar();
            repositorio.Detener();   // espera a que se vacie la cola de guardado en segundo plano
            base.OnFormClosing(e);
        }

        /// <summary>Al perder el foco se sueltan todas las teclas: evita personajes que siguen caminando solos.</summary>
        void Form1_Deactivate(object sender, EventArgs e)
        {
            ataquePulsado = false;
            juego.Exploracion.CancelarCarga();
            teclasPulsadas.Clear();
            dobleToque.Reiniciar();
        }

        void AlDesbloquearFragmento(int idFragmento)
        {
            if (juego.Exploracion.AlertaIrisActiva)
                juego.Avisar("⚠ ALERTA I.R.I.S. · NEXUS CORTADO · FRAGMENTO #" + idFragmento + " GUARDADO · [I]");
            else
                juego.Avisar("FRAGMENTO HISTÓRICO #" + idFragmento + " GUARDADO · [I] INVENTARIO");
        }

        void AlCambiarTema(object sender, EventArgs e)
        {
            BackColor = estilo.Tema[Rol.Fondo];
            juego.Avisar("TEMA: " + estilo.Tema.Nombre.ToUpper());
            Refrescar();
        }

        void Refrescar()
        {
            if (!IsDisposed) vistaActiva.Invalidate();
        }

        void CambiarPantalla(Pantalla destino)
        {
            pantalla = destino;
            teclasPulsadas.Clear();
            dobleToque.Reiniciar();
            ataquePulsado = false;
            if (destino == Pantalla.Menu || destino == Pantalla.Base || destino == Pantalla.Genesis) juego.Guardar();
            VistaJuego nueva = VistaPara(destino);
            if (destino == Pantalla.Genesis)
                juego.Exploracion.ConfigurarSalaInicial(VistaGenesis.CampoLocal(ClientSize));

            if (nueva == vistaMenus) vistaMenus.Modo = destino;

            if (nueva != vistaActiva)
            {
                if (vistaActiva != null) vistaActiva.Visible = false;
                vistaActiva = nueva;
                vistaActiva.Visible = true;
            }
            vistaActiva.AlMostrar();
        }

        VistaJuego VistaPara(Pantalla destino)
        {
            switch (destino)
            {
                case Pantalla.Base: return vistaBase;
                case Pantalla.Genesis: return vistaGenesis;
                default: return vistaMenus;
            }
        }

        bool GenesisJugable
        {
            get
            {
                return pantalla == Pantalla.Genesis
                    && !juego.Exploracion.MapaAbierto
                    && !juego.Exploracion.InventarioAbierto
                    && juego.EscenaActual == null
                    && juego.Dialogo == null;
            }
        }

        void timerJuego_Tick(object sender, EventArgs e)
        {
            juego.Avanzar();

            Pantalla? solicitada = juego.TomarCambioPantalla();
            if (solicitada.HasValue) CambiarPantalla(solicitada.Value);

            if (GenesisJugable)
            {
                float mx = (teclasPulsadas.Contains(Keys.D) || teclasPulsadas.Contains(Keys.Right) ? 1 : 0)
                         - (teclasPulsadas.Contains(Keys.A) || teclasPulsadas.Contains(Keys.Left) ? 1 : 0);
                float my = (teclasPulsadas.Contains(Keys.S) || teclasPulsadas.Contains(Keys.Down) ? 1 : 0)
                         - (teclasPulsadas.Contains(Keys.W) || teclasPulsadas.Contains(Keys.Up) ? 1 : 0);

                juego.Exploracion.Actualizar(
                    juego.Tick,
                    mx,
                    my,
                    VistaGenesis.CampoLocal(ClientSize),
                    juego.Cadete,
                    juego.Clase
                );

                juego.ActualizarPrologo();

                // Con vida 0 el motor reproduce la animacion de muerte y solo despues se muestra la pantalla final.
                if (juego.Cadete != null && juego.Cadete.Vida <= 0 && juego.Exploracion.TicksMuerteCadete >= Balance.DuracionMuerteCadete)
                {
                    juego.TerminarPorDerrota();
                    CambiarPantalla(Pantalla.Fin);
                }
            }

            vistaActiva.Avanzar();
        }

        void Form1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (pantalla != Pantalla.Registro) return;

            juego.EscribirCaracter(e.KeyChar);
            e.Handled = true;
            Refrescar();
        }

        void Form1_KeyUp(object sender, KeyEventArgs e)
        {
            teclasPulsadas.Remove(e.KeyCode);
            if (e.KeyCode == Keys.J && ataquePulsado)
            {
                ataquePulsado = false;
                if (GenesisJugable) SoltarAtaque();
                else juego.Exploracion.CancelarCarga();
            }
        }

        void SoltarAtaque()
        {
            var exp = juego.Exploracion;
            if (!exp.SoltarCarga(juego.Cadete, juego.Clase))
                exp.Atacar(juego.Cadete, juego.Clase);
        }

        bool IntentarPicadaAerea(Direccion2D direccion)
        {
            var exp = juego.Exploracion;
            if (direccion != Direccion2D.Abajo || !exp.EnElAire || !juego.Clase.PuedePicada()) return false;
            exp.PulsarAbajo(Environment.TickCount64, juego.Clase);
            exp.IntentarPicada(juego.Clase);
            return true;
        }

        static Direccion2D? DireccionDeTecla(Keys k)
        {
            if (k == Keys.W || k == Keys.Up) return Direccion2D.Arriba;
            if (k == Keys.S || k == Keys.Down) return Direccion2D.Abajo;
            if (k == Keys.A || k == Keys.Left) return Direccion2D.Izquierda;
            if (k == Keys.D || k == Keys.Right) return Direccion2D.Derecha;
            return null;
        }

        void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            // Add devuelve false cuando es la repeticion automatica de una tecla mantenida:
            // solo la pulsacion inicial cuenta para el doble toque.
            bool pulsacionNueva = teclasPulsadas.Add(e.KeyCode);

            if (pulsacionNueva && GenesisJugable)
            {
                Direccion2D? direccion = DireccionDeTecla(e.KeyCode);
                if (direccion.HasValue && !IntentarPicadaAerea(direccion.Value) && dobleToque.Registrar(direccion.Value, Environment.TickCount64))
                    juego.Exploracion.EjecutarDash(juego.Clase, direccion.Value);
            }

            if (pulsacionNueva && e.KeyCode == Keys.J && GenesisJugable)
            {
                ataquePulsado = true;
                juego.Exploracion.IniciarCarga(juego.Clase);
            }

            ProcesarTecla(e.KeyCode);
        }

        /// <summary>Logica de una pulsacion (real o simulada desde el menu con el raton).</summary>
        void ProcesarTecla(Keys k)
        {
            int n = NumeroTecla(k);

            if (k == Keys.C && pantalla != Pantalla.Registro)
            {
                estilo.AplicarTema(Tema.Siguiente(estilo.Tema));
                return;
            }

            if (k == Keys.L && pantalla != Pantalla.Registro)
            {
                Idiomas.Siguiente();
                juego.Avisar("IDIOMA / LANGUAGE: " + Idiomas.Actual.ToUpper());
                Refrescar();
                return;
            }

            if (juego.EscenaActual != null)
            {
                if (k == Keys.E || k == Keys.Enter || k == Keys.Space) juego.AvanzarEscena();
                Refrescar();
                return;
            }

            if (juego.Dialogo != null)
            {
                if (k == Keys.E || k == Keys.Enter) juego.ResolverDialogo(true);
                else if (k == Keys.X || k == Keys.Escape) juego.ResolverDialogo(false);
                Refrescar();
                return;
            }

            switch (pantalla)
            {
                case Pantalla.Titulo:
                    if (k == Keys.Up || k == Keys.W) juego.MoverSeleccionTitulo(-1);
                    else if (k == Keys.Down || k == Keys.S) juego.MoverSeleccionTitulo(1);
                    else if (k == Keys.Enter)
                    {
                        if (juego.SeleccionTitulo == 0)
                        {
                            juego.ModoContinuar = false;
                            CambiarPantalla(Pantalla.Registro);
                        }
                        else if (juego.SeleccionTitulo == 1)
                        {
                            juego.ModoContinuar = true;
                            CambiarPantalla(Pantalla.Registro);
                        }
                        else if (juego.SeleccionTitulo == 2)
                        {
                            Close();
                        }
                    }
                    break;

                case Pantalla.Registro:
                    if (k == Keys.Enter && juego.ConfirmarNombre()) AvanzarDesdeRegistro();
                    else if (k == Keys.Escape) CambiarPantalla(Pantalla.Titulo);
                    break;

                case Pantalla.Seleccion:
                    TeclaSeleccion(k, n);
                    break;

                case Pantalla.Menu:
                    TeclaMenu(k, n);
                    break;

                case Pantalla.Capacidades:
                    if (n == 1) juego.ActivarHabilidad();
                    else if (n == 0 || k == Keys.Escape) CambiarPantalla(pantallaAnterior);
                    break;

                case Pantalla.Manual:
                    TeclaManual(k, n);
                    break;

                case Pantalla.Nexo:
                    TeclaNexo(k, n);
                    break;

                case Pantalla.Base:
                    TeclaBase(k);
                    break;

                case Pantalla.Genesis:
                    TeclaGenesis(k);
                    break;

                case Pantalla.Terminal:
                    TeclaTerminal(k, n);
                    break;

                case Pantalla.DetalleMision:
                    TeclaDetalleMision(k);
                    break;

                case Pantalla.Fin:
                    if (k == Keys.Enter || k == Keys.Escape) Close();
                    break;
            }

            Refrescar();
        }

        static int NumeroTecla(Keys k)
        {
            if (k >= Keys.D0 && k <= Keys.D9) return k - Keys.D0;
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return k - Keys.NumPad0;
            return -1;
        }

        static bool Direccion(Keys k, out int df, out int dc)
        {
            df = 0;
            dc = 0;
            if (k == Keys.W || k == Keys.Up) df = -1;
            else if (k == Keys.S || k == Keys.Down) df = 1;
            else if (k == Keys.A || k == Keys.Left) dc = -1;
            else if (k == Keys.D || k == Keys.Right) dc = 1;
            else return false;
            return true;
        }

        void AvanzarDesdeRegistro()
        {
            bool existePartida = juego.BuscarPartidaGuardada();

            if (juego.ModoContinuar)
            {
                if (existePartida)
                {
                    ContinuarPartida();
                }
                else
                {
                    juego.Avisar("NO HAY PARTIDA GUARDADA CON ESE NOMBRE");
                }
                return;
            }

            if (!existePartida)
            {
                CambiarPantalla(Pantalla.Seleccion);
                return;
            }

            juego.Confirmar(
                "PARTIDA EXISTENTE",
                "Ya existe un registro con ese nombre. ¿Sobrescribir?",
                () => CambiarPantalla(Pantalla.Seleccion),
                ContinuarPartida
            );
        }

        void ContinuarPartida()
        {
            juego.ContinuarPartida();
            CambiarPantalla(Pantalla.Menu);
        }

        void IniciarPartida()
        {
            juego.IniciarPartida();
            CambiarPantalla(Pantalla.Menu);
            if (repositorio.Disponible)
                juego.Avisar("PARTIDA GUARDADA EN NEXUS_DB (" + juego.Cadete.Nombre + ")");
        }

        void TeclaSeleccion(Keys k, int n)
        {
            if (k == Keys.Left || k == Keys.A) juego.MoverSeleccionClase(-1);
            else if (k == Keys.Right || k == Keys.D) juego.MoverSeleccionClase(1);
            else if (k == Keys.D0 || k == Keys.NumPad0)
            {
                juego.ElegirClase(0);
                IniciarPartida();
            }
            else if (n >= 1 && n <= Juego.Clases.Length)
            {
                juego.ElegirClase(n);
                IniciarPartida();
            }
            else if (k == Keys.Enter) IniciarPartida();
            else if (k == Keys.Escape) CambiarPantalla(Pantalla.Registro);
        }

        void TeclaMenu(Keys k, int n)
        {
            if (k == Keys.Up) juego.MoverSeleccionMenu(-1);
            else if (k == Keys.Down) juego.MoverSeleccionMenu(1);
            else if (k == Keys.Enter) n = Juego.TeclasMenu[juego.SeleccionMenu];
            if (n == 1)
            {
                pantallaAnterior = Pantalla.Menu;
                CambiarPantalla(Pantalla.Capacidades);
            }
            else if (n == 2)
            {
                juego.AbrirManual();
                CambiarPantalla(Pantalla.Manual);
            }
            else if (n == 3) CambiarPantalla(Pantalla.Nexo);
            else if (n == 0 && juego.IntentarDesconectar()) CambiarPantalla(Pantalla.Fin);
        }

        void TeclaManual(Keys k, int n)
        {
            if (juego.ManualSub == 0)
            {
                if (n == 1 || n == 2) juego.ElegirManual(n);
                else if (n == 0 || k == Keys.Escape) CambiarPantalla(Pantalla.Menu);
            }
            else if (k == Keys.Enter || k == Keys.Escape)
            {
                juego.ElegirManual(0);
            }
        }

        void TeclaNexo(Keys k, int n)
        {
            if (n == 7 || n == 0 || k == Keys.Escape) CambiarPantalla(Pantalla.Menu);
            else if (n >= 1 && n < Juego.Reinos.Length)
            {
                if (juego.ViajarAReino(n - 1)) CambiarPantalla(Pantalla.Base);
            }
        }

        void TeclaBase(Keys k)
        {
            if (k == Keys.Escape)
            {
                CambiarPantalla(Pantalla.Nexo);
                return;
            }
            int df, dc;
            if (!Direccion(k, out df, out dc)) return;
            switch (juego.MoverBase(df, dc))
            {
                case Interaccion.Cama:
                    juego.Confirmar("CAMA NEXUS", "¿Deseas descansar?", juego.Descansar);
                    break;
                case Interaccion.Terminal:
                    juego.Confirmar("TERMINAL NEXUS", "¿Deseas acceder al terminal?", () => CambiarPantalla(Pantalla.Terminal));
                    break;
                case Interaccion.Salida:
                    juego.Confirmar("SALIDA", "¿Salir e iniciar la misión?", () =>
                    {
                        if (juego.PuedeExplorarReinoActual()) CambiarPantalla(Pantalla.Genesis);
                    });
                    break;
                case Interaccion.Puerta:
                    juego.Confirmar("PUERTA BLOQUEADA", "¿Deseas interactuar?", () => juego.Avisar("Acceso restringido. Esta sección todavía no está disponible."));
                    break;
            }
        }

        void TeclaGenesis(Keys k)
        {
            var exp = juego.Exploracion;

            if (k == Keys.I)
            {
                exp.AlternarInventario();
                return;
            }

            if (exp.InventarioAbierto)
            {
                if (k == Keys.Up || k == Keys.W) exp.MoverCursorInventario(-1);
                else if (k == Keys.Down || k == Keys.S) exp.MoverCursorInventario(1);
                else if (k == Keys.Enter && exp.CursorInventario == 0)
                    juego.UsarBotiquin();
                else if (k == Keys.Escape)
                    exp.CerrarInventario();
                return;
            }

            if (k == Keys.M)
            {
                exp.MapaAbierto = !exp.MapaAbierto;
                return;
            }

            if (exp.MapaAbierto)
            {
                if (k == Keys.Left || k == Keys.A || k == Keys.Up || k == Keys.W)
                    exp.MoverCursorMapa(-1);
                else if (k == Keys.Right || k == Keys.D || k == Keys.Down || k == Keys.S)
                    exp.MoverCursorMapa(1);
                else if (k == Keys.Enter)
                {
                    if (exp.ViajarANodoSeleccionado())
                    {
                        juego.Avisar(Idiomas.T(exp.Nodos[exp.NodoActual].ClaveNombre));
                        juego.AlEntrarNodo(exp.Nodos[exp.NodoActual]);
                    }
                    else
                    {
                        juego.Avisar(Idiomas.T("mapa.bloqueado"));
                    }
                }
                else if (k == Keys.Escape)
                    exp.MapaAbierto = false;
                return;
            }

            if (k == Keys.Space) exp.Saltar();
            else if (k == Keys.K) exp.Defender();
            else if (k == Keys.ShiftKey || k == Keys.H) exp.EjecutarDash(juego.Clase);
            else if (k == Keys.E && exp.X < 180)
                juego.Confirmar("BASE OPERATIVA", "¿Deseas entrar a la base?", () => CambiarPantalla(Pantalla.Base));
            else if (k == Keys.Escape) CambiarPantalla(Pantalla.Menu);
        }

        void TeclaTerminal(Keys k, int n)
        {
            if (n >= 1 && n <= juego.Misiones.Count)
            {
                juego.SeleccionarMision(n - 1);
                CambiarPantalla(Pantalla.DetalleMision);
            }
            else if (n == 0 || k == Keys.Escape)
            {
                CambiarPantalla(Pantalla.Base);
            }
        }

        void TeclaDetalleMision(Keys k)
        {
            if (k == Keys.Escape || k == Keys.Back) CambiarPantalla(Pantalla.Terminal);
            else if (k == Keys.S && juego.ReclamarRecompensa()) CambiarPantalla(Pantalla.Terminal);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }
    }
}