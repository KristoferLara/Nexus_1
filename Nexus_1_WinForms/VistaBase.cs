using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;

namespace WinForms
{
    public sealed class VistaBase : VistaJuego
    {
        const float Suavizado = 0.58f;
        const int Celda = 70;
        const int OrigenY = 90;

        float visX;
        float visY;

        readonly Action<Graphics, Size> pintarFondo;

        // Sprites Pixel Art de 16x16 para el interior de la Base
        static readonly string[] SpriteCama = new[]
        {
            "................",
            "................",
            ".MM..........MM.",
            ".MMMMMMMMMMMMMM.",
            ".MWWWCCCCCCCCCM.",
            ".MWWWCCCCCCCCCM.",
            ".MWWWCCCCCCCCCM.",
            ".MWWWCCCCCCCCCM.",
            ".MWWWCCCCCCCCCM.",
            ".MWWWCCCCCCCCCM.",
            ".MMMMMMMMMMMMMM.",
            ".MM..........MM.",
            ".SS..........SS.",
            "................",
            "................",
            "................"
        };

        static readonly string[] SpriteTerminal = new[]
        {
            "................",
            "..MMMMMMMMMMMM..",
            ".MLLLLLLLLLLLLM.",
            ".MLPPPPPPPPPPLM.",
            ".MLPWWPPPPPPPLM.",
            ".MLPPPPWWWWPPLM.",
            ".MLPWWPPPPPPPLM.",
            ".MLPPPPPPPPPPLM.",
            ".MLLLLLLLLLLLLM.",
            "..MMMMMMMMMMMM..",
            ".....MMMMMM.....",
            "...MMMMMMMMMM...",
            "..MLLLLLLLLLLM..",
            "..MMMMMMMMMMMM..",
            "................",
            "................"
        };

        static readonly string[] SpriteEquipamiento = new[]
        {
            "................",
            "................",
            "..BBBBBBBBBBBB..",
            ".BMMMMMMMMMMMMB.",
            ".BMLLLLLLLLLLMB.",
            ".BMLLLLLLLLLLMB.",
            ".BBBBBBCCBBBBBB.",
            ".BMMMMBCCBMMMMB.",
            ".BMLLLLLLLLLLMB.",
            ".BMLLLLLLLLLLMB.",
            ".BMLLLLLLLLLLMB.",
            ".BMMMMMMMMMMMMB.",
            "..BBBBBBBBBBBB..",
            "................",
            "................",
            "................"
        };

        static readonly string[] SpritePuerta = new[]
        {
            "..MMMMMMMMMMMM..",
            ".MLLLLLLLLLLLLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLCCCCCCCCCCLM.",
            ".MLLLLLLLLLLLLM.",
            "MMMMMMMMMMMMMMMM"
        };

        static readonly string[] SpriteCandado = new[]
        {
            "......AAAA......",
            ".....A....A.....",
            ".....A....A.....",
            "....AAAAAAAA....",
            "....AAAKKAAA....",
            "....AAAKKAAA....",
            "....AAAAAAAA....",
            "................"
        };

        public VistaBase(Juego juego, EstiloVisual estilo) : base(juego, estilo)
        {
            pintarFondo = PintarFondo;
        }

        protected override bool Animada
        {
            get { return true; }
        }

        public override void AlMostrar()
        {
            visX = juego.BCol;
            visY = juego.BFila;
            base.AlMostrar();
        }

        public override void Avanzar()
        {
            visX += (juego.BCol - visX) * Suavizado;
            visY += (juego.BFila - visY) * Suavizado;
            base.Avanzar();
        }

        static int OrigenX(int anchoVista, int columnas)
        {
            return (anchoVista - columnas * Celda) / 2;
        }

        protected override void Dibujar(Graphics g)
        {
            char[,] mapa = juego.MapaBase;
            int filas = mapa.GetLength(0);
            int columnas = mapa.GetLength(1);
            int ox = OrigenX(ClientSize.Width, columnas);
            int oy = OrigenY;

            // Marco, muros con perspectiva, suelo decorado y objetos fijos
            DibujarCapaEstatica(g, "base_fondo_v2", pintarFondo);

            // Terminal animada y halo de luz ambiental dinámico
            for (int f = 0; f < filas; f++)
            {
                for (int c = 0; c < columnas; c++)
                {
                    if (mapa[f, c] == 'T')
                    {
                        int tx = ox + c * Celda;
                        int ty = oy + f * Celda;
                        DibujarLuzAmbiental(g, tx + Celda / 2, ty + Celda / 2 + 6, 86, C(Rol.Acento), 26);
                        DibujarTerminal(g, tx + 2, ty + 2);
                    }
                }
            }

            // Cadete con sombra de contacto en el suelo
            float cx = ox + visX * Celda + 14;
            float cy = oy + visY * Celda + 6;
            g.FillEllipse(estilo.Brocha(Color.FromArgb(95, 0, 0, 0)), cx + 4, cy + 44, 32, 12);

            int vaiven = (int)(Math.Sin(juego.Tick * 0.4) * 2);
            DibujarCadete(g, cx, cy, 0.8f, ColorJugador, vaiven);

            // Etiquetas flotantes [E] cuando el jugador se acerca a un objeto interactivo
            DibujarIndicadoresCercanos(g, mapa, filas, columnas, ox, oy);

            Texto(g, "Cama · Terminal · Equipamiento · Salida · Bloqueada", estilo.Pequena, Rol.TextoSuave, ox, oy + filas * Celda + 20);
            Texto(g, "[W A S D] mover   [Esc] volver", estilo.Pequena, Rol.TextoSuave, ox, oy + filas * Celda + 44);
        }

        void DibujarIndicadoresCercanos(Graphics g, char[,] mapa, int filas, int columnas, int ox, int oy)
        {
            int pulsoY = (int)(Math.Sin(juego.Tick * 0.25) * 3);

            for (int f = 0; f < filas; f++)
            {
                for (int c = 0; c < columnas; c++)
                {
                    char celda = mapa[f, c];
                    if (celda != 'C' && celda != 'T' && celda != 'E' && celda != 'S') continue;

                    int dist = Math.Abs(juego.BFila - f) + Math.Abs(juego.BCol - c);
                    if (dist > 1) continue;

                    int bx = ox + c * Celda + Celda / 2 - 16;
                    int by = oy + f * Celda - 16 + pulsoY;
                    var badge = new Rectangle(bx, by, 32, 20);

                    estilo.DibujarCajaPixel(g, badge, C(Rol.Fondo), C(Rol.Aviso), C(Rol.TextoSuave), 2);
                    TextoCentro(g, "[E]", estilo.Pequena, Rol.Aviso, badge);
                }
            }
        }

        void PintarFondo(Graphics g, Size tam)
        {
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

            char[,] mapa = juego.MapaBase;
            int filas = mapa.GetLength(0);
            int columnas = mapa.GetLength(1);
            int ox = OrigenX(tam.Width, columnas);
            int oy = OrigenY;

            Marco(g, new Rectangle(ox - 20, oy - 55, columnas * Celda + 40, filas * Celda + 160), "BASE OPERATIVA", Rol.Acento);

            // Primera pasada: dibujar suelo, decoración del piso y muros con perspectiva
            for (int f = 0; f < filas; f++)
            {
                for (int c = 0; c < columnas; c++)
                {
                    DibujarBaseCelda(g, mapa, f, c, filas, ox + c * Celda, oy + f * Celda, Celda);
                }
            }

            // Segunda pasada: luces ambientales y objetos encima del suelo
            for (int f = 0; f < filas; f++)
            {
                for (int c = 0; c < columnas; c++)
                {
                    DibujarObjetoCelda(g, mapa[f, c], ox + c * Celda, oy + f * Celda, Celda);
                }
            }
        }

        void DibujarBaseCelda(Graphics g, char[,] mapa, int f, int c, int totalFilas, int x, int y, int t)
        {
            char simbolo = mapa[f, c];
            var area = new Rectangle(x, y, t - 2, t - 2);

            // 1. Muros metálicos con profundidad 2.5D
            if (simbolo == '|')
            {
                Color muroBase = C(Rol.MapaMuro);
                Color muroLuz = ControlPaint.Light(muroBase, 0.25f);
                Color muroCara = ControlPaint.Dark(muroBase, 0.28f);
                Color muroSombra = ControlPaint.Dark(muroBase, 0.45f);

                g.FillRectangle(estilo.Brocha(muroBase), area);
                g.FillRectangle(estilo.Brocha(muroLuz), x, y, t - 2, 4);
                g.FillRectangle(estilo.Brocha(muroLuz), x, y, 4, t - 2);

                // Si debajo hay piso transitables, dibujamos la cara frontal del muro (perspectiva)
                bool muroSuperiorConPisoDebajo = (f + 1 < totalFilas && mapa[f + 1, c] != '|');
                if (muroSuperiorConPisoDebajo)
                {
                    g.FillRectangle(estilo.Brocha(muroCara), x, y + t - 16, t - 2, 14);
                    g.FillRectangle(estilo.Brocha(muroSombra), x, y + t - 4, t - 2, 4);
                    // Sombra proyectada directamente sobre la baldosa de abajo
                    g.FillRectangle(estilo.Brocha(Color.FromArgb(75, 0, 0, 0)), x, y + t, t - 2, 10);
                }
                else
                {
                    g.FillRectangle(estilo.Brocha(muroCara), x, y + t - 6, t - 2, 4);
                }

                // Remaches en las esquinas
                Brush bRemache = estilo.Brocha(muroSombra);
                g.FillRectangle(bRemache, x + 8, y + 8, 4, 4);
                g.FillRectangle(bRemache, x + t - 14, y + 8, 4, 4);
                if (!muroSuperiorConPisoDebajo)
                {
                    g.FillRectangle(bRemache, x + 8, y + t - 14, 4, 4);
                    g.FillRectangle(bRemache, x + t - 14, y + t - 14, 4, 4);
                }
                return;
            }

            // 2. Suelo de la base con baldosas y detalles técnicos
            Color sueloColor = C(Rol.MapaSueloBase);
            g.FillRectangle(estilo.Brocha(sueloColor), area);
            g.FillRectangle(estilo.Brocha(ControlPaint.Dark(sueloColor, 0.14f)), x, y + t - 4, t - 2, 2);
            g.FillRectangle(estilo.Brocha(ControlPaint.Dark(sueloColor, 0.10f)), x + t - 4, y, 2, t - 2);
            // Detalles variados según la posición de la baldosa
            int patron = (f * 7 + c * 13) % 11;
            if (patron == 1 || patron == 6)
            {
                // Rejilla de ventilación en el suelo
                int rx = x + 16;
                int ry = y + 20;
                g.FillRectangle(estilo.Brocha(ControlPaint.Dark(sueloColor, 0.25f)), rx, ry, 34, 24);
                for (int linea = 0; linea < 4; linea++)
                {
                    g.FillRectangle(estilo.Brocha(ControlPaint.Dark(sueloColor, 0.45f)), rx + 4, ry + 4 + linea * 5, 26, 2);
                }
            }
            else if (patron == 3)
            {
                // Cableado técnico en la esquina de la baldosa
                Color cableAcento = ControlPaint.Dark(C(Rol.Acento), 0.35f);
                g.FillRectangle(estilo.Brocha(cableAcento), x + 6, y + t - 14, 24, 3);
                g.FillRectangle(estilo.Brocha(cableAcento), x + 27, y + t - 14, 3, 12);
            }
            else
            {
                // Perno sutil de baldosa
                g.FillRectangle(estilo.Brocha(ControlPaint.Light(sueloColor, 0.10f)), x + 5, y + 5, 3, 3);
            }
        }
        void DibujarObjetoCelda(Graphics g, char simbolo, int x, int y, int t)
        {
            const int px = 4;
            int sx = x + 2;
            int sy = y + 2;
            if (simbolo == 'C')
            {
                // Alfombra acogedora debajo de la cama
                Color alfombra = ControlPaint.Dark(C(Rol.ObjetoCama), 0.35f);
                Color bordeAlfombra = C(Rol.Aviso);
                g.FillRectangle(estilo.Brocha(alfombra), x + 4, y + 8, t - 10, t - 14);
                g.FillRectangle(estilo.Brocha(bordeAlfombra), x + 4, y + 8, t - 10, 2);
                g.FillRectangle(estilo.Brocha(bordeAlfombra), x + 4, y + t - 8, t - 10, 2);
                DibujarObjetoBase(g, "cama", SpriteCama, sx, sy, px, C(Rol.ObjetoMetal), C(Rol.ObjetoCama), C(Rol.ObjetoSabana), Color.Black);
            }
            else if (simbolo == 'E')
            {
                DibujarLuzAmbiental(g, x + t / 2, y + t / 2 + 4, 72, C(Rol.ObjetoOro), 22);
                DibujarObjetoBase(g, "equipo", SpriteEquipamiento, sx, sy, px, C(Rol.ObjetoMaderaOscura), C(Rol.ObjetoMadera), C(Rol.ObjetoOro), C(Rol.ObjetoMetal));
            }
            else if (simbolo == 'S' || simbolo == 'B')
            {
                Color colorLuzPuerta = simbolo == 'S' ? C(Rol.Exito) : C(Rol.Peligro);
                DibujarLuzAmbiental(g, x + t / 2, y + t / 2, 84, colorLuzPuerta, 32);
                DibujarObjetoBase(g, simbolo == 'S' ? "puerta_s" : "puerta_b", SpritePuerta, sx, sy, px, C(Rol.ObjetoMetal),
                ControlPaint.Dark(C(Rol.ObjetoMetal), 0.25f), colorLuzPuerta, Color.White);
                if (simbolo == 'B')
                    DibujarCandado(g, sx, sy + 20, px, C(Rol.Aviso));
            }
        }
        void DibujarLuzAmbiental(Graphics g, int cx, int cy, int radio, Color color, int alfaCentro)
        {
            g.FillEllipse(estilo.Brocha(Color.FromArgb(alfaCentro / 2, color)), cx - radio, cy - radio / 2, radio * 2, radio);
            g.FillEllipse(estilo.Brocha(Color.FromArgb(alfaCentro, color)), cx - radio / 2, cy - radio / 4, radio, radio / 2);
        }
        void DibujarTerminal(Graphics g, int sx, int sy)
        {
            bool alterno = (juego.Tick / 16) % 2 != 0;
            Color textoMonitor = alterno ? C(Rol.Aviso) : Color.White;
            DibujarObjetoBase(g, alterno ? "terminal_b" : "terminal_a", SpriteTerminal, sx, sy, 4,
            C(Rol.ObjetoMetal), C(Rol.ObjetoPantalla), C(Rol.Acento), textoMonitor);
        }
        static Dictionary<char, Color> PaletaObjeto(Color metal, Color principal, Color detalle, Color acento)
        {
            return new Dictionary<char, Color>
{
{ 'M', metal },
{ 'L', principal }, { 'B', principal },
{ 'C', detalle }, { 'P', detalle },
{ 'W', acento },
{ 'S', Color.FromArgb(110, 0, 0, 0) }
};
        }
        void DibujarObjetoBase(Graphics g, string clave, string[] sprite, int x, int y, int px, Color metal, Color principal, Color detalle, Color acento)
        {
            DibujarSpritePixel(g, "base|" + clave, sprite, () => PaletaObjeto(metal, principal, detalle, acento), px, x, y);
        }
        void DibujarCandado(Graphics g, int x, int y, int px, Color colorCandado)
        {
            DibujarSpritePixel(g, "base|candado", SpriteCandado, () => new Dictionary<char, Color>
{
{ 'A', colorCandado },
{ 'K', Color.FromArgb(30, 30, 35) }
}, px, x, y);
        }
    }
}