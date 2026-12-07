using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace WinForms
{
    public sealed class VistaGenesis : VistaJuego
    {
        const float Capa0X = 0.10f;
        const float Capa1X = 0.35f;
        const float Capa2X = 0.65f;

        struct TemaMapaClase
        {
            public Color CieloArriba;
            public Color CieloAbajo;
            public Color ParallaxLejos;
            public Color ParallaxMedio;
            public Color SueloBase;
            public Color SueloDetalle;
            public Color CaminoPrincipal;
            public Color ObstaculoPrincipal;
            public Color ObstaculoLuz;
            public Color LuzAmbiente;
            public Color ParticulaA;
            public Color ParticulaB;
        }

        // Edificio de Base con volumen (16x16): techo con tejas, puerta, ventanas y cartel
        static readonly string[] SpriteEdificioBase = new[]
        {
            "..TTTTTTTTTTTT..",
            ".TLLLLLLLLLLLLT.",
            "TTTTTTTTTTTTTTTT",
            "SSSSSSSSSSSSSSSS",
            ".MMMMMMMMMMMMMM.",
            ".MWW..OOOO..WWM.",
            ".MWW..OAAO..WWM.",
            ".MMMM.OAAO.MMMM.",
            ".MWW..OAAO..WWM.",
            ".MMMM.OOOO.MMMM.",
            "BBBBBBBBBBBBBBBB",
            "BBBBBBBBBBBBBBBB",
            "................",
            "................",
            "................",
            "................"
        };

        static readonly string[] SpriteArbolFrondoso = new[]
        {
            "...LLLLLL...",
            "..LLLLLLLL..",
            ".LLCCCCCCLL.",
            "LLCCCCCCCCLL",
            "CCCCCCCCCCCC",
            "CCCCCCCCCCCC",
            ".CCCCCCCCCC.",
            "..CC.TT.CC..",
            ".....TT.....",
            "....TTTT....",
            "....TTTT....",
            "...TTTTTT..."
        };

        static readonly string[] SpritePilarRoca = new[]
        {
            "............",
            "..LLLLLLLL..",
            "...CCCCCC...",
            "...CLCCLC...",
            "...CCCCCC...",
            "...CLCCLC...",
            "...CCCCCC...",
            "...CLCCLC...",
            "...CCCCCC...",
            "..TTTTTTTT..",
            ".TTTTTTTTTT.",
            "TTTTTTTTTTTT"
        };

        static readonly string[] SpriteTorreMedieval = new[]
        {
            "..LL.LL.LL..",
            "..LLLLLLLL..",
            "...CCCCCC...",
            "...CCOOCC...",
            "...CCCCCC...",
            "..CCCCCCCC..",
            "..CCCCCCCC..",
            "..CCOOOOCC..",
            "..CCCCCCCC..",
            ".TTTTTTTTTT.",
            ".TTTTTTTTTT.",
            "TTTTTTTTTTTT"
        };

        static readonly string[] SpriteNodoTech = new[]
        {
            ".....LL.....",
            "....LLLL....",
            "....LCCL....",
            "...LLCCLL...",
            "...LCCCCL...",
            "..LLCCCCLL..",
            "..LCCCCCCL..",
            "...LCCCCL...",
            "....TTTT....",
            "...TTTTTT...",
            "..TTTTTTTT..",
            ".TTTTTTTTTT."
        };

        // Slime mejorado con brillo interno y ojos marcados (12x12)
        static readonly string[] SpriteMiniEnemigo = new[]
        {
            "............",
            "...CCCCCC...",
            "..CLLLLLLC..",
            ".CLWWCCCCCC.",
            ".CLWCCCCCC..",
            ".CCOOCCOOCC.",
            ".CCOOCCOOCC.",
            ".CCCCCCCCCC.",
            "..CCSSSSCC..",
            "..CCCCCCCC..",
            ".CCCCCCCCCC.",
            "............"
        };

        enum TipoDibujable : byte { Obstaculo, Slime, Proyectil, BolaSlime, Cadete }

        struct Dibujable
        {
            public float Orden;
            public TipoDibujable Tipo;
            public int Indice;
        }

        static readonly Comparison<Dibujable> PorOrden = (a, b) => a.Orden.CompareTo(b.Orden);

        readonly List<Dibujable> dibujables = new List<Dibujable>(64);

        readonly Action<Graphics, Size> pintarCielo;
        readonly Action<Graphics, Size> pintarLejos;
        readonly Action<Graphics, Size> pintarMedio;
        readonly Action<Graphics, Size> pintarSuelo;

        public VistaGenesis(Juego juego, EstiloVisual estilo) : base(juego, estilo)
        {
            pintarCielo = PintarCielo;
            pintarLejos = PintarLejos;
            pintarMedio = PintarMedio;
            pintarSuelo = PintarSuelo;
        }

        protected override bool Animada => true;

        public static Rectangle CampoLocal(Size cliente)
        {
            return new Rectangle(0, 0, Math.Max(480, cliente.Width), Math.Max(360, cliente.Height));
        }

        TemaMapaClase ObtenerTemaMapa()
        {
            switch (juego.Clase)
            {
                case ClaseCadete.Fisico:
                    return new TemaMapaClase
                    {
                        CieloArriba = Color.FromArgb(46, 26, 38),
                        CieloAbajo = Color.FromArgb(132, 66, 44),
                        ParallaxLejos = Color.FromArgb(88, 46, 38),
                        ParallaxMedio = Color.FromArgb(64, 34, 30),
                        SueloBase = Color.FromArgb(78, 54, 40),
                        SueloDetalle = Color.FromArgb(128, 86, 58),
                        CaminoPrincipal = Color.FromArgb(145, 98, 66),
                        ObstaculoPrincipal = Color.FromArgb(125, 88, 68),
                        ObstaculoLuz = Color.FromArgb(175, 130, 98),
                        LuzAmbiente = Color.FromArgb(255, 155, 55),
                        ParticulaA = Color.FromArgb(255, 130, 45),
                        ParticulaB = Color.FromArgb(255, 210, 85)
                    };

                case ClaseCadete.Armamento:
                    return new TemaMapaClase
                    {
                        CieloArriba = Color.FromArgb(18, 24, 38),
                        CieloAbajo = Color.FromArgb(42, 54, 78),
                        ParallaxLejos = Color.FromArgb(34, 42, 62),
                        ParallaxMedio = Color.FromArgb(26, 32, 48),
                        SueloBase = Color.FromArgb(44, 52, 64),
                        SueloDetalle = Color.FromArgb(72, 84, 102),
                        CaminoPrincipal = Color.FromArgb(86, 98, 118),
                        ObstaculoPrincipal = Color.FromArgb(88, 96, 112),
                        ObstaculoLuz = Color.FromArgb(135, 145, 165),
                        LuzAmbiente = Color.FromArgb(245, 175, 65),
                        ParticulaA = Color.FromArgb(235, 185, 85),
                        ParticulaB = Color.FromArgb(215, 75, 75)
                    };

                case ClaseCadete.Mana:
                    return new TemaMapaClase
                    {
                        CieloArriba = Color.FromArgb(14, 34, 46),
                        CieloAbajo = Color.FromArgb(34, 78, 76),
                        ParallaxLejos = Color.FromArgb(24, 58, 62),
                        ParallaxMedio = Color.FromArgb(18, 44, 50),
                        SueloBase = Color.FromArgb(26, 54, 50),
                        SueloDetalle = Color.FromArgb(46, 112, 86),
                        CaminoPrincipal = Color.FromArgb(96, 82, 58),
                        ObstaculoPrincipal = Color.FromArgb(42, 128, 84),
                        ObstaculoLuz = Color.FromArgb(95, 195, 125),
                        LuzAmbiente = Color.FromArgb(250, 195, 75),
                        ParticulaA = Color.FromArgb(250, 215, 95),
                        ParticulaB = Color.FromArgb(85, 235, 185)
                    };

                default:
                    return new TemaMapaClase
                    {
                        CieloArriba = Color.FromArgb(12, 22, 44),
                        CieloAbajo = Color.FromArgb(26, 52, 92),
                        ParallaxLejos = Color.FromArgb(22, 42, 74),
                        ParallaxMedio = Color.FromArgb(16, 32, 58),
                        SueloBase = Color.FromArgb(28, 42, 62),
                        SueloDetalle = Color.FromArgb(48, 165, 205),
                        CaminoPrincipal = Color.FromArgb(44, 68, 96),
                        ObstaculoPrincipal = Color.FromArgb(45, 185, 225),
                        ObstaculoLuz = Color.FromArgb(145, 235, 255),
                        LuzAmbiente = Color.FromArgb(65, 220, 250),
                        ParticulaA = Color.FromArgb(65, 225, 255),
                        ParticulaB = Color.FromArgb(180, 245, 255)
                    };
            }
        }

        // ------------------------------------------------------------------
        //  DIBUJO PRINCIPAL
        // ------------------------------------------------------------------

        protected override void Dibujar(Graphics g)
        {
            var exp = juego.Exploracion;
            Rectangle vista = ClientRectangle;
            PointF cam = exp.Camara;
            TemaMapaClase tema = ObtenerTemaMapa();

            DibujarParallax(g, vista, cam);

            int sacudida = exp.EnHitstop ? ((juego.Tick & 1) == 0 ? 2 : -2) : 0;
            if (sacudida != 0) g.TranslateTransform(sacudida, 0);

            DibujarCampo(g, exp, tema);
            DibujarParticulasAmbiente(g, tema);
            DibujarRayo(g, exp);

            if (sacudida != 0) g.ResetTransform();

            DibujarHud(g);

            if (exp.TicksMuerteCadete > 25)
            {
                int alfaVelo = Math.Min(170, (exp.TicksMuerteCadete - 25) * 4);
                g.FillRectangle(estilo.Brocha(Color.FromArgb(alfaVelo, 20, 0, 5)), 0, 0, ClientSize.Width, ClientSize.Height);
                TextoCentro(g, "SIN VIDA", estilo.Titulo, Rol.Peligro, new RectangleF(0, ClientSize.Height / 2f - 30, ClientSize.Width, 60));
            }

            if (exp.MapaAbierto)
                DibujarMapaRegional(g);
            if (exp.InventarioAbierto)
                DibujarInventarioRapido(g);
            if (exp.AlertaIrisActiva && (juego.Tick / 6) % 2 == 0)
            {
                using (var penAlerta = new Pen(Color.FromArgb(220, 45, 65), 6))
                    g.DrawRectangle(penAlerta, 3, 3, ClientSize.Width - 6, ClientSize.Height - 6);
                TextoCentro(g, "⚠ ALERTA I.R.I.S. // SEÑAL NEXUS INTERRUMPIDA ⚠", estilo.Negrita, Rol.Peligro, new RectangleF(0, 22, ClientSize.Width, 30));
            }
        }
        void DibujarParallax(Graphics g, Rectangle vista, PointF cam)
        {
            int w = Math.Max(1, vista.Width);
            int h = Math.Max(1, vista.Height);
            int idClase = (int)juego.Clase;
            DibujarCapa(g, "par0_" + idClase, new Size(w, h), pintarCielo, vista, cam.X * Capa0X, 0f);
            DibujarCapa(g, "par1_" + idClase, new Size(w, h), pintarLejos, vista, cam.X * Capa1X, 0f);
            DibujarCapa(g, "par2_" + idClase, new Size(w, h), pintarMedio, vista, cam.X * Capa2X, 0f);
            g.DrawImageUnscaled(estilo.ObtenerCapa("suelo_gba_" + idClase, new Size(w, h), pintarSuelo), 0, 0);
        }
        void DibujarCapa(Graphics g, string clave, Size tamano, Action<Graphics, Size> pintar, Rectangle vista, float dx, float dy)
        {
            estilo.DibujarCapaParallax(g, estilo.ObtenerCapa(clave, tamano, pintar), vista, dx, dy);
        }
        void DibujarCampo(Graphics g, MotorExploracion exp, TemaMapaClase tema)
        {
            int altoCampo = ClientSize.Height;
            // La unica Base del mundo solo aparece en la zona inicial (Nodo 0)
            if (exp.EstaEnZonaBase)
            {
                int baseX = 16;
                int baseY = altoCampo / 2 - 54;
                DibujarSombra(g, baseX + 48, baseY + 70, 96, 22);
                g.FillEllipse(estilo.Brocha(Color.FromArgb(40, tema.LuzAmbiente)), baseX, baseY + 18, 96, 62);
                DibujarSpritePixel(g, "edificio_base|" + (int)juego.Clase, SpriteEdificioBase, () => new Dictionary<char, Color>
{
{ 'T', tema.ObstaculoPrincipal },
{ 'L', tema.ObstaculoLuz },
{ 'S', ControlPaint.Dark(tema.ObstaculoPrincipal, 0.45f) },
{ 'M', ControlPaint.Light(tema.SueloBase, 0.25f) },
{ 'W', tema.LuzAmbiente },
{ 'O', Color.FromArgb(28, 28, 35) },
{ 'A', ControlPaint.Dark(tema.LuzAmbiente, 0.2f) },
{ 'B', ControlPaint.Dark(tema.SueloBase, 0.25f) }
}, 6, baseX, baseY);
                int cartelX = baseX + 102;
                int cartelY = baseY + 46;
                g.FillRectangle(estilo.Brocha(Color.FromArgb(65, 48, 36)), cartelX + 7, cartelY + 12, 4, 12);
                g.FillRectangle(estilo.Brocha(Color.FromArgb(215, 195, 155)), cartelX, cartelY, 18, 13);
                g.DrawRectangle(Pens.Black, cartelX, cartelY, 18, 13);
                DibujarEfectoBase(g, baseX + 132, baseY + 48, tema);
                TextoContorno(g, "[E] BASE", estilo.Pequena, C(Rol.Aviso), baseX + 18, baseY + 74);
            }
            // Indicadores de camino en los bordes izquierdo y derecho para caminar entre zonas
            DibujarSenalesSalida(g, exp);
            // Capa de suelo: charcos elementales y onda expansiva de la picada (bajo los sprites)
            DibujarCharcos(g, exp);
            if (exp.TicksOndaPicada > 0) DibujarOndaPicada(g, exp);
            dibujables.Clear();
            for (int i = 0; i < exp.Obstaculos.Count; i++)
                dibujables.Add(new Dibujable { Orden = exp.Obstaculos[i].Bottom, Tipo = TipoDibujable.Obstaculo, Indice = i });
            for (int i = 0; i < exp.Slimes.Count; i++)
                if (!exp.Slimes[i].Derrotado || (exp.Slimes[i].EsPreFinal && exp.Slimes[i].TicksMuerte > 0))
                    dibujables.Add(new Dibujable { Orden = exp.Slimes[i].Y, Tipo = TipoDibujable.Slime, Indice = i });
            for (int i = 0; i < exp.Proyectiles.Count; i++)
                if (exp.Proyectiles[i].Activo)
                    dibujables.Add(new Dibujable { Orden = exp.Proyectiles[i].Y, Tipo = TipoDibujable.Proyectil, Indice = i });
            for (int i = 0; i < exp.BolasSlime.Count; i++)
                dibujables.Add(new Dibujable { Orden = exp.BolasSlime[i].Y, Tipo = TipoDibujable.BolaSlime, Indice = i });
            dibujables.Add(new Dibujable { Orden = exp.Y, Tipo = TipoDibujable.Cadete, Indice = -1 });
            dibujables.Sort(PorOrden);
            for (int i = 0; i < dibujables.Count; i++)
            {
                Dibujable d = dibujables[i];
                switch (d.Tipo)
                {
                    case TipoDibujable.Obstaculo: DibujarObstaculo(g, exp.Obstaculos[d.Indice], d.Indice, tema); break;
                    case TipoDibujable.Slime:
                        SlimeMapa s = exp.Slimes[d.Indice];
                        DibujarSlime(g, s.X, s.Y, s);
                        break;
                    case TipoDibujable.Proyectil:
                        ProyectilMapa p = exp.Proyectiles[d.Indice];
                        if (p.Tipo == ClaseCadete.Fisico) DibujarOndaFisicoMapa(g, p.X, p.Y, p);
                        else if (p.Tipo == ClaseCadete.Armamento) DibujarMediaLunaArmamento(g, p.X, p.Y, p);
                        else if (p.Tipo == ClaseCadete.Herramientas) DibujarBolitaHerramientaMapa(g, p.X, p.Y, p);
                        else if (p.Cargado) DibujarTrianguloMana(g, p.X, p.Y, p);
                        else DibujarRomboMana(g, p.X, p.Y, p);
                        break;
                    case TipoDibujable.BolaSlime: DibujarBolaSlime(g, exp.BolasSlime[d.Indice]); break;
                    default: DibujarCadeteCampo(g, exp.X, exp.Y, exp); break;
                }
            }
        }
        void DibujarSenalesSalida(Graphics g, MotorExploracion exp)
        {
            if (exp.NodoActual < 0 || exp.NodoActual >= exp.Nodos.Count) return;
            NodoMapa actual = exp.Nodos[exp.NodoActual];
            int pulso = (juego.Tick / 10) % 2 == 0 ? 0 : 4;
            float mitadY = (exp.Horizonte + ClientSize.Height) / 2f;
            // Salidas hacia la izquierda (siempre abiertas para regresar)
            var salidasIzq = exp.ObtenerSalidas(false);
            if (salidasIzq.Count > 0)
            {
                string destinoIzq = Idiomas.T(salidasIzq[0].ClaveNombre);
                TextoContorno(g, "◀ " + destinoIzq, estilo.Pequena, C(Rol.Texto), 12 + pulso, mitadY - 10);
            }
            // Salidas hacia la derecha (se habilitan al despejar la zona actual)
            var salidasDer = exp.ObtenerSalidas(true);
            if (salidasDer.Count > 0)
            {
                Color colorSalida = actual.Completado ? C(Rol.Exito) : C(Rol.TextoSuave);
                string prefijo = actual.Completado ? "▶ " : "🔒 ";
                if (salidasDer.Count == 1)
                {
                    string texto = prefijo + Idiomas.T(salidasDer[0].ClaveNombre);
                    float anchoTexto = texto.Length * 8.5f + 16;
                    TextoContorno(g, texto, estilo.Pequena, colorSalida, ClientSize.Width - anchoTexto - pulso, mitadY - 10);
                }
                else
                {
                    // Bifurcacion: ruta superior y ruta inferior
                    string arriba = prefijo + Idiomas.T(salidasDer[0].ClaveNombre);
                    string abajo = prefijo + Idiomas.T(salidasDer[salidasDer.Count - 1].ClaveNombre);
                    TextoContorno(g, arriba, estilo.Pequena, colorSalida, ClientSize.Width - (arriba.Length * 8.5f + 16) - pulso, exp.Horizonte + 42);
                    TextoContorno(g, abajo, estilo.Pequena, colorSalida, ClientSize.Width - (abajo.Length * 8.5f + 16) - pulso, ClientSize.Height - 54);
                }
            }
        }
        void DibujarEfectoBase(Graphics g, float x, float y, TemaMapaClase tema)
        {
            float flotar = (float)Math.Sin(juego.Tick * 0.12) * 4f;
            DibujarSombra(g, x, y + 18, 26, 8);
            if (juego.Clase == ClaseCadete.Herramientas)
            {
                g.FillRectangle(estilo.Brocha(Color.FromArgb(45, 55, 70)), x - 10, y + 12, 20, 6);
                g.FillRectangle(estilo.Brocha(tema.LuzAmbiente), x - 6, y + 10, 12, 2);
                float cy = y - 6 + flotar;
                PointF[] rombo =
                {
new PointF(x, cy - 14),
new PointF(x + 11, cy),
new PointF(x, cy + 14),
new PointF(x - 11, cy)
};
                g.FillPolygon(estilo.Brocha(Color.FromArgb(90, tema.LuzAmbiente)), rombo);
                using (var penHolo = new Pen(tema.LuzAmbiente, 2))
                    g.DrawPolygon(penHolo, rombo);
                g.FillRectangle(estilo.Brocha(Color.White), x - 7, cy - 1, 14, 2);
            }
            else if (juego.Clase == ClaseCadete.Mana)
            {
                float cy = y - 4 + flotar * 0.5f;
                using (var penExt = new Pen(Color.FromArgb(160, 165, 95, 245), 4))
                using (var penInt = new Pen(tema.ParticulaB, 2))
                {
                    g.DrawEllipse(penExt, x - 9, cy - 15, 18, 30);
                    g.DrawEllipse(penInt, x - 5, cy - 10, 10, 20);
                }
            }
            else
            {
                int pulso = (juego.Tick / 3) % 4;
                g.FillRectangle(estilo.Brocha(Color.FromArgb(80, 50, 35)), x - 8, y + 12, 16, 5);
                g.FillRectangle(estilo.Brocha(Color.FromArgb(245, 110, 35)), x - 6, y + 2 - pulso, 12, 10 + pulso);
                g.FillRectangle(estilo.Brocha(Color.FromArgb(255, 225, 90)), x - 3, y + 5 - pulso, 6, 7);
            }
        }
        void DibujarParticulasAmbiente(Graphics g, TemaMapaClase tema)
        {
            int horizonte = (int)(ClientSize.Height * Balance.FraccionHorizonte);
            int alto = Math.Max(40, ClientSize.Height - horizonte);
            Color cA = Color.FromArgb(135, tema.ParticulaA);
            Color cB = Color.FromArgb(145, tema.ParticulaB);
            for (int i = 0; i < 15; i++)
            {
                float baseX = ((i * 173 + 50) % Math.Max(200, ClientSize.Width));
                float baseY = horizonte + 28 + ((i * 97 + 30) % Math.Max(60, alto - 50));
                float px = baseX + (float)Math.Sin(juego.Tick * 0.03 + i * 1.4) * 18f;
                float py = baseY + (float)Math.Cos(juego.Tick * 0.04 + i * 2.1) * 10f;
                g.FillRectangle(estilo.Brocha(i % 2 == 0 ? cA : cB), px, py, 3, 3);
            }
        }
        // ------------------------------------------------------------------
        //  CAPAS PRE-RENDERIZADAS POR BIOMA (ESTILO GBA)
        // ------------------------------------------------------------------
        void PintarCielo(Graphics g, Size tam)
        {
            TemaMapaClase tema = ObtenerTemaMapa();
            using (var degradado = new LinearGradientBrush(new Rectangle(0, 0, tam.Width, tam.Height + 1),
            tema.CieloArriba, tema.CieloAbajo, 90f))
                g.FillRectangle(degradado, 0, 0, tam.Width, tam.Height);
            var azar = new Random(11 + (int)juego.Clase * 7);
            Color luz = ControlPaint.Light(tema.CieloAbajo, 0.45f);
            int estrellas = Math.Max(20, tam.Width / 18);
            for (int i = 0; i < estrellas; i++)
            {
                int x = azar.Next(0, tam.Width - 4);
                int y = azar.Next(0, (int)(tam.Height * 0.58f));
                int t = azar.Next(0, 4) == 0 ? 4 : 2;
                g.FillRectangle(estilo.Brocha(Color.FromArgb(azar.Next(70, 160), luz)), x, y, t, t);
            }
            Color nube = Color.FromArgb(42, ControlPaint.Light(tema.CieloAbajo, 0.35f));
            for (int i = 0; i < 6; i++)
            {
                int cx = azar.Next(20, Math.Max(21, tam.Width - 200));
                int cy = azar.Next(35, Math.Max(40, (int)(tam.Height * 0.35f)));
                g.FillRectangle(estilo.Brocha(nube), cx, cy, 130, 12);
                g.FillRectangle(estilo.Brocha(nube), cx + 22, cy - 10, 75, 10);
            }
        }
        void PintarLejos(Graphics g, Size tam)
        {
            TemaMapaClase tema = ObtenerTemaMapa();
            int baseY = (int)(tam.Height * Balance.FraccionHorizonte);
            Color color = tema.ParallaxLejos;
            Color luz = ControlPaint.Light(color, 0.22f);
            Brush bColor = estilo.Brocha(color);
            Brush bLuz = estilo.Brocha(luz);
            for (int x = 0; x < tam.Width; x += 8)
            {
                double fase = 2 * Math.PI * x / tam.Width;
                double alturaOnda = juego.Clase == ClaseCadete.Fisico
                ? Math.Abs(Math.Sin(fase * 3)) * 0.9 + 0.4
                : Math.Sin(fase * 2 + 0.6) * 0.5 + Math.Sin(fase * 5 + 1.9) * 0.28 + 1.0;
                int altura = (int)(tam.Height * 0.16f * alturaOnda) + 22;
                g.FillRectangle(bColor, x, baseY - altura, 8, altura + (tam.Height - baseY));
                g.FillRectangle(bLuz, x, baseY - altura, 8, 3);
            }
            var azar = new Random(23 + (int)juego.Clase * 5);
            int estructuras = Math.Max(4, tam.Width / 220);
            for (int i = 0; i < estructuras; i++)
            {
                int ancho = azar.Next(28, 52);
                int alto = azar.Next(70, 145);
                int x = (int)((i + 0.5f) * tam.Width / estructuras) - ancho / 2 + azar.Next(-30, 30);
                x = Math.Max(0, Math.Min(tam.Width - ancho, x));
                int y = baseY - alto - 14;
                g.FillRectangle(bColor, x, y, ancho, alto + 30);
                g.FillRectangle(bLuz, x, y, ancho, 3);
                if (juego.Clase == ClaseCadete.Armamento)
                {
                    for (int ax = x; ax < x + ancho - 4; ax += 10)
                        g.FillRectangle(bColor, ax, y - 8, 6, 8);
                }
                else if (juego.Clase == ClaseCadete.Mana)
                {
                    g.FillRectangle(bColor, x - 18, y - 16, ancho + 36, 26);
                    g.FillRectangle(bLuz, x - 14, y - 22, ancho + 28, 8);
                }
                else if (juego.Clase == ClaseCadete.Herramientas)
                {
                    g.FillRectangle(bColor, x + ancho / 2 - 3, y - 22, 6, 22);
                    g.FillRectangle(estilo.Brocha(tema.LuzAmbiente), x + ancho / 2 - 2, y - 25, 4, 4);
                }
            }
        }
        void PintarMedio(Graphics g, Size tam)
        {
            TemaMapaClase tema = ObtenerTemaMapa();
            int baseY = (int)(tam.Height * Balance.FraccionHorizonte);
            Color color = tema.ParallaxMedio;
            Color luz = ControlPaint.Light(color, 0.24f);
            Color sombra = ControlPaint.Dark(color, 0.3f);
            Brush bColor = estilo.Brocha(color);
            Brush bLuz = estilo.Brocha(luz);
            Brush bSombra = estilo.Brocha(sombra);
            var azar = new Random(37 + (int)juego.Clase * 11);
            int piezas = Math.Max(5, tam.Width / 170);
            for (int i = 0; i < piezas; i++)
            {
                int cx = (int)((i + 0.5f) * tam.Width / piezas) + azar.Next(-25, 25);
                cx = Math.Max(60, Math.Min(tam.Width - 60, cx));
                if (juego.Clase == ClaseCadete.Mana)
                {
                    int alto = azar.Next(110, 180);
                    g.FillRectangle(bColor, cx - 12, baseY - alto, 24, alto + 20);
                    g.FillRectangle(bColor, cx - 52, baseY - alto - 24, 104, 42);
                    g.FillRectangle(bLuz, cx - 44, baseY - alto - 34, 88, 14);
                    for (int lx = cx - 40; lx <= cx + 40; lx += 20)
                        g.FillRectangle(bSombra, lx, baseY - alto + 18, 3, azar.Next(24, 52));
                }
                else if (juego.Clase == ClaseCadete.Fisico)
                {
                    int alto = azar.Next(100, 165);
                    g.FillRectangle(bColor, cx - 42, baseY - alto, 18, alto + 20);
                    g.FillRectangle(bColor, cx + 24, baseY - alto, 18, alto + 20);
                    g.FillRectangle(bColor, cx - 42, baseY - alto - 14, 84, 14);
                    g.FillRectangle(bLuz, cx - 42, baseY - alto - 14, 84, 3);
                }
                else if (juego.Clase == ClaseCadete.Armamento)
                {
                    int alto = azar.Next(95, 155);
                    g.FillRectangle(bColor, cx - 35, baseY - alto, 70, alto + 20);
                    g.FillRectangle(bLuz, cx - 35, baseY - alto, 70, 4);
                    g.FillRectangle(estilo.Brocha(Color.FromArgb(130, 38, 45)), cx - 6, baseY - alto + 14, 12, 28);
                }
                else
                {
                    int alto = azar.Next(100, 185);
                    g.FillRectangle(bColor, cx - 16, baseY - alto, 32, alto + 20);
                    g.FillRectangle(bLuz, cx - 16, baseY - alto, 6, alto + 20);
                    g.FillRectangle(estilo.Brocha(Color.FromArgb(120, tema.LuzAmbiente)), cx - 4, baseY - alto + 18, 8, alto - 30);
                }
            }
            g.FillRectangle(estilo.Brocha(Color.FromArgb(55, tema.CieloAbajo)), 0, baseY - 14, tam.Width, 18);
            g.FillRectangle(bSombra, 0, baseY, tam.Width, tam.Height - baseY);
        }
        void PintarSuelo(Graphics g, Size tam)
        {
            TemaMapaClase tema = ObtenerTemaMapa();
            Color suelo = tema.SueloBase;
            Color detalle = tema.SueloDetalle;
            int horizonte = (int)(tam.Height * Balance.FraccionHorizonte);
            int alto = Math.Max(1, tam.Height - horizonte);
            using (var degradado = new LinearGradientBrush(new Rectangle(0, horizonte, tam.Width, alto + 1),
            Color.FromArgb(245, suelo), Color.FromArgb(255, suelo), 90f))
                g.FillRectangle(degradado, 0, horizonte, tam.Width, alto);
            // 1. Acantilado rocoso superior estilo Pokemon GBA en el limite norte del mapa
            Color rocaCara = ControlPaint.Dark(tema.ObstaculoPrincipal, 0.25f);
            Color rocaLuz = tema.ObstaculoLuz;
            Color rocaSombra = ControlPaint.Dark(tema.ObstaculoPrincipal, 0.55f);
            g.FillRectangle(estilo.Brocha(rocaLuz), 0, horizonte, tam.Width, 4);
            g.FillRectangle(estilo.Brocha(rocaCara), 0, horizonte + 4, tam.Width, 18);
            g.FillRectangle(estilo.Brocha(rocaSombra), 0, horizonte + 22, tam.Width, 5);
            for (int rx = 0; rx < tam.Width; rx += 32)
            {
                g.FillRectangle(estilo.Brocha(rocaSombra), rx, horizonte + 4, 3, 18);
                g.FillRectangle(estilo.Brocha(rocaLuz), rx + 6, horizonte + 8, 12, 3);
            }
            // 2. Camino principal con bordes definidos estilo GBA (tierra/adoquin/placa)
            int caminoY = tam.Height / 2 + 12;
            Brush bCamino = estilo.Brocha(tema.CaminoPrincipal);
            Brush bCaminoBorde = estilo.Brocha(ControlPaint.Dark(tema.CaminoPrincipal, 0.35f));
            Brush bCaminoLuz = estilo.Brocha(ControlPaint.Light(tema.CaminoPrincipal, 0.2f));
            for (int cx = 36; cx < tam.Width - 40; cx += 24)
            {
                int offset = (int)(Math.Sin(cx * 0.012) * 24);
                int py = caminoY + offset;
                g.FillRectangle(bCaminoBorde, cx, py - 3, 26, 32);
                g.FillRectangle(bCamino, cx, py, 26, 26);
                g.FillRectangle(bCaminoLuz, cx + 2, py + 2, 10, 3);
            }
            // 3. Textura de suelo y vegetacion/detalles por bioma
            var azar = new Random(77 + (int)juego.Clase * 13);
            Brush bDetalle = estilo.Brocha(Color.FromArgb(145, detalle));
            Brush bSombraDetalle = estilo.Brocha(Color.FromArgb(95, ControlPaint.Dark(suelo, 0.4f)));
            for (int i = 0; i < 55; i++)
            {
                int gx = azar.Next(20, Math.Max(30, tam.Width - 20));
                int gy = azar.Next(horizonte + 32, Math.Max(horizonte + 42, tam.Height - 36));
                if (juego.Clase == ClaseCadete.Herramientas)
                {
                    g.FillRectangle(bDetalle, gx, gy, 16, 2);
                    g.FillRectangle(bDetalle, gx + 14, gy - 4, 2, 6);
                }
                else if (juego.Clase == ClaseCadete.Fisico || i % 3 == 0)
                {
                    g.FillRectangle(bDetalle, gx, gy, 7, 4);
                    g.FillRectangle(bSombraDetalle, gx + 1, gy + 4, 7, 2);
                }
                else
                {
                    g.FillRectangle(bDetalle, gx, gy, 3, 6);
                    g.FillRectangle(bDetalle, gx + 4, gy - 2, 3, 8);
                    g.FillRectangle(bDetalle, gx + 8, gy + 1, 3, 5);
                    if (i % 5 == 0)
                        g.FillRectangle(estilo.Brocha(tema.ParticulaA), gx + 4, gy - 4, 3, 3);
                }
            }
            // 4. Borde inferior escalonado para enmarcar la zona jugable
            int bordeInfY = tam.Height - 18;
            g.FillRectangle(estilo.Brocha(rocaLuz), 0, bordeInfY, tam.Width, 3);
            g.FillRectangle(estilo.Brocha(rocaCara), 0, bordeInfY + 3, tam.Width, 15);
            for (int rx = 16; rx < tam.Width; rx += 32)
                g.FillRectangle(estilo.Brocha(rocaSombra), rx, bordeInfY + 3, 3, 15);
        }
        // ------------------------------------------------------------------
        //  ELEMENTOS DEL CAMPO
        // ------------------------------------------------------------------
        void DibujarObstaculo(Graphics g, RectangleF r, int indice, TemaMapaClase tema)
        {
            DibujarSombra(g, r.X + r.Width / 2f, r.Bottom - 6, r.Width * 0.85f, 18);
            int escala = Math.Max(4, (int)(r.Width / 12));
            Color principal = (indice % 2 == 0) ? tema.ObstaculoPrincipal : ControlPaint.Light(tema.ObstaculoPrincipal, 0.14f);
            Color luz = (indice % 2 == 0) ? tema.ObstaculoLuz : ControlPaint.Light(tema.ObstaculoLuz, 0.14f);
            string[] spriteObstaculo;
            string prefijo;
            switch (juego.Clase)
            {
                case ClaseCadete.Fisico:
                    spriteObstaculo = SpritePilarRoca;
                    prefijo = "pilar";
                    break;
                case ClaseCadete.Armamento:
                    spriteObstaculo = SpriteTorreMedieval;
                    prefijo = "torre";
                    break;
                case ClaseCadete.Mana:
                    spriteObstaculo = SpriteArbolFrondoso;
                    prefijo = "arbol_mana";
                    break;
                default:
                    spriteObstaculo = SpriteNodoTech;
                    prefijo = "nodo_tech";
                    break;
            }
            DibujarTilePixel(g, prefijo + "|" + escala + "|" + (indice % 2), spriteObstaculo,
            (int)r.X, (int)(r.Bottom - escala * 12), escala,
            principal, luz, C(Rol.ObjetoMaderaOscura), Color.Black);
            int detX = (int)(r.X + r.Width * 0.65f);
            int detY = (int)(r.Bottom - 14);
            if (juego.Clase == ClaseCadete.Mana)
            {
                g.FillRectangle(estilo.Brocha(ControlPaint.Dark(principal, 0.2f)), detX, detY, 14, 10);
                g.FillRectangle(estilo.Brocha(luz), detX + 2, detY - 3, 10, 5);
            }
            else if (juego.Clase == ClaseCadete.Herramientas)
            {
                g.FillEllipse(estilo.Brocha(Color.FromArgb(45, tema.LuzAmbiente)), r.X + 4, r.Y + 4, r.Width - 8, r.Height - 12);
            }
        }
        void DibujarSombra(Graphics g, float cx, float cy, float ancho, float alto)
        {
            g.FillEllipse(estilo.Brocha(Color.FromArgb(95, 10, 12, 18)), cx - ancho / 2f, cy - alto / 2f, ancho, alto);
        }
        static Dictionary<char, Color> Paleta(Color principal, Color luz, Color oscuro, Color detalle)
        {
            return new Dictionary<char, Color>
{
{ 'C', principal }, { 'M', principal },
{ 'L', luz }, { 'A', luz },
{ 'B', oscuro }, { 'S', oscuro }, { 'T', oscuro },
{ 'P', detalle }, { 'O', detalle }, { 'W', detalle }
};
        }
        void DibujarTilePixel(Graphics g, string clave, string[] sprite, int x, int y, int px, Color principal, Color luz, Color oscuro, Color detalle)
        {
            DibujarSpritePixel(g, clave + "|" + principal.ToArgb(), sprite, () => Paleta(principal, luz, oscuro, detalle), px, x, y);
        }
        void DibujarMuerteCadete(Graphics g, float x, float y, MotorExploracion exp)
        {
            int t = exp.TicksMuerteCadete;
            float caida = Math.Min(1f, t / 20f);
            float lado = exp.Direccion == Direccion2D.Izquierda ? -1f : 1f;
            DibujarSombra(g, x, y + 6, 36f + 22f * caida, 14f);
            Color tinte = t < 8 && (t / 2) % 2 == 0 ? Color.FromArgb(255, 90, 80) : ColorJugador;
            var estado = g.Save();
            g.TranslateTransform(x, y + 4);
            g.RotateTransform(lado * 90f * caida * caida);
            g.TranslateTransform(-x, -(y + 4));
            DibujarCadete(g, x - 22, y - 42, 0.65f, tinte, 0, false, juego.Clase);
            g.Restore(estado);
            if (t > 18)
            {
                float tp = t - 18;
                float vida = Math.Max(0f, 1f - tp / (float)(Balance.DuracionMuerteCadete - 18));
                int alfa = (int)(230 * vida);
                Color color = ColorClase(juego.Clase);
                for (int i = 0; i < 9; i++)
                {
                    float fx = x + lado * 22f + (i - 4) * 6f + (float)Math.Sin(tp * 0.25 + i) * 4f;
                    float fy = y - 8f - tp * (0.9f + (i % 3) * 0.35f);
                    g.FillRectangle(estilo.Brocha(Color.FromArgb(alfa, color)), fx, fy, 4, 4);
                }
            }
        }
        void DibujarCadeteCampo(Graphics g, float x, float y, MotorExploracion exp)
        {
            if (exp.TicksMuerteCadete > 0)
            {
                DibujarMuerteCadete(g, x, y, exp);
                return;
            }
            float factorSombra = Math.Max(0.55f, 1f - exp.Z / 120f);
            DibujarSombra(g, x, y + 6, 36 * factorSombra, 14 * factorSombra);
            if (exp.EstelaDash.Count > 0)
                DibujarEstelaDash(g, exp);
            DibujarCargaCadete(g, x, y, exp);
            float drawY = y - 42 - exp.Z;
            int paso = exp.Caminando ? (exp.FrameCaminar % 2 == 0 ? 2 : -2) : 0;
            bool poseAccion = exp.TicksAtaque > 0 || exp.TicksDefensa > 0 || exp.TicksDash > 0;
            if (exp.TicksInvulnerable > 0 && exp.TicksDash == 0 && (exp.TicksInvulnerable / 3) % 2 == 0) return;
            Color tinte = exp.TicksDash > 0 ? Color.FromArgb(140, 180, 235) : ColorJugador;
            float avanceX = 0f, avanceY = 0f;
            if (juego.Clase == ClaseCadete.Armamento && exp.TicksAtaque > 0)
            {
                PointF dirAtaque = exp.Direccion.Vector();
                float impulso = 5f * (float)Math.Sin(Math.PI * (10 - exp.TicksAtaque) / 10.0);
                avanceX = dirAtaque.X * impulso;
                avanceY = dirAtaque.Y * impulso;
            }
            DibujarCadete(g, x - 22 + avanceX, drawY + avanceY, 0.65f, tinte, paso, poseAccion, juego.Clase);
            if (exp.TicksAtaque > 0)
                DibujarAtaqueClase(g, x, y - 20 - exp.Z, exp);
            if (juego.Clase == ClaseCadete.Armamento)
            {
                float escX = x + (exp.Direccion == Direccion2D.Izquierda ? -16f : 16f);
                float escY = y - 22f - exp.Z;
                DibujarEscudoArmamento(g, escX, escY, exp.TicksDefensa > 0);
            }
            else if (exp.TicksDefensa > 0)
            {
                using (var penEscudo = new Pen(C(Rol.Acento), 3))
                    g.DrawEllipse(penEscudo, x - 28, y - 48 - exp.Z, 56, 56);
            }
            if (exp.TicksAturdido > 0)
                DibujarAturdimiento(g, x, drawY + 2);
        }
        void DibujarAturdimiento(Graphics g, float x, float y)
        {
            Brush chispa = estilo.Brocha(C(Rol.EnemigoElectricidad));
            for (int i = 0; i < 3; i++)
            {
                double ang = (juego.Tick * 0.45) + i * 2.09;
                float cx = x + (float)Math.Cos(ang) * 16f;
                float cy = y + (float)Math.Sin(ang) * 5f;
                g.FillRectangle(chispa, cx - 3, cy - 3, 6, 6);
            }
        }
        void DibujarEstelaDash(Graphics g, MotorExploracion exp)
        {
            float estelaX = -exp.DashDirX;
            float estelaY = -exp.DashDirY;
            float perpX = -estelaY;
            float perpY = estelaX;
            Color tinteEstela = Color.FromArgb(110, 145, 195);
            int total = exp.EstelaDash.Count;
            int indice = 0;
            using (var penViento = new Pen(Color.FromArgb(170, 200, 225, 255), 2))
            {
                foreach (PointF punto in exp.EstelaDash)
                {
                    int alfa = 60 + (int)(130f * (indice + 1) / total);
                    DibujarCadeteEstela(g, punto.X - 22, punto.Y - 42, 0.65f, tinteEstela, juego.Clase, alfa);
                    if (indice % 2 == 0)
                    {
                        for (int linea = -1; linea <= 1; linea++)
                        {
                            float desplazamiento = linea * 12f;
                            float largo = linea == 0 ? 40f : 28f;
                            float x0 = punto.X + perpX * desplazamiento + estelaX * 6f;
                            float y0 = (punto.Y - 24f) + perpY * desplazamiento + estelaY * 6f;
                            g.DrawLine(penViento, x0, y0, x0 + estelaX * largo, y0 + estelaY * largo);
                        }
                    }
                    indice++;
                }
            }
        }
        void DibujarAtaqueClase(Graphics g, float x, float y, MotorExploracion exp)
        {
            PointF dir = exp.Direccion.Vector();
            float dirX = dir.X;
            float dirY = dir.Y;
            switch (juego.Clase)
            {
                case ClaseCadete.Fisico:
                    DibujarPunoFisico(g, x, y, dirX, dirY, exp);
                    return;
                case ClaseCadete.Armamento:
                    DibujarTajoArmamento(g, x, y, dirX, dirY, exp);
                    return;
                case ClaseCadete.Mana:
                    DibujarBastonMana(g, x, y, dirX);
                    return;
                default:
                    DibujarDisparoHerramientas(g, x, y, dirX, dirY, exp);
                    return;
            }
        }
        void DibujarDisparoHerramientas(Graphics g, float x, float y, float dirX, float dirY, MotorExploracion exp)
        {
            float t = Math.Min(1f, Math.Max(0f, (10 - exp.TicksAtaque) / 9f));
            float inicioX = x + dirX * 18f;
            float inicioY = y + dirY * 14f;
            if (t < 0.35f)
            {
                g.FillRectangle(estilo.Brocha(Color.White), inicioX - 4, inicioY - 4, 8, 8);
            }
            for (int i = 0; i < 3; i++)
            {
                float tBala = t - i * 0.16f;
                if (tBala < 0f || tBala > 1f) continue;
                float distancia = 16f + tBala * 68f;
                float bx = x + dirX * distancia - 3f;
                float by = y + dirY * distancia - 3f;
                DibujarProyectilHerramienta(g, bx, by, 6);
            }
        }
        void DibujarTajoArmamento(Graphics g, float x, float y, float dirX, float dirY, MotorExploracion exp)
        {
            const float radio = 36f;
            const float barrido = 140f;
            const float cola = 85f;
            float t = Math.Min(1f, Math.Max(0f, (10 - exp.TicksAtaque) / 9f));
            float centro = (float)(Math.Atan2(dirY, dirX) * 180.0 / Math.PI);
            float cabeza = centro - barrido / 2f + barrido * t;
            float inicio = Math.Max(centro - barrido / 2f, cabeza - cola);
            float largo = cabeza - inicio;
            int alfa = (int)(255 * (1f - t * 0.6f));
            float cx = x + dirX * 8f;
            float cy = y + dirY * 8f;
            if (largo > 1f)
            {
                using (var penBorde = new Pen(Color.FromArgb(alfa / 2, 90, 170, 235), 9))
                using (var penNucleo = new Pen(Color.FromArgb(alfa, 245, 250, 255), 4))
                {
                    g.DrawArc(penBorde, cx - radio, cy - radio, radio * 2, radio * 2, inicio, largo);
                    g.DrawArc(penNucleo, cx - radio, cy - radio, radio * 2, radio * 2, inicio, largo);
                }
            }
            double rad = cabeza * Math.PI / 180.0;
            float hx = cx + (float)Math.Cos(rad) * (radio + 6f);
            float hy = cy + (float)Math.Sin(rad) * (radio + 6f);
            using (var penHoja = new Pen(Color.FromArgb(75, 75, 85), 5))
            using (var penBrillo = new Pen(Color.Silver, 2))
            {
                g.DrawLine(penHoja, x, y, hx, hy);
                g.DrawLine(penBrillo, x + (hx - x) * 0.12f, y + (hy - y) * 0.12f, hx, hy);
            }
            Brush chispa = estilo.Brocha(Color.FromArgb(alfa, 230, 245, 255));
            g.FillRectangle(chispa, hx - 2, hy - 2, 4, 4);
            g.FillRectangle(chispa, hx + dirX * 6f - 1, hy + dirY * 6f - 1, 3, 3);
        }
        void DibujarPunoFisico(Graphics g, float x, float y, float dirX, float dirY, MotorExploracion exp)
        {
            float t = Math.Min(1f, Math.Max(0f, (10 - exp.TicksAtaque) / 9f));
            float pulsoPuno = t < 0.3f ? 14f : t < 0.7f ? 26f : 12f;
            float avancePuno = t < 0.7f ? 22f + t * 28f : 18f;
            float perpX = -dirY;
            float perpY = dirX;
            float px = x + dirX * avancePuno;
            float py = y + dirY * avancePuno;
            if (t >= 0.25f && t <= 0.75f)
            {
                using (var penEstela = new Pen(Color.FromArgb(160, 110, 145, 195), 3))
                {
                    for (int lado = -1; lado <= 1; lado += 2)
                    {
                        float ox = perpX * 10f * lado;
                        float oy = perpY * 10f * lado;
                        g.DrawLine(penEstela, x + ox, y + oy, px - dirX * 14f + ox, py - dirY * 14f + oy);
                    }
                }
            }
            var rectGuante = new RectangleF(px - pulsoPuno / 2f, py - pulsoPuno / 2f, pulsoPuno, pulsoPuno);
            using (var penBordeRojo = new Pen(Color.FromArgb(230, 35, 20), 4))
            using (var penDedosNaranja = new Pen(Color.FromArgb(245, 115, 30), 3))
            {
                g.FillRectangle(estilo.Brocha(Color.FromArgb(215, 145, 115)), rectGuante);
                g.DrawRectangle(penBordeRojo, rectGuante.X, rectGuante.Y, rectGuante.Width, rectGuante.Height);
                float frenteX = px + dirX * pulsoPuno / 2f;
                float frenteY = py + dirY * pulsoPuno / 2f;
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    float ox = perpX * pulsoPuno * 0.2f * lado;
                    float oy = perpY * pulsoPuno * 0.2f * lado;
                    g.DrawLine(penDedosNaranja, frenteX + ox, frenteY + oy, frenteX - dirX * pulsoPuno * 0.5f + ox, frenteY - dirY * pulsoPuno * 0.5f + oy);
                }
            }
        }
        void DibujarBastonMana(Graphics g, float x, float y, float dirX)
        {
            float bx = x + (dirX == 0f ? 16f : dirX * 16f);
            float by = y - 12f;
            using (var penBaston = new Pen(Color.FromArgb(95, 55, 145), 4))
            using (var penGema = new Pen(Color.Black, 1.5f))
            {
                g.DrawLine(penBaston, bx, by + 22, bx, by - 12);
                PointF[] gema =
                {
new PointF(bx, by - 18),
new PointF(bx + 6, by - 11),
new PointF(bx, by - 4),
new PointF(bx - 6, by - 11)
};
                g.FillPolygon(estilo.Brocha(Color.FromArgb(85, 225, 165)), gema);
                g.DrawPolygon(penGema, gema);
            }
        }
        void DibujarBolitaHerramientaMapa(Graphics g, float x, float y, ProyectilMapa p)
        {
            DibujarSombra(g, x, y + 6, 14, 6);
            float drawY = y - p.Z;
            // p.Escala: 1 para el disparo normal, 2 para el cargado
            int lado = Math.Max(8, (int)Math.Round(8 * p.Escala));
            if (p.Cargado)
            {
                DibujarSombra(g, x, y + 6, 14 * p.Escala, 6 * p.Escala);
                float pulso = 1f + 0.12f * (float)Math.Sin(juego.Tick * 0.6);
                float halo = lado * 0.95f * pulso;
                g.FillEllipse(estilo.Brocha(Color.FromArgb(70, 255, 235, 140)), x - halo, drawY - halo, halo * 2f, halo * 2f);
            }
            DibujarProyectilHerramienta(g, x - lado / 2f, drawY - lado / 2f, lado);
        }
        void DibujarMediaLunaArmamento(Graphics g, float x, float y, ProyectilMapa p)
        {
            DibujarSombra(g, x, y + 6, 22, 8);
            float drawY = y - p.Z;
            float angulo = p.VelX > 0 ? -75f
            : p.VelX < 0 ? 105f
            : p.VelY > 0 ? 15f
            : 195f;
            using (var penSombra = new Pen(Color.FromArgb(28, 18, 24), 9))
            using (var penFilo = new Pen(Color.FromArgb(140, 45, 65), 4))
            {
                g.DrawArc(penSombra, x - 20, drawY - 22, 40, 44, angulo, 150);
                g.DrawArc(penFilo, x - 18, drawY - 20, 36, 40, angulo + 5, 140);
            }
        }
        // ------------------------------------------------------------------
        //  COMBATE AVANZADO: charcos, bolas, rayo, onda de picada, carga y proyectiles cargados
        // ------------------------------------------------------------------
        static int Alfa(float valor)
        {
            return Math.Max(0, Math.Min(255, (int)valor));
        }

        void DibujarCharcos(Graphics g, MotorExploracion exp)
        {
            for (int i = 0; i < exp.Charcos.Count; i++)
                DibujarCharco(g, exp.Charcos[i]);
        }

        void DibujarCharco(Graphics g, CharcoMapa c)
        {
            float r = c.Radio;
            float h = r * 0.55f;
            int t = juego.Tick;
            int fase = (int)c.X;
            float desv = Math.Min(1f, c.TicksVida / 60f); // se desvanece en el ultimo segundo
            Color col = ColorEfecto(c.Efecto);
            g.FillEllipse(estilo.Brocha(Color.FromArgb(Alfa(110 * desv), ControlPaint.Dark(col, 0.5f))), c.X - r - 3, c.Y - h - 2, r * 2f + 6f, h * 2f + 4f);
            g.FillEllipse(estilo.Brocha(Color.FromArgb(Alfa(160 * desv), col)), c.X - r, c.Y - h, r * 2f, h * 2f);
            g.FillEllipse(estilo.Brocha(Color.FromArgb(Alfa(95 * desv), ControlPaint.Light(col, 0.4f))), c.X - r * 0.55f, c.Y - h * 0.55f, r * 1.1f, h * 1.1f);
            switch (c.Efecto)
            {
                case EfectoEnemigo.Fuego:
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            int llama = ((t / 4) + i) % 3;
                            float fx = c.X + (i - 1) * r * 0.5f;
                            g.FillRectangle(estilo.Brocha(Color.FromArgb(Alfa(220 * desv), 255, 190, 60)), fx - 2f, c.Y - 6f - llama * 3f, 5f, 6f + llama * 2f);
                        }
                        break;
                    }
                case EfectoEnemigo.Veneno:
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float b = (t + i * 13 + fase) % 30;
                            g.FillRectangle(estilo.Brocha(Color.FromArgb(Alfa(200 * (1f - b / 30f) * desv), ControlPaint.Light(col, 0.5f))),
                                c.X + (i - 1) * r * 0.45f - 2f, c.Y - b * 0.5f, 4f, 4f);
                        }
                        break;
                    }
                case EfectoEnemigo.Vapor:
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float b = (t + i * 11 + fase) % 36;
                            g.FillRectangle(estilo.Brocha(Color.FromArgb(Alfa(150 * (1f - b / 36f) * desv), 235, 240, 245)),
                                c.X + (i - 1) * r * 0.4f - 3f, c.Y - b * 0.8f, 6f, 6f);
                        }
                        break;
                    }
                case EfectoEnemigo.Electricidad:
                    {
                        if ((t / 3) % 2 == 0)
                        {
                            PointF[] zig =
                            {
                                new PointF(c.X - r * 0.6f, c.Y),
                                new PointF(c.X - r * 0.2f, c.Y - 5f),
                                new PointF(c.X + r * 0.1f, c.Y + 3f),
                                new PointF(c.X + r * 0.6f, c.Y - 3f)
                            };
                            using (var penRayo = new Pen(Color.FromArgb(Alfa(240 * desv), 255, 250, 150), 2f))
                                g.DrawLines(penRayo, zig);
                        }
                        break;
                    }
                default:
                    {
                        float rp = ((t + fase) % 40) / 40f;
                        using (var penOnda = new Pen(Color.FromArgb(Alfa(140 * (1f - rp) * desv), ControlPaint.Light(col, 0.5f)), 2f))
                            g.DrawEllipse(penOnda, c.X - r * rp, c.Y - h * rp, r * 2f * rp, h * 2f * rp);
                        break;
                    }
            }
        }

        void DibujarBolaSlime(Graphics g, BolaSlime b)
        {
            // Parpadea justo antes de desaparecer
            if (b.TicksVida < 30 && (juego.Tick / 3) % 2 == 0) return;
            DibujarSombra(g, b.X, b.Y + 6f, 14f, 6f);
            float drawY = b.Y - b.Z;
            Color col = ColorEfecto(b.Efecto);
            float mod = (float)Math.Sqrt(b.VelX * b.VelX + b.VelY * b.VelY);
            float ux = mod > 0.01f ? b.VelX / mod : 0f;
            float uy = mod > 0.01f ? b.VelY / mod : 0f;
            for (int i = 3; i >= 1; i--)
            {
                float lado = 10f - i * 2f;
                g.FillRectangle(estilo.Brocha(Color.FromArgb(150 - i * 38, col)), b.X - ux * i * 7f - lado / 2f, drawY - uy * i * 7f - lado / 2f, lado, lado);
            }
            g.FillEllipse(estilo.Brocha(Color.FromArgb(60, col)), b.X - 13f, drawY - 13f, 26f, 26f);
            g.FillRectangle(estilo.Brocha(col), b.X - 5f, drawY - 5f, 10f, 10f);
            g.DrawRectangle(Pens.Black, b.X - 5f, drawY - 5f, 10f, 10f);
            g.FillRectangle(estilo.Brocha(ControlPaint.Light(col, 0.55f)), b.X - 3f, drawY - 3f, 4f, 4f);
        }

        void DibujarRayo(Graphics g, MotorExploracion exp)
        {
            RayoMapa r = exp.Rayo;
            if (r == null || r.TicksVida <= 0) return;
            const float duracionRayo = 14f;
            float t = Math.Max(0f, Math.Min(1f, r.TicksVida / duracionRayo));
            float x0 = r.X0, y0 = r.Y0 - r.Z;
            float x1 = r.X1, y1 = r.Y1 - r.Z;
            float dx = x1 - x0, dy = y1 - y0;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            int alfa = Alfa(255 * t);
            float grosor = 8f + 28f * t;
            using (var penExt = new Pen(Color.FromArgb(alfa / 2, 90, 170, 235), grosor))
            using (var penMed = new Pen(Color.FromArgb(alfa, 150, 215, 255), grosor * 0.55f))
            using (var penNuc = new Pen(Color.FromArgb(alfa, 255, 255, 255), Math.Max(2f, grosor * 0.22f)))
            {
                g.DrawLine(penExt, x0, y0, x1, y1);
                g.DrawLine(penMed, x0, y0, x1, y1);
                g.DrawLine(penNuc, x0, y0, x1, y1);
            }
            if (len > 1f)
            {
                float ux = dx / len, uy = dy / len;
                float px = -uy, py = ux;
                int segmentos = Math.Max(1, (int)(len / 22f));
                var puntos = new PointF[segmentos + 1];
                for (int i = 0; i <= segmentos; i++)
                {
                    float f = i / (float)segmentos;
                    float desvio = (i == 0 || i == segmentos) ? 0f : (((i * 37 + juego.Tick * 17) % 11) - 5) * 1.6f * t;
                    puntos[i] = new PointF(x0 + dx * f + px * desvio, y0 + dy * f + py * desvio);
                }
                using (var penChispa = new Pen(Color.FromArgb(alfa, 230, 245, 255), 2f))
                    g.DrawLines(penChispa, puntos);
            }
            float flash = 6f + 14f * t;
            Brush bFlash = estilo.Brocha(Color.FromArgb(alfa / 2, 255, 255, 255));
            g.FillEllipse(bFlash, x0 - flash, y0 - flash, flash * 2f, flash * 2f);
            g.FillEllipse(bFlash, x1 - flash, y1 - flash, flash * 2f, flash * 2f);
        }

        void DibujarOndaPicada(Graphics g, MotorExploracion exp)
        {
            const float duracionOnda = 18f;
            float t = 1f - exp.TicksOndaPicada / duracionOnda;
            t = Math.Max(0f, Math.Min(1f, t));
            float suave = 1f - (1f - t) * (1f - t);
            float radioMax = Balance.RadioPicada;
            float r = Math.Max(4f, radioMax * suave);
            float cx = exp.PuntoPicada.X;
            float cy = exp.PuntoPicada.Y;
            int alfa = Alfa(230 * (1f - t));
            g.FillEllipse(estilo.Brocha(Color.FromArgb(alfa / 5, 255, 235, 170)), cx - r, cy - r, r * 2f, r * 2f);
            using (var penExt = new Pen(Color.FromArgb(alfa / 2, 255, 140, 40), 14f))
            using (var penNuc = new Pen(Color.FromArgb(alfa, 255, 245, 200), 4f))
            {
                g.DrawEllipse(penExt, cx - r, cy - r, r * 2f, r * 2f);
                g.DrawEllipse(penNuc, cx - r, cy - r, r * 2f, r * 2f);
            }
            // Polvo y escombros que salen despedidos con la onda
            Brush bPolvo = estilo.Brocha(Color.FromArgb(alfa, 220, 200, 160));
            for (int i = 0; i < 12; i++)
            {
                double ang = i * Math.PI * 2.0 / 12.0;
                float px = cx + (float)Math.Cos(ang) * r;
                float py = cy + (float)Math.Sin(ang) * r - t * (8f + (i % 3) * 6f);
                g.FillRectangle(bPolvo, px - 2f, py - 2f, 4f, 4f);
            }
        }

        void DibujarCargaCadete(Graphics g, float x, float y, MotorExploracion exp)
        {
            if (!exp.CargaVisible) return;
            int tick = juego.Tick;
            bool lista = exp.CargaLista;
            float prog = Math.Min(1f, exp.TicksCarga / (float)Balance.TicksCargaCompleta);
            Color baseColor = ColorClase(juego.Clase);
            Color color = lista ? Color.FromArgb(255, 235, 120) : baseColor;
            float cy = y - 20f - exp.Z;
            // Aura que crece con la carga y late cuando esta lista
            float radio = 16f + 14f * prog + (lista ? (float)Math.Sin(tick * 0.5) * 3f : 0f);
            g.FillEllipse(estilo.Brocha(Color.FromArgb(lista ? 70 : 40, color)), x - radio, cy - radio * 1.1f, radio * 2f, radio * 2.2f);
            using (var penAura = new Pen(Color.FromArgb(lista ? 220 : 120, color), lista ? 4f : 3f))
                g.DrawEllipse(penAura, x - radio, cy - radio * 1.1f, radio * 2f, radio * 2.2f);
            // Particulas que convergen hacia el cadete
            Brush bChispa = estilo.Brocha(Color.FromArgb(200, ControlPaint.Light(color, 0.4f)));
            for (int i = 0; i < 6; i++)
            {
                double ang = tick * 0.18 + i * Math.PI / 3.0;
                float d = radio + 14f - ((tick + i * 3) % 12) * 1.2f;
                g.FillRectangle(bChispa, x + (float)Math.Cos(ang) * d - 1.5f, cy + (float)Math.Sin(ang) * d * 0.8f - 1.5f, 3f, 3f);
            }
            // Barra de progreso sobre la cabeza
            const int bw = 46;
            int bx = (int)(x - bw / 2f);
            int by = (int)(y - 64f - exp.Z);
            g.FillRectangle(Brushes.Black, bx - 2, by - 2, bw + 4, 10);
            g.FillRectangle(estilo.Brocha(Color.FromArgb(60, 60, 70)), bx, by, bw, 6);
            g.FillRectangle(estilo.Brocha(color), bx, by, (int)(bw * prog), 6);
            if (lista)
            {
                Color borde = (tick / 3) % 2 == 0 ? Color.White : Color.FromArgb(255, 235, 120);
                using (var penLista = new Pen(borde, 2f))
                    g.DrawRectangle(penLista, bx - 2, by - 2, bw + 4, 10);
            }
        }

        void DibujarOndaFisicoMapa(Graphics g, float x, float y, ProyectilMapa p)
        {
            float escala = p.Escala;
            DibujarSombra(g, x, y + 6f, 30f * escala, 10f * escala);
            float drawY = y - p.Z;
            float mod = (float)Math.Sqrt(p.VelX * p.VelX + p.VelY * p.VelY);
            float ux = mod > 0.01f ? p.VelX / mod : 1f;
            float uy = mod > 0.01f ? p.VelY / mod : 0f;
            float angulo = (float)(Math.Atan2(uy, ux) * 180.0 / Math.PI);
            float radio = 14f * escala;
            float cx = x - ux * radio * 0.55f;
            float cy = drawY - uy * radio * 0.55f;
            // Lineas de viento detras de la onda
            using (var penEstela = new Pen(Color.FromArgb(120, 245, 115, 30), 3f))
            {
                for (int lado = -1; lado <= 1; lado++)
                {
                    float ox = -uy * radio * 0.6f * lado;
                    float oy = ux * radio * 0.6f * lado;
                    g.DrawLine(penEstela, x - ux * radio * 0.6f + ox, drawY - uy * radio * 0.6f + oy,
                        x - ux * radio * 2.2f + ox, drawY - uy * radio * 2.2f + oy);
                }
            }
            // Media luna de energia que cruza el mapa
            using (var penExt = new Pen(Color.FromArgb(200, 230, 35, 20), 5f * escala))
            using (var penMed = new Pen(Color.FromArgb(235, 245, 115, 30), 3f * escala))
            using (var penNuc = new Pen(Color.FromArgb(255, 255, 235, 170), 1.2f * escala))
            {
                g.DrawArc(penExt, cx - radio, cy - radio, radio * 2f, radio * 2f, angulo - 55f, 110f);
                g.DrawArc(penMed, cx - radio, cy - radio, radio * 2f, radio * 2f, angulo - 52f, 104f);
                g.DrawArc(penNuc, cx - radio, cy - radio, radio * 2f, radio * 2f, angulo - 48f, 96f);
            }
        }

        void DibujarTrianguloMana(Graphics g, float x, float y, ProyectilMapa p)
        {
            float escala = p.Escala;
            DibujarSombra(g, x, y + 6f, 14f * escala, 6f * escala);
            float drawY = y - p.Z;
            float mod = (float)Math.Sqrt(p.VelX * p.VelX + p.VelY * p.VelY);
            float ux = mod > 0.01f ? p.VelX / mod : 1f;
            float uy = mod > 0.01f ? p.VelY / mod : 0f;
            float px = -uy, py = ux;
            float s = 9f * escala;
            float pulso = 1f + 0.12f * (float)Math.Sin(juego.Tick * 0.5);
            g.FillEllipse(estilo.Brocha(Color.FromArgb(55, 85, 225, 165)), x - s * 1.4f * pulso, drawY - s * 1.4f * pulso, s * 2.8f * pulso, s * 2.8f * pulso);
            // Estela de particulas detras
            for (int i = 1; i <= 3; i++)
            {
                float lado = 7f - i * 1.5f;
                g.FillRectangle(estilo.Brocha(Color.FromArgb(150 - i * 35, 85, 225, 165)), x - ux * s * (0.9f + i * 0.7f) - lado / 2f, drawY - uy * s * (0.9f + i * 0.7f) - lado / 2f, lado, lado);
            }
            PointF[] tri =
            {
                new PointF(x + ux * s * 1.3f, drawY + uy * s * 1.3f),
                new PointF(x - ux * s * 0.8f + px * s, drawY - uy * s * 0.8f + py * s),
                new PointF(x - ux * s * 0.8f - px * s, drawY - uy * s * 0.8f - py * s)
            };
            g.FillPolygon(estilo.Brocha(Color.FromArgb(85, 225, 165)), tri);
            using (var penBorde = new Pen(Color.Black, 3f))
                g.DrawPolygon(penBorde, tri);
            float gx = (tri[0].X + tri[1].X + tri[2].X) / 3f;
            float gy = (tri[0].Y + tri[1].Y + tri[2].Y) / 3f;
            PointF[] interior = new PointF[3];
            for (int i = 0; i < 3; i++)
                interior[i] = new PointF(gx + (tri[i].X - gx) * 0.5f, gy + (tri[i].Y - gy) * 0.5f);
            g.FillPolygon(estilo.Brocha(Color.FromArgb(200, 255, 225)), interior);
            g.FillRectangle(estilo.Brocha(Color.FromArgb(40, 140, 105)), gx - 2f, gy - 2f, 4f, 4f);
        }

        void DibujarEscudoArmamento(Graphics g, float x, float y, bool impactado)
        {
            using (var penBorde = new Pen(Color.Black, 2))
            {
                g.FillEllipse(estilo.Brocha(impactado ? Color.FromArgb(140, 235, 255) : Color.FromArgb(145, 140, 145)), x - 11, y - 12, 22, 24);
                g.DrawEllipse(penBorde, x - 11, y - 12, 22, 24);
            }
            g.FillRectangle(estilo.Brocha(Color.FromArgb(95, 90, 95)), x - 3, y - 6, 6, 12);
            g.FillRectangle(estilo.Brocha(Color.White), x - 8, y - 2, 2, 3);
            g.FillRectangle(estilo.Brocha(Color.White), x + 6, y - 2, 2, 3);
        }
        void DibujarRomboMana(Graphics g, float x, float y, ProyectilMapa p)
        {
            DibujarSombra(g, x, y + 6, 18, 8);
            float drawY = y - p.Z;
            float escala = p.TicksCarga > 4 ? 7f : p.TicksCarga > 2 ? 11f : 14f;
            Color colorRombo = p.TicksCarga > 2 ? Color.LightGray : Color.FromArgb(85, 225, 165);
            PointF[] rombo =
            {
new PointF(x, drawY - escala),
new PointF(x + escala, drawY),
new PointF(x, drawY + escala),
new PointF(x - escala, drawY)
};
            using (var penBorde = new Pen(Color.Black, 2))
            {
                g.FillPolygon(estilo.Brocha(colorRombo), rombo);
                g.DrawPolygon(penBorde, rombo);
            }
            g.FillRectangle(estilo.Brocha(Color.FromArgb(40, 140, 105)), x - 2, drawY - 2, 4, 4);
        }
        // ------------------------------------------------------------------
        //  GUARDIAN DEL NUCLEO (jefe pre-final)
        // ------------------------------------------------------------------
        static readonly string[] SpriteGuardian = new[]
        {
"..L..L.LL.L..L..",
".LL.LLLLLLLL.LL.",
"LLLLLLLLLLLLLLLL",
".CCCCCCCCCCCCCC.",
"CCCCCCCCCCCCCCCC",
"CCOOCCCCCCCCOOCC",
"CCOOCCCCCCCCOOCC",
"CCCCCCCCCCCCCCCC",
"CCBBBBBBBBBBBBCC",
"CCBLBLBLLBLBLBCC",
"CCCBBBBBBBBBBCCC",
"BCCCCCCCCCCCCCCB",
".BCCCCCCCCCCCCB.",
".BBCCCCCCCCCCBB.",
"BB.BBCCCCCCBB.BB",
"BB..BB....BB..BB"
};
        void DibujarGuardian(Graphics g, float x, float y, SlimeMapa s)
        {
            const int px = 5;
            const int tam = 16 * px;
            bool fase2 = s.Vida * 2 <= s.VidaMax;
            Color rojo = fase2 ? Color.FromArgb(205, 50, 40) : Color.FromArgb(170, 40, 45);
            Color dorado = Color.FromArgb(240, 190, 65);
            Color oscuro = Color.FromArgb(80, 20, 35);
            Color ojos = Color.FromArgb(255, 245, 170);
            if (s.Derrotado)
            {
                if (s.TicksMuerte > Balance.DuracionMuerteJefe) return;
                DibujarMuerteGuardian(g, x, y, s, rojo, dorado, oscuro, ojos);
                return;
            }
            float temblor = 0f;
            if (s.Fase == FaseGuardian.Aviso) temblor = (juego.Tick % 2 == 0) ? 2f : -2f;
            DibujarSombra(g, x, y + 4, 86, 24);
            if (s.Fase == FaseGuardian.Aviso) DibujarAvisoGuardian(g, x, y, s);
            if (s.Fase == FaseGuardian.Onda) DibujarOndaGuardian(g, x, y, s);
            Color cuerpo = s.TicksGolpe > 0 ? Color.White : (s.Fase == FaseGuardian.Recuperar ? Color.FromArgb(120, 70, 75) : rojo);
            float drawY = y - tam + 8 - s.Z;
            DibujarTilePixel(g, "guardian|" + fase2, SpriteGuardian, (int)(x - tam / 2f + temblor), (int)drawY, px,
            cuerpo, dorado, oscuro, ojos);
            if (s.Fase == FaseGuardian.Recuperar)
            {
                Brush estrella = estilo.Brocha(Color.FromArgb(255, 235, 120));
                for (int i = 0; i < 3; i++)
                {
                    double ang = juego.Tick * 0.35 + i * 2.09;
                    g.FillRectangle(estrella, x + (float)Math.Cos(ang) * 30f - 3, drawY - 6 + (float)Math.Sin(ang) * 7f - 3, 6, 6);
                }
            }
            int bw = 96;
            int bx = (int)(x - bw / 2f);
            int by = (int)(drawY - 14);
            g.FillRectangle(estilo.Brocha(Rol.Superficie), bx, by, bw, 6);
            g.FillRectangle(estilo.Brocha(Rol.Aviso), bx, by, (int)((s.Vida / (float)s.VidaMax) * bw), 6);
            TextoCentro(g, "GUARDIÁN DEL NÚCLEO", estilo.Pequena, Rol.Aviso, new RectangleF(x - 90, by - 20, 180, 18));
        }
        void DibujarAvisoGuardian(Graphics g, float x, float y, SlimeMapa s)
        {
            int total = MotorExploracion.TicksAvisoGuardian(s.Vida * 2 <= s.VidaMax, s.Ataque);
            bool encendido = (s.TicksFase / 3) % 2 == 0;
            int alfa = encendido ? 120 : 55;
            float progreso = Math.Min(1f, s.TicksFase / (float)total);
            if (s.Ataque == AtaqueGuardian.Embestida)
            {
                const float largo = 560f;
                float cx = s.CargaX, cy = s.CargaY;
                var carril = cx != 0f
                ? new RectangleF(cx > 0 ? x : x - largo, y - 28, largo, 56)
                : new RectangleF(x - 28, cy > 0 ? y : y - largo, 56, largo);
                g.FillRectangle(estilo.Brocha(Color.FromArgb(alfa, 235, 55, 45)), carril);
                using (var pen = new Pen(Color.FromArgb(200, 255, 120, 90), 2))
                    g.DrawRectangle(pen, carril.X, carril.Y, carril.Width, carril.Height);
            }
            else
            {
                using (var penMax = new Pen(Color.FromArgb(alfa + 40, 255, 170, 60), 2))
                    g.DrawEllipse(penMax, x - 240f, y - 240f, 480f, 480f);
                float r = 240f * progreso;
                using (var penLleno = new Pen(Color.FromArgb(150, 255, 210, 120), 3))
                    g.DrawEllipse(penLleno, x - r, y - r, r * 2f, r * 2f);
            }
            TextoCentro(g, "!", estilo.Grande, Rol.Peligro, new RectangleF(x - 20, y - 130, 40, 30));
        }
        void DibujarOndaGuardian(Graphics g, float x, float y, SlimeMapa s)
        {
            float r = s.OndaRadio;
            int alfa = (int)Math.Max(40f, 230f * (1f - r / 250f));
            using (var penExterior = new Pen(Color.FromArgb(alfa / 2, 255, 140, 40), 14))
            using (var penNucleo = new Pen(Color.FromArgb(alfa, 255, 245, 200), 4))
            {
                g.DrawEllipse(penExterior, x - r, y - r, r * 2f, r * 2f);
                g.DrawEllipse(penNucleo, x - r, y - r, r * 2f, r * 2f);
            }
        }
        void DibujarMuerteGuardian(Graphics g, float x, float y, SlimeMapa s, Color rojo, Color dorado, Color oscuro, Color ojos)
        {
            const int px = 5;
            const int tam = 16 * px;
            int t = s.TicksMuerte;
            int total = Balance.DuracionMuerteJefe;
            float aplaste = t < 35 ? 0f : Math.Min(1f, (t - 35) / 25f);
            float escalaY = 1f - 0.92f * aplaste;
            float escalaX = 1f + 0.35f * aplaste;
            float temblor = t < 35 ? ((t % 2 == 0) ? 3f : -3f) : 0f;
            DibujarSombra(g, x, y + 4, 86 * (1f + 0.3f * aplaste), 24);
            if (aplaste < 1f)
            {
                Color cuerpo = (t < 35 && (t / 3) % 2 == 0) ? Color.White : rojo;
                var estado = g.Save();
                g.TranslateTransform(x + temblor, y + 4);
                g.ScaleTransform(escalaX, escalaY);
                DibujarTilePixel(g, "guardian|muerte|" + cuerpo.ToArgb(), SpriteGuardian, -tam / 2, -tam + 4, px,
                cuerpo, dorado, oscuro, ojos);
                g.Restore(estado);
            }
            int inicioFrag = 30;
            if (t > inicioFrag)
            {
                float tf = t - inicioFrag;
                float vida = Math.Max(0f, 1f - tf / (total - inicioFrag));
                int alfa = (int)(255 * vida);
                Color[] colores = { rojo, dorado, oscuro, ojos };
                for (int i = 0; i < 18; i++)
                {
                    double ang = i * 2.399963 + 0.5;
                    float vel = 2.2f + (i % 5) * 0.9f;
                    float fx = x + (float)Math.Cos(ang) * vel * tf * 0.9f;
                    float fy = y - 24f + (float)Math.Sin(ang) * vel * tf * 0.35f - (14f * tf - 0.5f * tf * tf) * 0.5f * (0.4f + (i % 3) * 0.3f);
                    if (fy > y + 6f) fy = y + 6f;
                    int lado = 4 + (i % 3) * 2;
                    Color c = colores[i % colores.Length];
                    g.FillRectangle(estilo.Brocha(Color.FromArgb(alfa, c)), fx, fy, lado, lado);
                }
            }
            if (t > 30 && t < 60)
            {
                float r = (t - 30) * 4f;
                using (var pen = new Pen(Color.FromArgb(Math.Max(0, 200 - (t - 30) * 7), 255, 235, 160), 4))
                    g.DrawEllipse(pen, x - r, y - r * 0.4f, r * 2f, r * 0.8f);
            }
        }
        void DibujarSlime(Graphics g, float x, float y, SlimeMapa s)
        {
            if (s.EsPreFinal)
            {
                DibujarGuardian(g, x, y, s);
                return;
            }
            DibujarSombra(g, x, y + 4, s.EsJefe ? 54 : 34, s.EsJefe ? 18 : 12);
            int px = s.EsJefe ? 5 : 3;
            int tam = 12 * px;
            float drawY = y - tam + 6 - s.Z;
            Color baseColor = s.TicksGolpe > 0
            ? Color.White
            : (s.EsIris ? Color.FromArgb(150, 60, 200) : (s.EsJefe ? C(Rol.Peligro) : ColorEfecto(s.Efecto)));
            // Gotitas de baba en el suelo alrededor del slime
            if (s.TicksGolpe == 0)
            {
                Brush bGota = estilo.Brocha(Color.FromArgb(170, baseColor));
                g.FillRectangle(bGota, x - tam / 2f - 5, y + 1, 4, 3);
                g.FillRectangle(bGota, x + tam / 2f + 2, y + 2, 5, 3);
                g.FillRectangle(bGota, x - 4, y + 5, 3, 2);
            }
            DibujarTilePixel(g, "slime_v2|" + (int)(s.EsIris ? EfectoEnemigo.Ninguno : s.Efecto), SpriteMiniEnemigo,
            (int)(x - tam / 2f), (int)drawY, px,
            baseColor, ControlPaint.Light(baseColor, 0.35f), ControlPaint.Dark(baseColor, 0.35f), C(Rol.EnemigoOjo));
            if (s.TicksGolpe == 0) DibujarAuraElemento(g, x, drawY, tam, s);
            if (s.Vida < s.VidaMax || s.EsJefe)
            {
                int bw = s.EsJefe ? 56 : 36;
                int bx = (int)(x - bw / 2f);
                int by = (int)(drawY - 10);
                g.FillRectangle(estilo.Brocha(Rol.Superficie), bx, by, bw, 5);
                g.FillRectangle(estilo.Brocha(s.EsJefe ? C(Rol.Aviso) : C(Rol.Peligro)), bx, by, (int)((s.Vida / (float)s.VidaMax) * bw), 5);
            }
            if (s.EsIris)
                TextoCentro(g, "I.R.I.S.", estilo.Pequena, Rol.Aviso, new RectangleF(x - 40, drawY - 32, 80, 18));
        }
        void DibujarAuraElemento(Graphics g, float x, float drawY, int tam, SlimeMapa s)
        {
            if (s.EsIris || s.Efecto == EfectoEnemigo.Ninguno || s.Efecto == EfectoEnemigo.Liquido) return;
            int t = juego.Tick;
            float cx = x;
            float arriba = drawY;
            switch (s.Efecto)
            {
                case EfectoEnemigo.Electricidad:
                    if ((t / 3) % 2 == 0)
                    {
                        Brush b = estilo.Brocha(C(Rol.EnemigoElectricidad));
                        g.FillRectangle(b, cx - tam / 2f - 6, arriba + 8, 4, 4);
                        g.FillRectangle(b, cx - tam / 2f - 10, arriba + 12, 4, 4);
                        g.FillRectangle(b, cx + tam / 2f + 2, arriba + 14, 4, 4);
                        g.FillRectangle(b, cx + tam / 2f + 6, arriba + 10, 4, 4);
                    }
                    break;
                case EfectoEnemigo.Vapor:
                    for (int i = 0; i < 3; i++)
                    {
                        float subida = ((t + i * 7) % 20) * 1.2f;
                        g.FillRectangle(estilo.Brocha(Color.FromArgb(150 - (int)(subida * 5), C(Rol.EnemigoVapor))),
                        cx - 10 + i * 9, arriba - subida, 5, 5);
                    }
                    break;
                case EfectoEnemigo.Fuego:
                    {
                        int llama = (t / 4) % 3;
                        Brush b = estilo.Brocha(Color.FromArgb(220, 255, 190, 60));
                        g.FillRectangle(b, cx - 4 + llama * 3, arriba - 8 - llama * 2, 5, 7);
                        g.FillRectangle(b, cx + 6 - llama * 2, arriba - 5, 4, 5);
                        break;
                    }
                case EfectoEnemigo.Veneno:
                    {
                        float gota = ((t + (int)x) % 18) * 0.9f;
                        g.FillRectangle(estilo.Brocha(C(Rol.EnemigoVeneno)), cx - tam / 2f + 6, drawY + tam - 4 + gota, 4, 5);
                        break;
                    }
                case EfectoEnemigo.Roca:
                    g.FillRectangle(estilo.Brocha(ControlPaint.Dark(C(Rol.EnemigoRoca), 0.4f)), cx - 8, arriba + 4, 5, 4);
                    g.FillRectangle(estilo.Brocha(ControlPaint.Light(C(Rol.EnemigoRoca), 0.3f)), cx + 4, arriba + 8, 4, 4);
                    break;
            }
        }
        // ------------------------------------------------------------------
        //  HUD
        // ------------------------------------------------------------------
        void DibujarHud(Graphics g)
        {
            Cadete cadete = juego.Cadete;
            var exp = juego.Exploracion;
            int vivos = 0;
            bool hayJefe = false;
            for (int i = 0; i < exp.Slimes.Count; i++)
            {
                SlimeMapa s = exp.Slimes[i];
                if (s.Derrotado) continue;
                vivos++;
                if (s.EsJefe) hayJefe = true;
            }
            Color fondoHud = C(Rol.Superficie);
            fondoHud = Color.FromArgb(205, fondoHud);
            var estado = new Rectangle(14, 12, 330, 122);
            estilo.DibujarCajaPixel(g, estado, fondoHud, C(Rol.Aviso), C(Rol.TextoSuave), 3);
            Texto(g, juego.TipoPersonaje + " · " + cadete.Nombre + " · Nv " + cadete.Nivel, estilo.Pequena, Rol.Aviso, estado.X + 14, estado.Y + 10);
            Barra(g, estado.X + 14, estado.Y + 32, estado.Width - 28, 22, cadete.Vida, Rol.Peligro, Idiomas.T("stat.vida"));
            Barra(g, estado.X + 14, estado.Y + 60, estado.Width - 28, 22, cadete.Poder, Rol.Aviso, Idiomas.T("genesis.poder"));
            Texto(g, Idiomas.T("genesis.botiquines") + ": " + cadete.Recursos, estilo.Pequena, Rol.Texto, estado.X + 14, estado.Y + 92);
            int ancho = 340;
            var info = new Rectangle(ClientSize.Width - ancho - 14, 12, ancho, 122);
            estilo.DibujarCajaPixel(g, info, fondoHud, C(Rol.Acento), C(Rol.TextoSuave), 3);
            Texto(g, Idiomas.T("genesis.enemigos") + ": " + vivos, estilo.Pequena, Rol.Texto, info.X + 14, info.Y + 10);
            Texto(g, Idiomas.T("genesis.jefe_zona") + ": " + (hayJefe ? Idiomas.T("genesis.peligro_alto") : Idiomas.T("genesis.despejado")),
            estilo.Pequena, hayJefe ? Rol.Peligro : Rol.Exito, info.X + 14, info.Y + 30);
            Mision mision = juego.MisionActual;
            Texto(g, Idiomas.T("genesis.mision") + ":", estilo.Pequena, Rol.TextoSuave, info.X + 14, info.Y + 54);
            TextoCaja(g, mision != null ? mision.Descripcion : Idiomas.T("genesis.misiones_completas"), estilo.Pequena, Rol.Texto,
            new RectangleF(info.X + 14, info.Y + 72, info.Width - 28, 46));
            Texto(g, Idiomas.T("genesis.controles"), estilo.Pequena, Rol.TextoSuave, 16, ClientSize.Height - 24);
        }
        // ------------------------------------------------------------------
        //  INVENTARIO Y MAPA (SOLO INFORMATIVO)
        // ------------------------------------------------------------------
        void DibujarInventarioRapido(Graphics g)
        {
            g.FillRectangle(estilo.Brocha(Color.FromArgb(190, 10, 14, 22)), ClientRectangle);
            var r = new Rectangle(ClientSize.Width / 2 - 360, 60, 720, 480);
            Marco(g, r, Idiomas.T("inv.titulo"), Rol.Aviso);
            var exp = juego.Exploracion;
            var lista = exp.FragmentosObtenidos();
            bool selBotiquin = exp.CursorInventario == 0;
            var filaBot = new Rectangle(r.X + 24, r.Y + 52, r.Width - 48, 46);
            if (selBotiquin)
                estilo.DibujarCajaPixel(g, filaBot, C(Rol.SuperficieSeleccion), C(Rol.Exito), C(Rol.Acento), 2);
            Texto(g, (selBotiquin ? "▶ " : "  ") + Idiomas.T("inv.botiquines") + ": " + juego.Cadete.Recursos + "  [ENTER]", estilo.Negrita, Rol.Exito, filaBot.X + 12, filaBot.Y + 12);
            Texto(g, Idiomas.T("inv.fragmentos_header") + " (" + lista.Count + "/" + MotorExploracion.TotalFragmentos + "):", estilo.Negrita, Rol.Acento, r.X + 24, r.Y + 114);
            int yFrag = r.Y + 144;
            if (lista.Count == 0)
            {
                Texto(g, Idiomas.T("inv.sin_fragmentos"), estilo.Normal, Rol.TextoSuave, r.X + 32, yFrag);
            }
            else
            {
                for (int i = 0; i < lista.Count; i++)
                {
                    bool sel = exp.CursorInventario == i + 1;
                    var fila = new Rectangle(r.X + 24, yFrag + i * 44, r.Width - 48, 38);
                    if (sel)
                        estilo.DibujarCajaPixel(g, fila, C(Rol.SuperficieSeleccion), C(Rol.Aviso), C(Rol.Acento), 2);
                    Texto(g, (sel ? "▶ " : "  ") + Idiomas.T("fragmento." + lista[i] + ".titulo"), estilo.Normal, sel ? Rol.Aviso : Rol.Texto, fila.X + 12, fila.Y + 9);
                }
            }
            if (exp.CursorInventario > 0 && exp.CursorInventario <= lista.Count)
            {
                int idSel = lista[exp.CursorInventario - 1];
                var cajaLectura = new Rectangle(r.X + 24, r.Bottom - 135, r.Width - 48, 92);
                estilo.DibujarCajaPixel(g, cajaLectura, C(Rol.Fondo), C(Rol.Acento), C(Rol.TextoSuave), 2);
                TextoCaja(g, Idiomas.T("fragmento." + idSel + ".texto"), estilo.Normal, Rol.Texto, new RectangleF(cajaLectura.X + 14, cajaLectura.Y + 12, cajaLectura.Width - 28, cajaLectura.Height - 24));
            }
            TextoCentro(g, Idiomas.T("inv.ayuda"), estilo.Pequena, Rol.TextoSuave, new RectangleF(r.X, r.Bottom - 30, r.Width, 22));
        }
        void DibujarMapaRegional(Graphics g)
        {
            g.FillRectangle(estilo.Brocha(Color.FromArgb(185, 10, 14, 22)), ClientRectangle);
            var r = new Rectangle(Math.Max(10, ClientSize.Width / 2 - 380), 45, 760, 520);
            Marco(g, r, Idiomas.T("mapa.titulo"), Rol.Acento);
            var areaMapa = new Rectangle(r.X + 24, r.Y + 46, r.Width - 48, 340);
            g.FillRectangle(estilo.Brocha(Color.FromArgb(24, 42, 68)), areaMapa);
            Brush bTierra = estilo.Brocha(Color.FromArgb(46, 92, 68));
            g.FillRectangle(bTierra, areaMapa.X + 45, areaMapa.Y + 45, 420, 250);
            g.FillRectangle(bTierra, areaMapa.X + 490, areaMapa.Y + 95, 175, 160);
            var exp = juego.Exploracion;
            foreach (var nodo in exp.Nodos)
            {
                float x1 = areaMapa.X + nodo.MapX * areaMapa.Width;
                float y1 = areaMapa.Y + nodo.MapY * areaMapa.Height;
                foreach (int idVecino in nodo.Conexiones)
                {
                    if (idVecino <= nodo.Id || idVecino >= exp.Nodos.Count) continue;
                    var vecino = exp.Nodos[idVecino];
                    float x2 = areaMapa.X + vecino.MapX * areaMapa.Width;
                    float y2 = areaMapa.Y + vecino.MapY * areaMapa.Height;
                    Color colorRuta = (nodo.EsRutaAgua || vecino.EsRutaAgua)
                    ? Color.FromArgb(80, 195, 255)
                    : Color.FromArgb(235, 195, 65);
                    using (var penBorde = new Pen(Color.Black, 10))
                    using (var penRuta = new Pen(colorRuta, 6))
                    {
                        g.DrawLine(penBorde, x1, y1, x2, y2);
                        g.DrawLine(penRuta, x1, y1, x2, y2);
                    }
                }
            }
            bool pulsoJefe = (juego.Tick / 8) % 2 == 0;
            using (var penB = new Pen(Color.White, 2))
            {
                for (int i = 0; i < exp.Nodos.Count; i++)
                {
                    var n = exp.Nodos[i];
                    float nx = areaMapa.X + n.MapX * areaMapa.Width;
                    float ny = areaMapa.Y + n.MapY * areaMapa.Height;
                    if (n.EsJefeFinal)
                    {
                        var rectJefe = new RectangleF(nx - 22, ny - 14, 44, 28);
                        Color cJefe = pulsoJefe ? Color.FromArgb(230, 45, 55) : Color.FromArgb(165, 25, 35);
                        g.FillRectangle(estilo.Brocha(cJefe), rectJefe);
                        g.DrawRectangle(penB, rectJefe.X, rectJefe.Y, rectJefe.Width, rectJefe.Height);
                    }
                    else if (n.EsJefePreFinal)
                    {
                        var rectPre = new RectangleF(nx - 17, ny - 11, 34, 22);
                        Color cPre = n.Completado ? Color.FromArgb(90, 200, 120)
                        : !n.Desbloqueado ? Color.FromArgb(95, 100, 115)
                        : (pulsoJefe ? Color.FromArgb(245, 150, 45) : Color.FromArgb(200, 110, 30));
                        g.FillRectangle(estilo.Brocha(cPre), rectPre);
                        g.DrawRectangle(penB, rectPre.X, rectPre.Y, rectPre.Width, rectPre.Height);
                    }
                    else
                    {
                        g.FillEllipse(estilo.Brocha(ColorNodo(n)), nx - 12, ny - 12, 24, 24);
                        g.DrawEllipse(penB, nx - 12, ny - 12, 24, 24);
                    }
                    // Etiqueta fija en el nodo 0 para ubicar la unica Base
                    if (n.Id == 0)
                        TextoContorno(g, "BASE", estilo.Pequena, C(Rol.Aviso), nx - 18, ny + 15);
                    // Icono de tu cadete en la zona donde te encuentras actualmente
                    if (n.Id == exp.NodoActual)
                        DibujarCadete(g, nx - 16, ny - 36, 0.45f, ColorJugador, 0, false, juego.Clase);
                }
            }
            var actualNodo = exp.Nodos[Math.Max(0, Math.Min(exp.Nodos.Count - 1, exp.NodoActual))];
            var panelInfo = new Rectangle(r.X + 24, areaMapa.Bottom + 12, r.Width - 48, 112);
            string etiquetaJefe = actualNodo.EsJefeFinal ? "  [" + Idiomas.T("mapa.alerta_jefe") + "]" : "";
            Marco(g, panelInfo, "UBICACIÓN ACTUAL: " + Idiomas.T(actualNodo.ClaveNombre) + etiquetaJefe, actualNodo.EsJefeFinal ? Rol.Peligro : Rol.Acento);
            Texto(g, Idiomas.T("mapa.peligro") + ": " + new string('★', actualNodo.NivelPeligro), estilo.Normal, Rol.Texto, panelInfo.X + 14, panelInfo.Y + 46);
            if (actualNodo.Efecto != EfectoEnemigo.Ninguno)
                Texto(g, "◈ " + actualNodo.Efecto.Codigo(), estilo.Negrita, ColorEfecto(actualNodo.Efecto), panelInfo.X + 330, panelInfo.Y + 46);
            Texto(g, "Camina hacia los bordes para avanzar · [M] o ESC cerrar mapa", estilo.Pequena, Rol.TextoSuave, panelInfo.X + 14, panelInfo.Y + 82);
        }
        Color ColorNodo(NodoMapa nodo)
        {
            if (!nodo.Desbloqueado) return Color.FromArgb(95, 100, 115);
            if (nodo.Completado) return Color.FromArgb(90, 200, 120);
            return Color.FromArgb(65, 165, 245);
        }
    }
}