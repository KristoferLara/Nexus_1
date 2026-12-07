using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace WinForms
{
    public enum Direccion2D { Abajo = 0, Arriba = 1, Izquierda = 2, Derecha = 3 }

    public static class DireccionExt
    {
        public static PointF Vector(this Direccion2D direccion)
        {
            switch (direccion)
            {
                case Direccion2D.Izquierda: return new PointF(-1f, 0f);
                case Direccion2D.Derecha: return new PointF(1f, 0f);
                case Direccion2D.Arriba: return new PointF(0f, -1f);
                default: return new PointF(0f, 1f);
            }
        }

        public static bool EsHorizontal(this Direccion2D direccion)
        {
            return direccion == Direccion2D.Izquierda || direccion == Direccion2D.Derecha;
        }
    }

    public sealed class DetectorDobleToque
    {
        Direccion2D ultima;
        long ultimoMs = long.MinValue / 2;

        public bool Registrar(Direccion2D direccion, long ahoraMs)
        {
            bool doble = direccion == ultima && ahoraMs - ultimoMs <= Balance.VentanaDobleToqueMs;
            if (doble)
            {
                ultimoMs = long.MinValue / 2;
                return true;
            }
            ultima = direccion;
            ultimoMs = ahoraMs;
            return false;
        }

        public void Reiniciar()
        {
            ultimoMs = long.MinValue / 2;
        }
    }

    public class SlimeMapa
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float VelZ { get; set; }
        public int Vida { get; set; } = Balance.VidaSlimeBase;
        public int VidaMax { get; set; } = Balance.VidaSlimeBase;
        public bool Derrotado => Vida <= 0;
        public int TicksGolpe { get; set; }
        public int CooldownAtaque { get; set; }
        public float DirPatrullaX { get; set; }
        public float DirPatrullaY { get; set; }
        public int TicksPatrulla { get; set; }
        public bool EsJefe { get; set; }
        public bool EsIris { get; set; }
        public bool Invencible { get; set; }
        public EfectoEnemigo Efecto { get; set; }
        public bool SoltoBotiquin { get; set; }

        public bool EsPreFinal { get; set; }
        public FaseGuardian Fase { get; set; }
        public AtaqueGuardian Ataque { get; set; }
        public int TicksFase { get; set; }
        public float CargaX { get; set; }
        public float CargaY { get; set; }
        public float OndaRadio { get; set; }
        public bool GolpeoYa { get; set; }
        public int TicksMuerte { get; set; }
        public int CooldownBola { get; set; } = Random.Shared.Next(60, 140);
        public int TicksLanzar { get; set; }
    }

    public enum FaseGuardian { Perseguir, Aviso, Embestida, Onda, Recuperar }
    public enum AtaqueGuardian { Embestida, Onda }

    public class ProyectilMapa
    {
        public ClaseCadete Tipo { get; set; } = ClaseCadete.Mana;
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float VelX { get; set; }
        public float VelY { get; set; }
        public int Danio { get; set; } = Balance.DanioProyectilMana;
        public int TicksVida { get; set; } = 45;
        public int TicksCarga { get; set; } = 6;
        public bool Activo { get; set; } = true;
        public bool Cargado { get; set; }
        public bool Perforante { get; set; }
        public float Escala { get; set; } = 1f;
        public HashSet<SlimeMapa> Golpeados { get; } = new HashSet<SlimeMapa>();
    }

    public class BolaSlime
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float VelX { get; set; }
        public float VelY { get; set; }
        public EfectoEnemigo Efecto { get; set; }
        public int Danio { get; set; }
        public int TicksVida { get; set; } = 180;
    }

    public class CharcoMapa
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Radio { get; set; }
        public EfectoEnemigo Efecto { get; set; }
        public int TicksVida { get; set; }
    }

    public class RayoMapa
    {
        public float X0 { get; set; }
        public float Y0 { get; set; }
        public float X1 { get; set; }
        public float Y1 { get; set; }
        public float Z { get; set; }
        public int TicksVida { get; set; }
    }

    public class NodoMapa
    {
        public int Id { get; set; }
        public string ClaveNombre { get; set; }
        public float MapX { get; set; }
        public float MapY { get; set; }
        public bool EsJefeFinal { get; set; }
        public bool EsJefePreFinal { get; set; }
        public bool EsRutaAgua { get; set; }
        public bool Desbloqueado { get; set; }
        public bool Completado { get; set; }
        public int NivelPeligro { get; set; }
        public EfectoEnemigo Efecto { get; set; }
        public int[] Conexiones { get; set; } = Array.Empty<int>();
    }

    public class MotorExploracion
    {
        const int DuracionDash = 8;
        const int EnfriamientoDash = 28;
        const int InvulnerabilidadDash = 10;
        const int MaxPuntosEstela = 3;
        const float VelocidadDash = 13.5f;
        const int SubpasosDash = 3;
        const float VelocidadCaminar = 4.4f;
        const float VelocidadDefensa = 2.2f;
        const float VelSlimeNormal = 1.9f;
        const float VelSlimeJefe = 2.4f;
        const float VelSlimeIris = 3.2f;
        const int DuracionAlertaIris = 150;
        public const int TotalFragmentos = 4;
        const int DanioCargadoHerramienta = 36;
        const float VelocidadCarga = 3.2f;
        const float VelocidadPicada = 16f;
        const int VentanaArmadoPicada = 45;
        const int DuracionOndaPicada = 18;
        const int DuracionRayo = 14;
        const int DuracionCharco = 420;
        const int EnfriamientoCharco = 24;
        const int TicksLanzamientoBola = 16;
        const float FactorDanioBola = 0.6f;
        const float DistanciaMinimaBola = 80f;
        const float DistanciaMaximaBola = 240f;

        public float X { get; set; } = 220f;
        public float Y { get; set; } = 260f;
        public float Z { get; set; }
        public float VelZ { get; set; }
        public bool EnElAire => Z > 0f || VelZ != 0f;

        public Direccion2D Direccion { get; private set; } = Direccion2D.Abajo;
        public bool Caminando { get; private set; }
        public int FrameCaminar { get; private set; }

        public int TicksAtaque { get; private set; }
        public int TicksDefensa { get; private set; }
        public int TicksMuerteCadete { get; private set; }
        public int TicksInvulnerable { get; private set; }
        public int TicksAturdido { get; private set; }

        public int TicksDash { get; private set; }
        public int CooldownDash { get; private set; }
        public float DashDirX { get; private set; }
        public float DashDirY { get; private set; }
        public Queue<PointF> EstelaDash { get; } = new Queue<PointF>();

        public int TicksHitstop { get; private set; }
        public bool EnHitstop { get { return TicksHitstop > 0; } }

        public List<RectangleF> Obstaculos { get; } = new List<RectangleF>();
        public List<SlimeMapa> Slimes { get; } = new List<SlimeMapa>();
        public List<ProyectilMapa> Proyectiles { get; } = new List<ProyectilMapa>();
        public List<BolaSlime> BolasSlime { get; } = new List<BolaSlime>();
        public List<CharcoMapa> Charcos { get; } = new List<CharcoMapa>();
        public RayoMapa Rayo { get; private set; }

        public bool Cargando { get; private set; }
        public int TicksCarga { get; private set; }
        public bool CargaVisible { get { return Cargando && TicksCarga >= Balance.TicksCargaVisible; } }
        public bool CargaLista { get { return Cargando && TicksCarga >= Balance.TicksCargaCompleta; } }

        public bool EnPicada { get; private set; }
        public int TicksOndaPicada { get; private set; }
        public PointF PuntoPicada { get; private set; }

        public bool MapaAbierto { get; set; }
        public int NodoActual { get; private set; }
        public int NodoCursor { get; private set; }
        public List<NodoMapa> Nodos { get; } = new List<NodoMapa>();

        public bool PrologoActivo { get; set; }
        public int Reino { get; private set; }

        public bool InventarioAbierto { get; set; }
        public int CursorInventario { get; private set; }
        public int TicksAlertaIris { get; private set; }
        public bool AlertaIrisActiva { get { return TicksAlertaIris > 0; } }

        public Rectangle Limites { get { return limites; } }
        public float Horizonte { get { return limites.Top + limites.Height * Balance.FraccionHorizonte; } }
        public PointF Camara { get { return new PointF(X - limites.Left, Y - Horizonte); } }

        /// <summary>True solo cuando el cadete está en el sector inicial donde se ubica la única Base.</summary>
        public bool EstaEnZonaBase { get { return NodoActual == 0; } }

        readonly Dictionary<int, int> mascarasCompletadas = new Dictionary<int, int>();
        readonly HashSet<SlimeMapa> golpeadosEnDash = new HashSet<SlimeMapa>();
        readonly DetectorDobleToque detectorPicada = new DetectorDobleToque();
        ClaseCadete claseActual = ClaseCadete.Herramientas;
        int ticksArmadoPicada;
        int ticksCharco;

        public event Action<NodoMapa> NodoCompletado;
        public event Action<NodoMapa> AlCambiarNodo;
        public event Action<int> AlDesbloquearFragmento;
        public event Action<SlimeMapa> SlimeDerrotado;

        public bool EnCamaraNucleo
        {
            get { return NodoActual >= 0 && NodoActual < Nodos.Count && Nodos[NodoActual].EsJefeFinal; }
        }

        Rectangle limites = Rectangle.Empty;

        static float Dentro(float valor, float minimo, float maximo)
        {
            if (maximo < minimo) return minimo;
            return Math.Max(minimo, Math.Min(valor, maximo));
        }

        // ------------------------------------------------------------------
        //  INVENTARIO / PROGRESO
        // ------------------------------------------------------------------

        public List<int> FragmentosObtenidos()
        {
            int mascara = MascaraCompletados(Juego.ReinoGenesis);
            var lista = new List<int>();
            for (int id = 1; id <= TotalFragmentos; id++)
                if ((mascara & (1 << id)) != 0) lista.Add(id);
            return lista;
        }

        public void AlternarInventario()
        {
            InventarioAbierto = !InventarioAbierto;
            CursorInventario = 0;
            if (InventarioAbierto) MapaAbierto = false;
        }

        public void CerrarInventario()
        {
            InventarioAbierto = false;
            CursorInventario = 0;
        }

        public void MoverCursorInventario(int delta)
        {
            int total = FragmentosObtenidos().Count + 1;
            CursorInventario = (CursorInventario + delta + total) % total;
        }

        public void ReiniciarMundo()
        {
            Nodos.Clear();
            Obstaculos.Clear();
            Slimes.Clear();
            Proyectiles.Clear();
            MapaAbierto = false;
            CerrarInventario();
            TicksAlertaIris = 0;
            LimpiarCombate();
            TicksHitstop = 0;
            TicksAturdido = 0;
            NodoActual = 0;
            NodoCursor = 0;
        }

        public void ReiniciarProgreso()
        {
            mascarasCompletadas.Clear();
            Reino = Juego.ReinoGenesis;
            ReiniciarMundo();
        }

        public void CambiarReino(int reino)
        {
            if (reino == Reino && Nodos.Count > 0) return;
            Reino = reino;
            ReiniciarMundo();
        }

        public int MascaraCompletados(int reino)
        {
            int mascara;
            mascarasCompletadas.TryGetValue(reino, out mascara);
            return mascara;
        }

        public void RestaurarCompletados(int reino, int mascara)
        {
            mascarasCompletadas[reino] = mascara;
            if (reino == Reino) Nodos.Clear();
        }

        void AplicarMascara()
        {
            int mascara = MascaraCompletados(Reino);
            foreach (var nodo in Nodos)
                if (nodo.Id > 0 && (mascara & (1 << nodo.Id)) != 0) nodo.Completado = true;
        }
        // ------------------------------------------------------------------
        //  MAPA DE NODOS Y TRANSICIÓN CAMINANDO
        // ------------------------------------------------------------------
        public void ConfigurarSalaInicial(Rectangle campo)
        {
            limites = campo;
            MapaAbierto = false;
            CerrarInventario();
            if (Nodos.Count == 0) InicializarMapaRegional();
            if (NodoActual < 0 || NodoActual >= Nodos.Count) NodoActual = 0;
            NodoCursor = NodoActual;
            ConfigurarSalaPorNodo(Nodos[NodoActual]);
        }
        static NodoMapa Nodo(int id, string clave, float mapX, float mapY, int peligro, EfectoEnemigo efecto,
        int[] conexiones, bool jefeFinal = false, bool rutaAgua = false, bool basePropia = false, bool preFinal = false)
        {
            return new NodoMapa
            {
                Id = id,
                ClaveNombre = clave,
                MapX = mapX,
                MapY = mapY,
                NivelPeligro = peligro,
                Efecto = efecto,
                Conexiones = conexiones,
                EsJefeFinal = jefeFinal,
                EsJefePreFinal = preFinal,
                EsRutaAgua = rutaAgua,
                Desbloqueado = true,
                Completado = basePropia
            };
        }
        void InicializarMapaRegional()
        {
            Nodos.Clear();
            // Nodo 0: La única Base del mundo (conectada hacia la derecha con la primera zona)
            Nodos.Add(Nodo(0, "mapa.nodo.base", 0.14f, 0.72f, 1, EfectoEnemigo.Ninguno, new[] { 1 }, basePropia: true));
            if (Reino == Juego.ReinoOmega)
            {
                Nodos.Add(Nodo(1, "mapa.nodo.omega_patio", 0.36f, 0.58f, 1, EfectoEnemigo.Roca, new[] { 0, 2 }));
                Nodos.Add(Nodo(2, "mapa.nodo.omega_campamento", 0.58f, 0.34f, 2, EfectoEnemigo.Vapor, new[] { 1, 3 }));
                Nodos.Add(Nodo(3, "mapa.nodo.omega_umbral", 0.82f, 0.50f, 3, EfectoEnemigo.Electricidad, new[] { 2 }, jefeFinal: true));
            }
            else
            {
                Nodos.Add(Nodo(1, "mapa.nodo.pradera", 0.34f, 0.56f, 2, EfectoEnemigo.Liquido, new[] { 0, 2, 3 }));
                Nodos.Add(Nodo(2, "mapa.nodo.ruinas", 0.52f, 0.28f, 3, EfectoEnemigo.Fuego, new[] { 1, 5 }));
                Nodos.Add(Nodo(3, "mapa.nodo.lago", 0.56f, 0.74f, 3, EfectoEnemigo.Veneno, new[] { 1, 5 }, rutaAgua: true));
                Nodos.Add(Nodo(4, "mapa.nodo.nucleo_jefe", 0.90f, 0.48f, 5, EfectoEnemigo.Electricidad, new[] { 5 }, jefeFinal: true));
                Nodos.Add(Nodo(5, "Guardián del Núcleo", 0.72f, 0.48f, 4, EfectoEnemigo.Ninguno, new[] { 2, 3, 4 }, preFinal: true));
            }
            AplicarMascara();
            ActualizarDesbloqueos();
            NodoActual = 0;
            NodoCursor = 0;
        }
        void ActualizarDesbloqueos()
        {
            foreach (var nodo in Nodos)
            {
                if (nodo.Id == 0)
                {
                    nodo.Desbloqueado = true;
                }
                else if (nodo.EsJefeFinal)
                {
                    nodo.Desbloqueado = Nodos.Where(otro => !otro.EsJefeFinal).All(otro => otro.Completado);
                }
                else if (nodo.EsJefePreFinal)
                {
                    nodo.Desbloqueado = Nodos.Where(otro => !otro.EsJefeFinal && !otro.EsJefePreFinal).All(otro => otro.Completado);
                }
                else
                {
                    nodo.Desbloqueado = nodo.Conexiones.Any(id => id >= 0 && id < Nodos.Count
                    && !Nodos[id].EsJefeFinal && !Nodos[id].EsJefePreFinal && Nodos[id].Completado);
                }
            }
        }
        void VerificarNodoCompletado()
        {
            if (NodoActual < 0 || NodoActual >= Nodos.Count) return;
            NodoMapa nodo = Nodos[NodoActual];
            if (nodo.Completado || Slimes.Count == 0) return;
            if (Slimes.Any(s => !s.Derrotado)) return;
            nodo.Completado = true;
            mascarasCompletadas[Reino] = MascaraCompletados(Reino) | (1 << nodo.Id);
            ActualizarDesbloqueos();
            NodoCompletado?.Invoke(nodo);
            if (Reino == Juego.ReinoGenesis && nodo.Id >= 1 && nodo.Id <= TotalFragmentos)
            {
                if (!nodo.EsJefeFinal) TicksAlertaIris = DuracionAlertaIris;
                AlDesbloquearFragmento?.Invoke(nodo.Id);
            }
        }
        /// 
        /// El mapa [M] ahora es solo visual/informativo: no permite seleccionar otro nodo ni teletransportarse.
        /// 
        public void MoverCursorMapa(int delta)
        {
            NodoCursor = NodoActual;
        }
        public bool ViajarANodoSeleccionado()
        {
            return false;
        }
        /// 
        /// Devuelve los nodos vecinos accesibles hacia la derecha (true) o izquierda (false) en el mapa.
        /// 
        public List<NodoMapa> ObtenerSalidas(bool haciaDerecha)
        {
            var resultado = new List<NodoMapa>();
            if (NodoActual < 0 || NodoActual >= Nodos.Count) return resultado;
            NodoMapa actual = Nodos[NodoActual];
            foreach (int idVecino in actual.Conexiones)
            {
                if (idVecino < 0 || idVecino >= Nodos.Count) continue;
                NodoMapa vecino = Nodos[idVecino];
                if (!vecino.Desbloqueado) continue;
                bool estaADerecha = vecino.MapX >= actual.MapX;
                if (estaADerecha == haciaDerecha)
                    resultado.Add(vecino);
            }
            resultado.Sort((a, b) => a.MapY.CompareTo(b.MapY));
            return resultado;
        }
        void VerificarCruceDeZona(float intentoX)
        {
            if (Nodos.Count == 0 || NodoActual < 0 || NodoActual >= Nodos.Count) return;
            NodoMapa actual = Nodos[NodoActual];
            bool cruzandoDerecha = intentoX >= limites.Right - 16f;
            bool cruzandoIzquierda = intentoX <= limites.Left + 16f;
            if (!cruzandoDerecha && !cruzandoIzquierda) return;
            // No dejar avanzar a una zona nueva sin limpiar los enemigos de la zona actual
            if (cruzandoDerecha && !actual.Completado) return;
            var salidas = ObtenerSalidas(cruzandoDerecha);
            if (salidas.Count == 0) return;
            NodoMapa destino;
            if (salidas.Count == 1)
            {
                destino = salidas[0];
            }
            else
            {
                float mitadVertical = (Horizonte + limites.Bottom) / 2f;
                destino = Y < mitadVertical ? salidas[0] : salidas[salidas.Count - 1];
            }
            float posYPrev = Y;
            NodoActual = destino.Id;
            NodoCursor = NodoActual;
            ConfigurarSalaPorNodo(destino);
            X = cruzandoDerecha ? (limites.Left + 36f) : (limites.Right - 36f);
            Y = Dentro(posYPrev, Horizonte + 30f, limites.Bottom - 30f);
            AlCambiarNodo?.Invoke(destino);
        }
        // ------------------------------------------------------------------
        //  SALAS
        // ------------------------------------------------------------------
        void ConfigurarSalaPorNodo(NodoMapa nodo)
        {
            X = Dentro(190f, limites.Left + 14, limites.Right - 14);
            Y = (Horizonte + limites.Bottom) / 2f;
            Z = 0f;
            VelZ = 0f;
            Caminando = false;
            FrameCaminar = 0;
            TicksAtaque = 0;
            TicksDefensa = 0;
            TicksInvulnerable = 0;
            TicksAturdido = 0;
            TicksMuerteCadete = 0;
            TicksHitstop = 0;
            TicksDash = 0;
            CooldownDash = 0;
            LimpiarCombate();
            EstelaDash.Clear();
            golpeadosEnDash.Clear();
            Proyectiles.Clear();
            Obstaculos.Clear();
            Slimes.Clear();
            float L = limites.Left;
            float T = Horizonte;
            float ancho = limites.Width;
            float alto = limites.Bottom - T;
            bool despejada = nodo.Completado;
            if (nodo.Id == 0)
            {
                Obstaculos.Add(CrearObstaculo(L + ancho * 0.45f, T + alto * 0.22f, 110, 80));
                Obstaculos.Add(CrearObstaculo(L + ancho * 0.65f, T + alto * 0.62f, 110, 80));
            }
            else if (nodo.EsJefePreFinal)
            {
                Obstaculos.Add(CrearObstaculo(L + ancho * 0.30f, T + alto * 0.18f, 90, 90));
                Obstaculos.Add(CrearObstaculo(L + ancho * 0.55f, T + alto * 0.62f, 90, 90));
                if (!despejada)
                {
                    SlimeMapa guardian = CrearSlime(L + ancho * 0.80f, T + alto / 2f, Balance.VidaGuardian, true, EfectoEnemigo.Ninguno);
                    guardian.EsPreFinal = true;
                    guardian.Fase = FaseGuardian.Perseguir;
                    Slimes.Add(guardian);
                }
            }
            else if (nodo.EsJefeFinal)
            {
                Obstaculos.Add(CrearObstaculo(L + ancho * 0.29f, T + 60, 90, 90));
                Obstaculos.Add(CrearObstaculo(L + ancho * 0.29f, limites.Bottom - 150, 90, 90));
                if (!despejada)
                {
                    SlimeMapa iris = CrearSlime(L + ancho - 180, T + alto / 2f, Balance.VidaJefe, true, EfectoEnemigo.Ninguno);
                    iris.EsIris = Reino == Juego.ReinoGenesis;
                    iris.Invencible = PrologoActivo && Reino == Juego.ReinoGenesis;
                    Slimes.Add(iris);
                    Slimes.Add(CrearSlime(L + ancho - 260, T + 110, Balance.VidaEscolta, false, nodo.Efecto));
                }
            }
            else
            {
                Obstaculos.Add(CrearObstaculo(L + ancho * 0.32f, T + alto * 0.15f, 130, 85));
                Obstaculos.Add(CrearObstaculo(L + ancho * 0.56f, limites.Bottom - alto * 0.32f, 110, 100));
                if (!despejada)
                {
                    int cantidad = nodo.NivelPeligro + 1;
                    int vida = Balance.VidaSlimeBase + nodo.NivelPeligro * Balance.VidaSlimePorPeligro;
                    for (int i = 0; i < cantidad; i++)
                    {
                        float x = L + ancho * (0.45f + i * 0.10f);
                        float y = T + alto * 0.19f + (i % 2) * alto * 0.39f;
                        Slimes.Add(CrearSlime(x, y, vida, false, nodo.Efecto));
                    }
                }
            }
        }
        RectangleF CrearObstaculo(float x, float y, float ancho, float alto)
        {
            float px = Dentro(x, limites.Left, limites.Right - ancho);
            float py = Dentro(y, Horizonte, limites.Bottom - alto);
            return new RectangleF(px, py, ancho, alto);
        }
        SlimeMapa CrearSlime(float x, float y, int vida, bool esJefe, EfectoEnemigo efecto)
        {
            vida = Math.Max(1, (int)Math.Round(vida * efecto.Propiedades().MultVida));
            var slime = new SlimeMapa
            {
                X = Dentro(x, limites.Left + 40, limites.Right - 40),
                Y = Dentro(y, Horizonte + 30, limites.Bottom - 30),
                Vida = vida,
                VidaMax = vida,
                EsJefe = esJefe,
                Efecto = efecto
            };
            for (int i = 0; i < 40 && !PuedeMoverseA(slime.X, slime.Y); i++)
            {
                if (i % 2 == 0)
                    slime.X = Dentro(slime.X - 24f, limites.Left + 40, limites.Right - 40);
                else
                    slime.Y = Dentro(slime.Y + 24f, Horizonte + 30, limites.Bottom - 30);
            }
            return slime;
        }
        void AjustarALimites(Rectangle nuevos)
        {
            limites = nuevos;
            EstelaDash.Clear();
            X = Dentro(X, limites.Left + 14, limites.Right - 14);
            Y = Dentro(Y, Horizonte + 6, limites.Bottom - 10);
            foreach (var s in Slimes)
            {
                s.X = Dentro(s.X, limites.Left + 14, limites.Right - 14);
                s.Y = Dentro(s.Y, Horizonte + 6, limites.Bottom - 10);
            }
            for (int i = 0; i < Obstaculos.Count; i++)
            {
                RectangleF o = Obstaculos[i];
                Obstaculos[i] = new RectangleF(
                Dentro(o.X, limites.Left, limites.Right - o.Width),
                Dentro(o.Y, Horizonte, limites.Bottom - o.Height),
                o.Width,
                o.Height);
            }
        }
        // ------------------------------------------------------------------
        //  ACCIONES DEL CADETE
        // ------------------------------------------------------------------
        public void Saltar()
        {
            if (!EnElAire)
                VelZ = 11.5f;
        }
        public void EjecutarDash(ClaseCadete clase)
        {
            EjecutarDash(clase, Direccion);
        }
        public void EjecutarDash(ClaseCadete clase, Direccion2D direccion)
        {
            claseActual = clase;
            if (!clase.PuedeDash()) return;
            if (TicksDash > 0 || CooldownDash > 0 || TicksAturdido > 0 || EnPicada) return;
            PointF v = direccion.Vector();
            Direccion = direccion;
            DashDirX = v.X;
            DashDirY = v.Y;
            TicksDash = DuracionDash;
            CancelarCarga();
            CooldownDash = EnfriamientoDash;
            TicksInvulnerable = Math.Max(TicksInvulnerable, InvulnerabilidadDash);
            EstelaDash.Clear();
            golpeadosEnDash.Clear();
        }
        public void Atacar(Cadete cadete, ClaseCadete clase)
        {
            if (TicksAtaque > 0 || TicksAturdido > 0) return;
            claseActual = clase;
            TicksAtaque = 10;
            if (clase.AtacaADistancia())
            {
                Disparar(clase);
                return;
            }
            PointF v = Direccion.Vector();
            const float alcance = 54f;
            float cx = X + v.X * alcance;
            float cy = Y + v.Y * alcance;
            var hitboxEspada = new RectangleF(cx - 28, cy - 28, 56, 56);
            foreach (var s in Slimes)
            {
                if (s.Derrotado) continue;
                if (!hitboxEspada.IntersectsWith(CajaSlime(s))) continue;
                float dx = s.X - X;
                float dy = s.Y - Y;
                float dist = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
                DanarSlime(s, Balance.DanioEspada, (dx / dist) * 24f, (dy / dist) * 24f, Balance.HitstopGolpe, cadete);
            }
        }
        void Disparar(ClaseCadete clase)
        {
            bool mana = clase == ClaseCadete.Mana;
            PointF v = Direccion.Vector();
            bool herramienta = clase == ClaseCadete.Herramientas;
            float velocidad = mana ? 9.5f : herramienta ? 9f : 11f;
            float offset = mana ? 34f : 36f;
            Proyectiles.Add(new ProyectilMapa
            {
                Tipo = clase,
                X = X + v.X * offset,
                Y = Y + v.Y * offset,
                Z = Z + (mana ? 20f : 18f),
                VelX = v.X * velocidad,
                VelY = v.Y * velocidad,
                Danio = mana ? Balance.DanioProyectilMana : herramienta ? Balance.DanioProyectilHerramienta : Balance.DanioProyectilArmamento,
                TicksCarga = mana ? 6 : 2,
                TicksVida = mana ? 45 : herramienta ? 30 : 72
            });
        }
        public void IniciarCarga(ClaseCadete clase)
        {
            claseActual = clase;
            if (Cargando || TicksAturdido > 0 || TicksDash > 0 || EnPicada) return;
            Cargando = true;
            TicksCarga = 0;
        }
        public bool SoltarCarga(Cadete cadete, ClaseCadete clase)
        {
            claseActual = clase;
            if (!Cargando) return false;
            bool lista = CargaLista;
            CancelarCarga();
            if (!lista || TicksAturdido > 0) return false;
            TicksAtaque = 16;
            if (clase == ClaseCadete.Armamento) LanzarRayo(cadete);
            else DispararCargado(clase);
            return true;
        }
        public void CancelarCarga()
        {
            Cargando = false;
            TicksCarga = 0;
        }
        void ActualizarCarga()
        {
            if (TicksAturdido > 0 || TicksDash > 0 || EnPicada)
            {
                CancelarCarga();
                return;
            }
            if (TicksCarga < Balance.TicksCargaCompleta) TicksCarga++;
        }
        void DispararCargado(ClaseCadete clase)
        {
            PointF v = Direccion.Vector();
            var p = new ProyectilMapa
            {
                Tipo = clase,
                Cargado = true,
                TicksCarga = 0,
                X = X + v.X * 40f,
                Y = Y + v.Y * 40f,
                Z = Z + 20f
            };
            float velocidad;
            switch (clase)
            {
                case ClaseCadete.Fisico:
                    velocidad = 14f;
                    p.Danio = Balance.DanioCargadoFisico;
                    p.Perforante = true;
                    p.Escala = 2f;
                    p.TicksVida = 300;
                    break;
                case ClaseCadete.Mana:
                    velocidad = 8.5f;
                    p.Danio = Balance.DanioCargadoMana;
                    p.Escala = 2.4f;
                    p.TicksVida = 70;
                    break;
                default:
                    velocidad = 9.5f;
                    p.Danio = DanioCargadoHerramienta;
                    p.Escala = 2f;
                    p.TicksVida = 55;
                    break;
            }
            p.VelX = v.X * velocidad;
            p.VelY = v.Y * velocidad;
            Proyectiles.Add(p);
        }
        void LanzarRayo(Cadete cadete)
        {
            PointF v = Direccion.Vector();
            float ox = X + v.X * 30f;
            float oy = Y + v.Y * 30f;
            float ex = ox;
            float ey = oy;
            while (limites.Contains((int)(ex + v.X * 8f), (int)(ey + v.Y * 8f)))
            {
                float nx = ex + v.X * 8f;
                float ny = ey + v.Y * 8f;
                var punto = new RectangleF(nx - 4f, ny - 4f, 8f, 8f);
                if (Obstaculos.Any(o => o.IntersectsWith(punto))) break;
                ex = nx;
                ey = ny;
            }
            Rayo = new RayoMapa { X0 = ox, Y0 = oy, X1 = ex, Y1 = ey, Z = Z + 20f, TicksVida = DuracionRayo };
            const float grosor = 38f;
            var zona = new RectangleF(Math.Min(ox, ex) - grosor / 2f, Math.Min(oy, ey) - grosor / 2f,
                Math.Abs(ex - ox) + grosor, Math.Abs(ey - oy) + grosor);
            BolasSlime.RemoveAll(b => zona.Contains(b.X, b.Y));
            foreach (var s in Slimes)
            {
                if (s.Derrotado || !zona.IntersectsWith(CajaSlime(s))) continue;
                DanarSlime(s, Balance.DanioCargadoRayo, v.X * 30f, v.Y * 30f, Balance.HitstopDash + 2, cadete);
            }
        }
        public void PulsarAbajo(long ahoraMs, ClaseCadete clase)
        {
            claseActual = clase;
            if (!clase.PuedePicada() || !EnElAire || EnPicada) return;
            if (detectorPicada.Registrar(Direccion2D.Abajo, ahoraMs)) ticksArmadoPicada = VentanaArmadoPicada;
        }
        public bool IntentarPicada(ClaseCadete clase)
        {
            claseActual = clase;
            if (!clase.PuedePicada() || !EnElAire || EnPicada || TicksAturdido > 0 || ticksArmadoPicada <= 0) return false;
            ticksArmadoPicada = 0;
            CancelarCarga();
            EnPicada = true;
            VelZ = -VelocidadPicada;
            TicksInvulnerable = Math.Max(TicksInvulnerable, 8);
            return true;
        }
        void AterrizarPicada(Cadete cadete)
        {
            PuntoPicada = new PointF(X, Y);
            TicksOndaPicada = DuracionOndaPicada;
            TicksHitstop = Math.Max(TicksHitstop, 2);
            float radio = Balance.RadioPicada;
            foreach (var s in Slimes)
            {
                if (s.Derrotado) continue;
                float dx = s.X - X;
                float dy = s.Y - Y;
                float dist = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
                if (dist > radio + 20f) continue;
                DanarSlime(s, Balance.DanioPicada, (dx / dist) * 30f, (dy / dist) * 30f, Balance.HitstopDash + 1, cadete);
            }
            BolasSlime.RemoveAll(b => (b.X - X) * (b.X - X) + (b.Y - Y) * (b.Y - Y) <= radio * radio);
        }
        void LimpiarCombate()
        {
            Proyectiles.Clear();
            BolasSlime.Clear();
            Charcos.Clear();
            Rayo = null;
            CancelarCarga();
            EnPicada = false;
            ticksArmadoPicada = 0;
            TicksOndaPicada = 0;
            ticksCharco = 0;
            detectorPicada.Reiniciar();
        }
        public void Defender()
        {
            if (TicksDefensa > 0) return;
            TicksDefensa = 14;
            CancelarCarga();
        }
        static RectangleF CajaSlime(SlimeMapa s)
        {
            return new RectangleF(s.X - 20, s.Y - 20, 40, 40);
        }
        bool DanarSlime(SlimeMapa s, int danioBase, float empujeX, float empujeY, int hitstop, Cadete cadete)
        {
            if (s.Derrotado) return false;
            if (s.Invencible)
            {
                s.TicksGolpe = 6;
                return false;
            }
            int danio = Math.Max(1, (int)Math.Round(danioBase * s.Efecto.Propiedades().MultDanioRecibido * s.Efecto.MultInfligidoA(claseActual)));
            if (s.EsPreFinal && s.Fase == FaseGuardian.Recuperar) danio = (int)Math.Round(danio * 1.5);
            s.Vida = Math.Max(0, s.Vida - danio);
            s.TicksGolpe = 8;
            s.TicksLanzar = 0;
            EmpujarSlime(s, empujeX, empujeY);
            TicksHitstop = Math.Max(TicksHitstop, hitstop);
            if (s.Derrotado)
            {
                if (s.EsPreFinal)
                {
                    s.TicksMuerte = 1;
                    TicksHitstop = Math.Max(TicksHitstop, Balance.HitstopMuerteJefe);
                }
                if (cadete != null)
                {
                    cadete.GanarExperiencia(s.EsJefe ? Balance.XpJefe : Balance.XpSlime);
                    if (!s.EsJefe)
                    {
                        cadete.GanarPoder(Balance.PoderPorSlime);
                        if (Random.Shared.NextDouble() < Balance.ProbBotiquinSlime)
                        {
                            cadete.RecolectarRecurso();
                            s.SoltoBotiquin = true;
                        }
                    }
                }
                if (!s.EsPreFinal && s.Efecto.DanioCharco() > 0)
                    Charcos.Add(new CharcoMapa { X = s.X, Y = s.Y, Radio = s.EsJefe ? 46f : 30f, Efecto = s.Efecto, TicksVida = DuracionCharco });
                SlimeDerrotado?.Invoke(s);
            }
            return true;
        }
        void EmpujarSlime(SlimeMapa s, float dx, float dy)
        {
            if (PuedeMoverseA(s.X + dx, s.Y)) s.X += dx;
            if (PuedeMoverseA(s.X, s.Y + dy)) s.Y += dy;
        }
        // ------------------------------------------------------------------
        //  ACTUALIZACIÓN POR TICK
        // ------------------------------------------------------------------
        public void Actualizar(int tick, float moveX, float moveY, Rectangle limitesSala, Cadete cadete, ClaseCadete clase)
        {
            claseActual = clase;
            if (limitesSala != limites) AjustarALimites(limitesSala);
            if (cadete != null && cadete.Vida <= 0)
            {
                TicksMuerteCadete++;
                Caminando = false;
                TicksDash = 0;
                return;
            }
            if (TicksHitstop > 0)
            {
                TicksHitstop--;
                return;
            }
            if (TicksAtaque > 0) TicksAtaque--;
            if (TicksDefensa > 0) TicksDefensa--;
            if (TicksInvulnerable > 0) TicksInvulnerable--;
            if (TicksAturdido > 0) TicksAturdido--;
            if (CooldownDash > 0) CooldownDash--;
            if (TicksAlertaIris > 0) TicksAlertaIris--;
            if (ticksArmadoPicada > 0) ticksArmadoPicada--;
            if (TicksOndaPicada > 0) TicksOndaPicada--;
            if (Rayo != null && --Rayo.TicksVida <= 0) Rayo = null;
            if (Cargando) ActualizarCarga();
            if (TicksDash > 0)
            {
                MoverDash(cadete);
            }
            else
            {
                if (EstelaDash.Count > 0) EstelaDash.Dequeue();
                MoverCaminando(tick, moveX, moveY);
            }
            AplicarSalto(cadete);
            ActualizarSlimes(cadete);
            ActualizarProyectiles(cadete);
            ActualizarBolasSlime(cadete);
            ActualizarCharcos(cadete);
            VerificarNodoCompletado();
        }
        void MoverDash(Cadete cadete)
        {
            TicksDash--;
            Caminando = true;
            EstelaDash.Enqueue(new PointF(X, Y - Z));
            if (EstelaDash.Count > MaxPuntosEstela) EstelaDash.Dequeue();
            float paso = VelocidadDash / SubpasosDash;
            for (int i = 0; i < SubpasosDash; i++)
            {
                float nx = X + DashDirX * paso;
                float ny = Y + DashDirY * paso;
                if (PuedeMoverseA(nx, Y)) X = nx;
                if (PuedeMoverseA(X, ny)) Y = ny;
            }
            var cuerpo = new RectangleF(X - 22, Y - 28, 44, 44);
            foreach (var s in Slimes)
            {
                if (s.Derrotado || golpeadosEnDash.Contains(s)) continue;
                if (!cuerpo.IntersectsWith(CajaSlime(s))) continue;
                golpeadosEnDash.Add(s);
                DanarSlime(s, Balance.DanioDash, DashDirX * 28f, DashDirY * 28f, Balance.HitstopDash, cadete);
            }
        }
        void MoverCaminando(int tick, float moveX, float moveY)
        {
            if (moveX != 0 && moveY != 0)
            {
                if (Direccion.EsHorizontal()) moveX = 0;
                else moveY = 0;
            }
            Caminando = (moveX != 0 || moveY != 0) && TicksAturdido == 0;
            if (!Caminando)
            {
                FrameCaminar = 0;
                return;
            }
            float velocidad = TicksDefensa > 0 ? VelocidadDefensa : VelocidadCaminar;
            float nx = X + Math.Sign(moveX) * velocidad;
            float ny = Y + Math.Sign(moveY) * velocidad;
            if (moveX != 0) Direccion = moveX < 0 ? Direccion2D.Izquierda : Direccion2D.Derecha;
            else Direccion = moveY < 0 ? Direccion2D.Arriba : Direccion2D.Abajo;
            if (PuedeMoverseA(nx, Y))
            {
                X = nx;
            }
            else if (moveX != 0)
            {
                VerificarCruceDeZona(nx);
            }
            if (PuedeMoverseA(X, ny)) Y = ny;
            if (tick % 6 == 0) FrameCaminar = (FrameCaminar + 1) % 4;
        }
        void AplicarSalto(Cadete cadete)
        {
            if (!EnElAire) return;
            Z += VelZ;
            VelZ -= 1.15f;
            if (Z <= 0f)
            {
                Z = 0f;
                VelZ = 0f;
                if (EnPicada)
                {
                    EnPicada = false;
                    AterrizarPicada(cadete);
                }
            }
        }
        bool PuedeMoverseA(float nx, float ny)
        {
            var pies = new RectangleF(nx - 14, ny - 6, 28, 16);
            if (!limites.Contains(Rectangle.Round(pies)) || pies.Top < Horizonte) return false;
            foreach (var obs in Obstaculos)
                if (pies.IntersectsWith(obs)) return false;
            return true;
        }
        void ActualizarProyectiles(Cadete cadete)
        {
            for (int i = Proyectiles.Count - 1; i >= 0; i--)
            {
                var p = Proyectiles[i];
                if (!p.Activo)
                {
                    Proyectiles.RemoveAt(i);
                    continue;
                }
                if (p.TicksCarga > 0)
                {
                    p.TicksCarga--;
                    p.X = X + Math.Sign(p.VelX) * 34f;
                    p.Y = Y + Math.Sign(p.VelY) * 34f;
                    p.Z = Z + 20f;
                    continue;
                }
                p.X += p.VelX;
                p.Y += p.VelY;
                p.TicksVida--;
                if ((!p.Perforante && p.TicksVida <= 0) || !limites.Contains((int)p.X, (int)p.Y))
                {
                    p.Activo = false;
                    continue;
                }
                float lado = 28f * p.Escala;
                var hitProyectil = new RectangleF(p.X - lado / 2f, p.Y - lado / 2f, lado, lado);
                if (!p.Perforante && Obstaculos.Any(obs => hitProyectil.IntersectsWith(obs)))
                {
                    p.Activo = false;
                    continue;
                }
                foreach (var s in Slimes)
                {
                    if (s.Derrotado || !hitProyectil.IntersectsWith(CajaSlime(s))) continue;
                    if (p.Perforante)
                    {
                        if (p.Golpeados.Add(s))
                            DanarSlime(s, p.Danio, p.VelX * 1.4f, p.VelY * 1.4f, Balance.HitstopGolpe, cadete);
                        continue;
                    }
                    DanarSlime(s, p.Danio, p.VelX * 1.4f, p.VelY * 1.4f, Balance.HitstopGolpe, cadete);
                    p.Activo = false;
                    break;
                }
            }
        }
        void ActualizarSlimes(Cadete cadete)
        {
            foreach (var s in Slimes)
            {
                if (s.Derrotado)
                {
                    if (s.TicksMuerte > 0 && s.TicksMuerte <= Balance.DuracionMuerteJefe) s.TicksMuerte++;
                    continue;
                }
                if (s.TicksGolpe > 0) s.TicksGolpe--;
                if (s.CooldownAtaque > 0) s.CooldownAtaque--;
                if (s.EsPreFinal)
                {
                    ActualizarGuardian(s, cadete);
                    continue;
                }
                if (s.Z > 0f || s.VelZ != 0f)
                {
                    s.Z += s.VelZ;
                    s.VelZ -= 1.1f;
                    if (s.Z <= 0f) { s.Z = 0f; s.VelZ = 0f; }
                }
                PropiedadesEfecto efecto = s.Efecto.Propiedades();
                float dx = X - s.X;
                float dy = Y - s.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                ActualizarLanzamientoBola(s, dx, dy, dist);
                if (dist < 240f)
                {
                    if (dist > 36f)
                    {
                        float vel = (s.EsIris ? VelSlimeIris : s.EsJefe ? VelSlimeJefe : VelSlimeNormal) * efecto.MultVelocidad * (s.TicksLanzar > 0 ? 0f : 1f);
                        float nx = s.X + (dx / dist) * vel;
                        float ny = s.Y + (dy / dist) * vel;
                        if (PuedeMoverseA(nx, s.Y)) s.X = nx;
                        if (PuedeMoverseA(s.X, ny)) s.Y = ny;
                    }
                    else if (s.CooldownAtaque == 0)
                    {
                        s.VelZ = 7.5f;
                        s.CooldownAtaque = 55;
                        if (Z < 18f && TicksInvulnerable == 0)
                        {
                            if (TicksDefensa > 0)
                            {
                                float d = Math.Max(1f, dist);
                                EmpujarSlime(s, -(dx / d) * 45f, -(dy / d) * 45f);
                                s.TicksGolpe = 10;
                            }
                            else if (cadete != null)
                            {
                                int baseContacto = s.EsIris ? Balance.DanioContactoIris
                                : s.EsJefe ? Balance.DanioContactoJefe
                                : Balance.DanioContactoSlime;
                                int danio = (int)Math.Round(baseContacto * efecto.MultDanioContacto) + efecto.DanioExtraContacto;
                                danio = Math.Max(1, (int)Math.Round(danio * s.Efecto.MultRecibidoPor(claseActual)));
                                cadete.RecibirDanio(danio);
                                TicksInvulnerable = 30;
                                if (efecto.TicksAturdir > 0) TicksAturdido = efecto.TicksAturdir;
                            }
                        }
                    }
                }
                else
                {
                    if (s.TicksPatrulla <= 0)
                    {
                        s.TicksPatrulla = Random.Shared.Next(40, 100);
                        double ang = Random.Shared.NextDouble() * Math.PI * 2;
                        s.DirPatrullaX = (float)Math.Cos(ang) * 1.1f;
                        s.DirPatrullaY = (float)Math.Sin(ang) * 1.1f;
                    }
                    s.TicksPatrulla--;
                    if (PuedeMoverseA(s.X + s.DirPatrullaX, s.Y + s.DirPatrullaY))
                    {
                        s.X += s.DirPatrullaX;
                        s.Y += s.DirPatrullaY;
                    }
                    else
                    {
                        s.TicksPatrulla = 0;
                    }
                }
            }
        }
        static bool DisparaBolas(EfectoEnemigo efecto)
        {
            return efecto != EfectoEnemigo.Ninguno && efecto != EfectoEnemigo.Roca;
        }

        static float VelocidadBola(EfectoEnemigo efecto)
        {
            switch (efecto)
            {
                case EfectoEnemigo.Electricidad: return 6.2f;
                case EfectoEnemigo.Fuego: return 4.8f;
                case EfectoEnemigo.Vapor: return 4.2f;
                default: return 3.6f;
            }
        }

        void ActualizarLanzamientoBola(SlimeMapa s, float dx, float dy, float dist)
        {
            if (!DisparaBolas(s.Efecto) || s.EsIris || dist >= DistanciaMaximaBola)
            {
                s.TicksLanzar = 0;
                return;
            }
            if (s.TicksLanzar > 0)
            {
                s.TicksLanzar--;
                if (s.TicksLanzar == 0)
                {
                    LanzarBola(s, dx, dy, dist);
                    s.CooldownBola = Random.Shared.Next(110, 190);
                }
                return;
            }
            if (s.CooldownBola > 0)
            {
                s.CooldownBola--;
                return;
            }
            if (dist > DistanciaMinimaBola) s.TicksLanzar = TicksLanzamientoBola;
        }

        void LanzarBola(SlimeMapa s, float dx, float dy, float dist)
        {
            float d = Math.Max(1f, dist);
            float vel = VelocidadBola(s.Efecto);
            PropiedadesEfecto efecto = s.Efecto.Propiedades();
            int danio = Math.Max(1, (int)Math.Round(Balance.DanioContactoSlime * FactorDanioBola * efecto.MultDanioContacto));
            BolasSlime.Add(new BolaSlime
            {
                X = s.X,
                Y = s.Y,
                Z = s.Z + 12f,
                VelX = dx / d * vel,
                VelY = dy / d * vel,
                Efecto = s.Efecto,
                Danio = danio
            });
        }

        void DanarCadetePorEfecto(Cadete cadete, float danioBase, EfectoEnemigo efecto)
        {
            int danio = Math.Max(1, (int)Math.Round(danioBase * efecto.MultRecibidoPor(claseActual)));
            cadete.RecibirDanio(danio);
        }

        void ActualizarBolasSlime(Cadete cadete)
        {
            for (int i = BolasSlime.Count - 1; i >= 0; i--)
            {
                var b = BolasSlime[i];
                b.X += b.VelX;
                b.Y += b.VelY;
                b.TicksVida--;
                var caja = new RectangleF(b.X - 8f, b.Y - 8f, 16f, 16f);
                if (b.TicksVida <= 0 || !limites.Contains((int)b.X, (int)b.Y) || Obstaculos.Any(o => o.IntersectsWith(caja)))
                {
                    BolasSlime.RemoveAt(i);
                    continue;
                }
                float dx = b.X - X;
                float dy = b.Y - Y;
                bool alcanza = dx * dx + dy * dy <= 24f * 24f && Z < 18f && TicksInvulnerable == 0;
                if (!alcanza) continue;
                BolasSlime.RemoveAt(i);
                if (TicksDefensa > 0 || cadete == null) continue;
                DanarCadetePorEfecto(cadete, b.Danio, b.Efecto);
                TicksInvulnerable = 30;
                TicksHitstop = Math.Max(TicksHitstop, 2);
                int aturdir = b.Efecto.Propiedades().TicksAturdir;
                if (aturdir > 0) TicksAturdido = aturdir;
            }
        }

        void ActualizarCharcos(Cadete cadete)
        {
            if (ticksCharco > 0) ticksCharco--;
            for (int i = Charcos.Count - 1; i >= 0; i--)
            {
                var c = Charcos[i];
                c.TicksVida--;
                if (c.TicksVida <= 0)
                {
                    Charcos.RemoveAt(i);
                    continue;
                }
                if (cadete == null || ticksCharco > 0 || Z > 0f || TicksInvulnerable > 0) continue;
                float dx = X - c.X;
                float dy = Y - c.Y;
                if (dx * dx + dy * dy > c.Radio * c.Radio) continue;
                DanarCadetePorEfecto(cadete, c.Efecto.DanioCharco(), c.Efecto);
                ticksCharco = EnfriamientoCharco;
            }
        }

        const float VelGuardian = 1.5f;
        const float VelEmbestida = 10f;
        const int TicksMaxEmbestida = 26;
        const float RadioMaxOnda = 240f;
        public static int TicksAvisoGuardian(bool fase2, AtaqueGuardian ataque)
        {
            int baseTicks = ataque == AtaqueGuardian.Embestida ? 34 : 38;
            return fase2 ? baseTicks * 2 / 3 : baseTicks;
        }
        void ActualizarGuardian(SlimeMapa s, Cadete cadete)
        {
            bool fase2 = s.Vida * 2 <= s.VidaMax;
            s.TicksFase++;
            float dx = X - s.X;
            float dy = Y - s.Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            switch (s.Fase)
            {
                case FaseGuardian.Perseguir:
                    if (dist > 44f)
                    {
                        float vel = VelGuardian * (fase2 ? 1.3f : 1f);
                        float nx = s.X + (dx / dist) * vel;
                        float ny = s.Y + (dy / dist) * vel;
                        if (PuedeMoverseA(nx, s.Y)) s.X = nx;
                        if (PuedeMoverseA(s.X, ny)) s.Y = ny;
                    }
                    else if (s.CooldownAtaque == 0)
                    {
                        s.CooldownAtaque = 50;
                        GolpearCadete(s, Balance.DanioContactoJefe, cadete);
                    }
                    if (s.TicksFase >= (fase2 ? 40 : 60)) IniciarAtaqueGuardian(s, dx, dy, dist, fase2);
                    break;
                case FaseGuardian.Aviso:
                    if (s.TicksFase >= TicksAvisoGuardian(fase2, s.Ataque))
                    {
                        s.Fase = s.Ataque == AtaqueGuardian.Embestida ? FaseGuardian.Embestida : FaseGuardian.Onda;
                        s.TicksFase = 0;
                        s.OndaRadio = 24f;
                        s.GolpeoYa = false;
                    }
                    break;
                case FaseGuardian.Embestida:
                    {
                        float nx = s.X + s.CargaX * VelEmbestida;
                        float ny = s.Y + s.CargaY * VelEmbestida;
                        bool avanzo = false;
                        if (PuedeMoverseA(nx, s.Y) && s.CargaX != 0f) { s.X = nx; avanzo = true; }
                        if (PuedeMoverseA(s.X, ny) && s.CargaY != 0f) { s.Y = ny; avanzo = true; }
                        float ddx = X - s.X;
                        float ddy = Y - s.Y;
                        if (!s.GolpeoYa && ddx * ddx + ddy * ddy < 44f * 44f)
                        {
                            s.GolpeoYa = true;
                            if (TicksDefensa > 0 && TicksInvulnerable == 0)
                            {
                                s.TicksGolpe = 12;
                                s.Fase = FaseGuardian.Recuperar;
                                s.TicksFase = -25;
                                break;
                            }
                            GolpearCadete(s, Balance.DanioEmbestidaGuardian, cadete);
                        }
                        if (!avanzo)
                        {
                            s.TicksGolpe = 10;
                            s.Fase = FaseGuardian.Recuperar;
                            s.TicksFase = -30;
                        }
                        else if (s.TicksFase >= TicksMaxEmbestida)
                        {
                            s.Fase = FaseGuardian.Recuperar;
                            s.TicksFase = 0;
                        }
                        break;
                    }
                case FaseGuardian.Onda:
                    s.OndaRadio += 7f;
                    if (!s.GolpeoYa && Math.Abs(dist - s.OndaRadio) < 16f)
                    {
                        s.GolpeoYa = true;
                        GolpearCadete(s, Balance.DanioOndaGuardian, cadete);
                    }
                    if (s.OndaRadio >= RadioMaxOnda)
                    {
                        s.Fase = FaseGuardian.Recuperar;
                        s.TicksFase = fase2 ? 15 : 0;
                    }
                    break;
                case FaseGuardian.Recuperar:
                    if (s.TicksFase >= 45)
                    {
                        s.Fase = FaseGuardian.Perseguir;
                        s.TicksFase = 0;
                    }
                    break;
            }
        }
        void IniciarAtaqueGuardian(SlimeMapa s, float dx, float dy, float dist, bool fase2)
        {
            if (dist > 190f) s.Ataque = AtaqueGuardian.Embestida;
            else if (dist < 110f) s.Ataque = AtaqueGuardian.Onda;
            else s.Ataque = Random.Shared.Next(2) == 0 ? AtaqueGuardian.Embestida : AtaqueGuardian.Onda;
            if (Math.Abs(dx) >= Math.Abs(dy)) { s.CargaX = Math.Sign(dx); s.CargaY = 0f; }
            else { s.CargaX = 0f; s.CargaY = Math.Sign(dy); }
            if (s.CargaX == 0f && s.CargaY == 0f) s.CargaX = 1f;
            s.Fase = FaseGuardian.Aviso;
            s.TicksFase = 0;
            s.GolpeoYa = false;
        }
        bool GolpearCadete(SlimeMapa origen, int danio, Cadete cadete)
        {
            if (cadete == null || Z >= 18f || TicksInvulnerable > 0 || TicksDefensa > 0) return false;
            cadete.RecibirDanio(danio);
            TicksInvulnerable = 30;
            TicksHitstop = Math.Max(TicksHitstop, 2);
            float dx = X - origen.X;
            float dy = Y - origen.Y;
            float d = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
            float ex = (dx / d) * 24f;
            float ey = (dy / d) * 24f;
            if (PuedeMoverseA(X + ex, Y)) X += ex;
            if (PuedeMoverseA(X, Y + ey)) Y += ey;
            return true;
        }
    }
}