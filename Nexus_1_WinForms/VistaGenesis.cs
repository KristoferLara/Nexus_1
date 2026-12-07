using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace WinForms
{
    public sealed class VistaGenesis : VistaJuego
    {
        public const int MargenSuperior = 64;
        const int AnchoPanelLateral = 360;
        const int AltoReservado = 110;

        static readonly string[] SpriteBase = new[]
        {
            ".....AA.....",
            "....AAAA....",
            "...AAAAAA...",
            "..AAAAAAAA..",
            ".AAAAAAAAAA.",
            "BBBBBBBBBBBB",
            ".BMMMMMMMMB.",
            ".BMMPPPPMMB.",
            ".BMMPPPPMMB.",
            ".BMMPPPPMMB.",
            ".BMMMMMMMMB.",
            "BBBBBBBBBBBB"
        };

        static readonly string[] SpriteArbol = new[]
        {
            ".....LL.....",
            "....LLLL....",
            "...LLLLLL...",
            "..LLCCCCLL..",
            "...CCCCCC...",
            "..CCCCCCCC..",
            ".CCCCCCCCCC.",
            "CCCCCCCCCCCC",
            ".CCCCCCCCCC.",
            "....TTTT....",
            "....TTTT....",
            "...TTTTTT..."
        };

        static readonly string[] SpriteMiniEnemigo = new[]
        {
            "............",
            "...CCCCCC...",
            "..CLLLLLLC..",
            ".CCCCCCCCCC.",
            ".CCOOCCOOCC.",
            ".CCOOCCOOCC.",
            ".CCCCCCCCCC.",
            "..CCSSSSCC..",
            "...CCCCCC...",
            "..CC.CC.CC..",
            ".CC..CC..CC.",
            "............"
        };

        public VistaGenesis(Juego juego, EstiloVisual estilo) : base(juego, estilo)
        {
        }

        protected override bool Animada => true;

        public static Rectangle CampoLocal(Size cliente)
        {
            int ancho = Math.Max(480, cliente.Width - AnchoPanelLateral);
            int alto = Math.Max(360, cliente.Height - AltoReservado);
            return new Rectangle(0, MargenSuperior, ancho, alto - MargenSuperior);
        }

        protected override void Dibujar(Graphics g)
        {
            int ox = 30;
            int oy = 60;
            Rectangle campo = CampoLocal(ClientSize);
            int anchoCampo = campo.Width;
            int altoCampo = campo.Bottom;
            var areaCampo = new Rectangle(ox, oy, anchoCampo, altoCampo);

            Marco(g, new Rectangle(ox - 10, oy - 40, anchoCampo + 20, altoCampo + 80), Idiomas.T("genesis.titulo"), Rol.Acento);

            DibujarSueloCampo(g, areaCampo);

            Color acento = C(Rol.Acento);
            DibujarTilePixel(g, SpriteBase, ox + 20, oy + altoCampo / 2 - 42, 6, C(Rol.Superficie), acento, ControlPaint.Dark(acento, 0.3f), C(Rol.Aviso));
            Texto(g, "[E] BASE", estilo.Pequena, Rol.Aviso, ox + 22, oy + altoCampo / 2 + 34);

            var exp = juego.Exploracion;
            var dibujables = new List<(float ordenY, Action dibujar)>();

            foreach (var obs in exp.Obstaculos)
            {
                var r = obs;
                dibujables.Add((r.Bottom, () =>
                {
                    DibujarSombra(g, ox + r.X + r.Width / 2f, oy + r.Bottom - 6, r.Width * 0.8f, 18);
                    int escala = Math.Max(4, (int)(r.Width / 12));
                    Color terreno = C(Rol.MapaTerreno);
                    DibujarTilePixel(g, SpriteArbol, ox + (int)r.X, oy + (int)(r.Bottom - escala * 12), escala, terreno, ControlPaint.Light(terreno, 0.3f), C(Rol.ObjetoMaderaOscura), terreno);
                }
                ));
            }

            foreach (var s in exp.Slimes)
            {
                if (s.Derrotado) continue;
                var slime = s;
                dibujables.Add((slime.Y, () => DibujarSlime25D(g, ox + slime.X, oy + slime.Y, slime)));
            }

            dibujables.Add((exp.Y, () => DibujarCadete25D(g, ox + exp.X, oy + exp.Y, exp)));

            foreach (var item in dibujables.OrderBy(d => d.ordenY))
                item.dibujar();

            Texto(g, Idiomas.T("genesis.controles"), estilo.Pequena, Rol.TextoSuave, ox, oy + altoCampo + 12);

            DibujarInformacion(g, ox + anchoCampo + 30);
        }

        void DibujarSueloCampo(Graphics g, Rectangle area)
        {
            Color sueloColor = C(Rol.MapaSueloGenesis);
            Color detalle = ControlPaint.Light(sueloColor, 0.14f);
            using (var bSuelo = new SolidBrush(sueloColor))
            using (var bDetalle = new SolidBrush(detalle))
            {
                g.FillRectangle(bSuelo, area);
                for (int x = area.X + 24; x < area.Right - 24; x += 64)
                    for (int y = area.Y + 24; y < area.Bottom - 24; y += 64)
                        g.FillRectangle(bDetalle, x, y, 5, 5);
            }
        }

        void DibujarSombra(Graphics g, float cx, float cy, float ancho, float alto)
        {
            using (var bSombra = new SolidBrush(Color.FromArgb(95, 10, 12, 18)))
                g.FillEllipse(bSombra, cx - ancho / 2f, cy - alto / 2f, ancho, alto);
        }

        void DibujarCadete25D(Graphics g, float x, float y, MotorExploracion exp)
        {
            float factorSombra = Math.Max(0.55f, 1f - exp.Z / 120f);
            DibujarSombra(g, x, y + 6, 36 * factorSombra, 14 * factorSombra);

            float drawY = y - 42 - exp.Z;
            int paso = exp.Caminando ? (exp.FrameCaminar % 2 == 0 ? 2 : -2) : 0;
            bool poseAccion = exp.TicksAtaque > 0 || exp.TicksDefensa > 0;

            if (exp.TicksInvulnerable > 0 && (exp.TicksInvulnerable / 3) % 2 == 0) return;

            DibujarCadete(g, x - 22, drawY, 0.65f, ColorJugador, paso, poseAccion, juego.TipoPersonaje);

            if (exp.TicksAtaque > 0)
            {
                float alcance = 44f;
                float ax = x + (exp.Direccion == Direccion2D.Izquierda ? -alcance : exp.Direccion == Direccion2D.Derecha ? alcance : 0);
                float ay = (y - 20 - exp.Z) + (exp.Direccion == Direccion2D.Arriba ? -alcance : exp.Direccion == Direccion2D.Abajo ? alcance : 0);
                using (var penCorte = new Pen(C(Rol.Aviso), 4))
                    g.DrawArc(penCorte, ax - 22, ay - 22, 44, 44, 0, 220);
            }

            if (exp.TicksDefensa > 0)
            {
                using (var penEscudo = new Pen(C(Rol.Acento), 3))
                    g.DrawEllipse(penEscudo, x - 28, y - 48 - exp.Z, 56, 56);
            }
        }

        void DibujarSlime25D(Graphics g, float x, float y, SlimeMapa s)
        {
            DibujarSombra(g, x, y + 4, s.EsJefe ? 54 : 34, s.EsJefe ? 18 : 12);

            int px = s.EsJefe ? 5 : 3;
            int tam = 12 * px;
            float drawY = y - tam + 6 - s.Z;

            Color baseColor = s.TicksGolpe > 0
                ? Color.White
                : (s.EsJefe ? C(Rol.Peligro) : C(Rol.Exito));

            DibujarTilePixel(g, SpriteMiniEnemigo, (int)(x - tam / 2f), (int)drawY, px, baseColor, ControlPaint.Light(baseColor, 0.35f), ControlPaint.Dark(baseColor, 0.35f), C(Rol.EnemigoOjo));

            if (s.Vida < s.VidaMax || s.EsJefe)
            {
                int bw = s.EsJefe ? 56 : 36;
                int bx = (int)(x - bw / 2f);
                int by = (int)(drawY - 10);
                using (var bFondo = new SolidBrush(C(Rol.Superficie))) g.FillRectangle(bFondo, bx, by, bw, 5);
                using (var bVida = new SolidBrush(s.EsJefe ? C(Rol.Aviso) : C(Rol.Peligro)))
                    g.FillRectangle(bVida, bx, by, (int)((s.Vida / (float)s.VidaMax) * bw), 5);
            }
        }

        void DibujarInformacion(Graphics g, int x)
        {
            Cadete cadete = juego.Cadete;
            int ancho = ClientSize.Width - x - 30;
            int vivos = juego.Exploracion.Slimes.Count(s => !s.Derrotado);
            bool hayJefe = juego.Exploracion.Slimes.Any(s => !s.Derrotado && s.EsJefe);

            var info = new Rectangle(x, 20, ancho, 310);
            Marco(g, info, Idiomas.T("genesis.info_titulo"), Rol.Aviso);
            Texto(g, Idiomas.T("genesis.enemigos") + ": " + vivos, estilo.Normal, Rol.Texto, info.X + 14, info.Y + 46);
            Texto(g, Idiomas.T("genesis.jefe_zona") + ": " + (hayJefe ? Idiomas.T("genesis.peligro_alto") : Idiomas.T("genesis.despejado")), estilo.Normal, hayJefe ? Rol.Peligro : Rol.Exito, info.X + 14, info.Y + 78);
            Texto(g, Idiomas.T("genesis.botiquines") + ": " + cadete.Recursos, estilo.Normal, Rol.Texto, info.X + 14, info.Y + 110);

            Texto(g, "◆ " + Idiomas.T("genesis.leyenda_base"), estilo.Pequena, Rol.Acento, info.X + 14, info.Y + 158);
            Texto(g, "☠ " + Idiomas.T("genesis.leyenda_slime"), estilo.Pequena, Rol.Exito, info.X + 14, info.Y + 184);
            Texto(g, "⚠ " + Idiomas.T("genesis.leyenda_jefe"), estilo.Pequena, Rol.Peligro, info.X + 14, info.Y + 210);
            Texto(g, "♣ " + Idiomas.T("genesis.leyenda_obstaculo"), estilo.Pequena, Rol.MapaTerreno, info.X + 14, info.Y + 236);

            var estado = new Rectangle(x, 350, ancho, 240);
            Marco(g, estado, Idiomas.T("genesis.cadete_titulo"), Rol.Aviso);
            Barra(g, estado.X + 14, estado.Y + 48, estado.Width - 28, 24, cadete.Vida, Rol.Peligro, Idiomas.T("stat.vida"));
            Barra(g, estado.X + 14, estado.Y + 84, estado.Width - 28, 24, cadete.Poder, Rol.Aviso, Idiomas.T("genesis.poder"));
            Texto(g, Idiomas.T("genesis.clase") + ": " + juego.TipoPersonaje, estilo.Pequena, Rol.Texto, estado.X + 14, estado.Y + 126);
            Mision mision = juego.MisionActual;
            Texto(g, Idiomas.T("genesis.mision") + ":", estilo.Pequena, Rol.TextoSuave, estado.X + 14, estado.Y + 152);
            TextoCaja(g, mision != null ? mision.Descripcion : Idiomas.T("genesis.misiones_completas"), estilo.Pequena, Rol.Texto, new RectangleF(estado.X + 14, estado.Y + 172, estado.Width - 28, 55));
        }

        void DibujarTilePixel(Graphics g, string[] sprite, int x, int y, int px, Color principal, Color luz, Color oscuro, Color detalle)
        {
            using (var bPrincipal = new SolidBrush(principal))
            using (var bLuz = new SolidBrush(luz))
            using (var bOscuro = new SolidBrush(oscuro))
            using (var bDetalle = new SolidBrush(detalle))
            {
                for (int fila = 0; fila < sprite.Length; fila++)
                {
                    string linea = sprite[fila];
                    for (int col = 0; col < linea.Length; col++)
                    {
                        char c = linea[col];
                        if (c == '.') continue;

                        Brush brocha;
                        switch (c)
                        {
                            case 'L':
                            case 'A': brocha = bLuz; break;
                            case 'B':
                            case 'S':
                            case 'T': brocha = bOscuro; break;
                            case 'P':
                            case 'O':
                            case 'W': brocha = bDetalle; break;
                            default: brocha = bPrincipal; break;
                        }
                        g.FillRectangle(brocha, x + col * px, y + fila * px, px, px);
                    }
                }
            }
        }
    }
}