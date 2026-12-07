using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace WinForms
{
    public abstract class VistaJuego : Control
    {
        protected readonly Juego juego;
        protected readonly EstiloVisual estilo;
        bool animabaAntes;
        bool teniaAviso;

        static readonly StringFormat FormatoCentro = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        // Iconos UI estilo Slatework (8x8)
        static readonly string[] IconoCorazon = new[]
        {
            ".RR..RR.",
            "RLLRRLLR",
            "RLRRRRRR",
            "RRRRRRRR",
            ".RRRRRR.",
            "..RRRR..",
            "...RR...",
            "........"
        };

        static readonly string[] IconoEnergia = new[]
        {
            "....CC..",
            "...CLL..",
            "..CLLC..",
            ".CLLCCC.",
            "...CCC..",
            "..CLL...",
            ".CC.....",
            "........"
        };

        // 1. FISICO: Guantes blancos de pelea en ambos puños (15x16)
        static readonly string[] SpriteFisicoNormal = new[]
        {
            "....OOOOOO.....",
            "...OHHHHHHO....",
            "..OHHHHHHHHO...",
            "..OHPPPPPPPO...",
            "..OHP.PP.PPO...",
            "..OHPPPPPPPO...",
            "...OPPPPPPO....",
            "..ORRRRRRRRO...",
            ".OWWRRRRRRWWO..",
            ".OWWRCCCCRWWO..",
            "..OORRRRRROO...",
            "...ORRRRRRO....",
            "...OLO..OLO....",
            "...OLO..OLO....",
            "...OBO..OBO....",
            "..OBBO..OBBO..."
        };

        static readonly string[] SpriteFisicoAtaque = new[]
        {
            ".....OOOOOO....",
            "....OHHHHHHO...",
            "...OHHHHHHHHO..",
            "...OHPPPPPPPO..",
            "...OHP.PP.PPO..",
            "...OHPPPPPPPO..",
            "....OPPPPPPO...",
            "...ORRRRRRRRO..",
            "..OPRRRRRRRROOO",
            "..OPRRCCCCROWWW",
            "...OORRRRRROOOO",
            "....ORRRRRRO...",
            "...OLO...OBO...",
            "..OBBO....OBBO.",
            "...............",
            "..............."
        };

        // 2. ARMAMENTO: Espada y escudo (15x16)
        static readonly string[] SpriteArmamentoNormal = new[]
        {
            "....OOOOOO.....",
            "...OHHHHHHO....",
            "..OHHHHHHHHO...",
            "..OHPPPPPPPO...",
            "..OHP.PP.PPO...",
            "..OHPPPPPPPO...",
            "...OPPPPPPO....",
            "..ORRRRRRRRO.O.",
            ".OPRRRRRRRRPOEO",
            ".OPRRCCCCRRPOEO",
            ".OPRROOOORROEO.",
            "..ORROEEEOO.O..",
            "...OLOEEEO.....",
            "...OLOEEEO.....",
            "...OBO.OBO.....",
            "..OBBO.OBBO...."
        };

        static readonly string[] SpriteArmamentoAtaque = new[]
        {
            ".....OOOOOO.....",
            "....OHHHHHHO....",
            "...OHHHHHHHHO...",
            "...OHPPPPPPPO...",
            "...OHP.PP.PPO...",
            "...OHPPPPPPPO...",
            "....OPPPPPPO....",
            "...ORRRRRRRRO...",
            "..OPRRRRRRRRPO..",
            "..OPRRCCCCRROOOO",
            "..OPRROOOORREEEE",
            "...ORROEEEO.OOOO",
            "....OLOEEEO.....",
            "...OLO.OBO......",
            "..OBBO..OBBO....",
            "................"
        };

        // 3. MANA: Báculo con gema verde/cian en la punta (16x16)
        static readonly string[] SpriteManaNormal = new[]
        {
            "....OOOOOO...O..",
            "...OHHHHHHO.OCO.",
            "..OHHHHHHHHOCCCO",
            "..OHPPPPPPPOOCO.",
            "..OHP.PP.PPO.O..",
            "..OHPPPPPPPO.M..",
            "...OPPPPPPO..M..",
            "..ORRRRRRRRO.M..",
            ".OWWRRRRRRWOOM..",
            ".OWWRCCCCRWOOM..",
            "..OORRRRRROO.M..",
            "...ORRRRRRO..M..",
            "...OLO..OLO..M..",
            "...OLO..OLO..M..",
            "...OBO..OBO..M..",
            "..OBBO..OBBO.O.."
        };

        // 4. HERRAMIENTAS: Ingeniero con mochila/gadget (15x16)
        static readonly string[] SpriteHerramientasNormal = new[]
        {
            "....OOOOOO.....",
            "...OHHHHHHO....",
            "..OHHHHHHHHO...",
            "..OHPPPPPPPO...",
            "..OHP.PP.PPO...",
            "..OHPPPPPPPO...",
            "...OPPPPPPO....",
            ".OOORRRRRRRO...",
            "OMMORRRRRRRPO..",
            "OMMORRCCCCRPO..",
            ".OOORRRRRRRO...",
            "...ORRRRRRO....",
            "...OLO..OLO....",
            "...OLO..OLO....",
            "...OBO..OBO....",
            "..OBBO..OBBO..."
        };

        // HERRAMIENTAS en acción: Visor táctico y pistola de energía apuntando a la derecha (16x16)
        static readonly string[] SpriteHerramientasDefensa = new[]
        {
            "....OOOOOO......",
            "...OHHHHHHO.....",
            "..OHHHHHHHHO....",
            "..OEEEEEEEEO....",
            "..OEWEEEEWEO....",
            "..OEEEEEEEEO....",
            "...OPPPPPPO.....",
            ".OOORRRRRRRO....",
            "OMMORRRRRRPPOOO.",
            "OMMORRCCCCRPCCCO",
            ".OOORRRRRRROOOO.",
            "...ORRRRRRO.OO..",
            "...OLO..OLO.....",
            "...OLO..OLO.....",
            "...OBO..OBO.....",
            "..OBBO..OBBO...."
        };

        protected VistaJuego(Juego juego, EstiloVisual estilo)
        {
            this.juego = juego;
            this.estilo = estilo;
            DoubleBuffered = true;
            ResizeRedraw = true;
            TabStop = false;
            Dock = DockStyle.Fill;
            Visible = false;
            SetStyle(ControlStyles.Selectable, false);
        }

        protected virtual bool Animada
        {
            get { return false; }
        }

        protected Color ColorJugador
        {
            get { return ColorClase(juego.Clase); }
        }

        public virtual void AlMostrar()
        {
            Invalidate();
        }

        public virtual void Avanzar()
        {
            bool anima = Animada || juego.EscenaActual != null;
            bool hayAviso = juego.AvisoTicks > 0;
            if (anima || animabaAntes || hayAviso || teniaAviso) Invalidate();
            animabaAntes = anima;
            teniaAviso = hayAviso;
        }

        protected abstract void Dibujar(Graphics g);

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

            g.Clear(C(Rol.Fondo));
            Dibujar(g);
            DibujarDialogo(g);
            DibujarEscena(g);
            DibujarAviso(g);
            base.OnPaint(e);
        }

        protected Color C(Rol rol)
        {
            return estilo.Tema[rol];
        }

        protected Color ColorClase(ClaseCadete clase)
        {
            switch (clase)
            {
                case ClaseCadete.Fisico: return C(Rol.ClaseFisico);
                case ClaseCadete.Armamento: return C(Rol.ClaseArmamento);
                case ClaseCadete.Mana: return C(Rol.ClaseMana);
                default: return C(Rol.ClaseHerramientas);
            }
        }

        protected Color ColorEfecto(EfectoEnemigo efecto)
        {
            switch (efecto)
            {
                case EfectoEnemigo.Veneno: return C(Rol.EnemigoVeneno);
                case EfectoEnemigo.Fuego: return C(Rol.EnemigoFuego);
                case EfectoEnemigo.Electricidad: return C(Rol.EnemigoElectricidad);
                case EfectoEnemigo.Roca: return C(Rol.EnemigoRoca);
                case EfectoEnemigo.Vapor: return C(Rol.EnemigoVapor);
                default: return C(Rol.EnemigoLiquido);
            }
        }

        // ------------------------------------------------------------------
        //  TEXTO Y PANELES
        // ------------------------------------------------------------------

        protected void Texto(Graphics g, string texto, Font fuente, Color color, float x, float y)
        {
            g.DrawString(texto, fuente, estilo.Brocha(color), x, y);
        }

        protected void Texto(Graphics g, string texto, Font fuente, Rol rol, float x, float y)
        {
            g.DrawString(texto, fuente, estilo.Brocha(rol), x, y);
        }

        protected void TextoContorno(Graphics g, string texto, Font fuente, Color color, float x, float y)
        {
            Brush bSombra = estilo.Brocha(Color.FromArgb(20, 22, 28));
            g.DrawString(texto, fuente, bSombra, x - 1, y);
            g.DrawString(texto, fuente, bSombra, x + 1, y);
            g.DrawString(texto, fuente, bSombra, x, y - 1);
            g.DrawString(texto, fuente, bSombra, x, y + 1);
            g.DrawString(texto, fuente, estilo.Brocha(color), x, y);
        }

        protected void TextoCentro(Graphics g, string texto, Font fuente, Color color, RectangleF area)
        {
            g.DrawString(texto, fuente, estilo.Brocha(color), area, FormatoCentro);
        }

        protected void TextoCentro(Graphics g, string texto, Font fuente, Rol rol, RectangleF area)
        {
            g.DrawString(texto, fuente, estilo.Brocha(rol), area, FormatoCentro);
        }

        protected void TextoCaja(Graphics g, string texto, Font fuente, Color color, RectangleF area)
        {
            g.DrawString(texto, fuente, estilo.Brocha(color), area);
        }
        protected void TextoCaja(Graphics g, string texto, Font fuente, Rol rol, RectangleF area)
        {
            g.DrawString(texto, fuente, estilo.Brocha(rol), area);
        }
        protected void Marco(Graphics g, Rectangle r, string titulo, Color borde)
        {
            estilo.DibujarCajaPixel(g, r, C(Rol.Superficie), borde, C(Rol.TextoSuave), 3);
            if (string.IsNullOrEmpty(titulo)) return;
            g.FillRectangle(estilo.Brocha(borde), r.X + 6, r.Y + 6, r.Width - 12, 26);
            TextoCentro(g, titulo, estilo.Negrita, Rol.TextoSobreAcento, new RectangleF(r.X + 6, r.Y + 6, r.Width - 12, 26));
        }
        protected void Marco(Graphics g, Rectangle r, string titulo, Rol borde)
        {
            Marco(g, r, titulo, C(borde));
        }
        /// 
        /// Barra estilo Slatework UI con icono lateral (corazón o cristal de poder) y texto nítido con contorno.
        /// 
        protected void Barra(Graphics g, int x, int y, int w, int h, int porcentaje, Color relleno, string etiqueta)
        {
            porcentaje = Math.Max(0, Math.Min(100, porcentaje));
            bool esVida = relleno == C(Rol.Peligro);
            int iconSize = 24;
            int iconY = y + (h - iconSize) / 2;
            if (esVida)
            {
                DibujarSpritePixel(g, "ui|corazon", IconoCorazon, () => new Dictionary<char, Color>
{
{ 'R', Color.FromArgb(225, 55, 65) },
{ 'L', Color.FromArgb(255, 165, 175) }
}, 3, x, iconY);
            }
            else
            {
                DibujarSpritePixel(g, "ui|energia|" + relleno.ToArgb(), IconoEnergia, () => new Dictionary<char, Color>
{
{ 'C', relleno },
{ 'L', Color.White }
}, 3, x, iconY);
            }
            int barX = x + iconSize + 6;
            int barW = Math.Max(20, w - iconSize - 6);
            var rect = new Rectangle(barX, y, barW, h);
            estilo.DibujarBarraPixel(g, rect, porcentaje, 100, relleno, C(Rol.SuperficieHueco), C(Rol.TextoSuave));
            string texto = etiqueta + " " + porcentaje + "%";
            TextoContorno(g, texto, estilo.Pequena, Color.White, barX + 8, y + (h - 14) / 2f);
        }
        protected void Barra(Graphics g, int x, int y, int w, int h, int porcentaje, Rol relleno, string etiqueta)
        {
            Barra(g, x, y, w, h, porcentaje, C(relleno), etiqueta);
        }
        // ------------------------------------------------------------------
        //  SPRITES Y CAPAS CACHEADAS
        // ------------------------------------------------------------------
        protected void DibujarSpritePixel(Graphics g, string clave, string[] filas, Func<Dictionary<char, Color>> paleta, int escala, float x, float y)
        {
            estilo.DibujarSprite(g, clave, () => EstiloVisual.CrearSprite(filas, paleta(), escala), (int)Math.Round(x), (int)Math.Round(y));
        }
        protected void DibujarCapaEstatica(Graphics g, string clave, Action<Graphics, Size> pintar)
        {
            g.DrawImageUnscaled(estilo.ObtenerCapa(clave, ClientSize, pintar), 0, 0);
        }
        static string[] ObtenerSpriteCadete(ClaseCadete clase, bool poseEspecial)
        {
            switch (clase)
            {
                case ClaseCadete.Fisico: return poseEspecial ? SpriteFisicoAtaque : SpriteFisicoNormal;
                case ClaseCadete.Armamento: return poseEspecial ? SpriteArmamentoAtaque : SpriteArmamentoNormal;
                case ClaseCadete.Mana: return SpriteManaNormal;
                default: return poseEspecial ? SpriteHerramientasDefensa : SpriteHerramientasNormal;
            }
        }
        Bitmap CrearFotogramaCadete(ClaseCadete clase, bool poseEspecial, int fotograma, int px, Color ropa)
        {
            string[] sprite = ObtenerSpriteCadete(clase, poseEspecial);
            Color contorno = Color.FromArgb(20, 18, 24);
            Color piel = C(Rol.CadetePiel);
            Color piernas = C(Rol.CadetePiernas);
            Color casco = ControlPaint.Dark(ropa, 0.25f);
            Color cinturon = C(Rol.Acento);
            Color botas = ControlPaint.Dark(piernas, 0.35f);
            Color acero = (clase == ClaseCadete.Herramientas && poseEspecial)
            ? Color.FromArgb(145, 130, 175)
            : Color.FromArgb(200, 215, 230);
            Color baston = Color.FromArgb(75, 50, 125);
            Color gemaMana = Color.FromArgb(65, 220, 175);
            var bmp = new Bitmap(16 * px, 17 * px + px, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.Clear(Color.Transparent);
                using (var bSombra = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
                    g.FillRectangle(bSombra, px * 3, 15 * px, px * 9, px * 2);
                int mitad = Math.Max(1, px / 2);
                for (int fila = 0; fila < sprite.Length; fila++)
                {
                    string linea = sprite[fila];
                    for (int col = 0; col < linea.Length; col++)
                    {
                        char c = linea[col];
                        if (c == '.') continue;
                        Color colorPixel;
                        switch (c)
                        {
                            case 'O': colorPixel = contorno; break;
                            case 'H': colorPixel = casco; break;
                            case 'P': colorPixel = piel; break;
                            case 'R': colorPixel = ropa; break;
                            case 'C': colorPixel = clase == ClaseCadete.Mana ? gemaMana : cinturon; break;
                            case 'L': colorPixel = piernas; break;
                            case 'B': colorPixel = botas; break;
                            case 'E': colorPixel = acero; break;
                            case 'W': colorPixel = Color.White; break;
                            case 'M': colorPixel = baston; break;
                            default: colorPixel = piel; break;
                        }
                        int offsetY = 0;
                        if (!poseEspecial && fotograma != 0 && (c == 'L' || c == 'B'))
                        {
                            bool izquierda = col < 7;
                            offsetY = (izquierda == (fotograma == 1)) ? -mitad : mitad;
                        }
                        g.FillRectangle(estilo.Brocha(colorPixel), col * px, fila * px + offsetY, px, px);
                    }
                }
            }
            return bmp;
        }
        string ClaveCadete(ClaseCadete clase, bool poseEspecial, int fotograma, int px, Color ropa)
        {
            return "cadete|" + (int)clase + "|" + (poseEspecial ? 1 : 0) + "|" + fotograma + "|" + px + "|" + ropa.ToArgb();
        }
        protected void DibujarCadete(Graphics g, float x, float y, float escala, Color ropa, int vaiven, bool poseEspecial = false, ClaseCadete? claseOverride = null)
        {
            ClaseCadete clase = claseOverride ?? juego.Clase;
            int px = Math.Max(2, (int)Math.Round(4 * escala));
            int fotograma = vaiven == 0 ? 0 : (vaiven > 0 ? 1 : 2);
            int destinoX = (int)Math.Round(x + 20 * escala - 7 * px);
            int destinoY = (int)Math.Round(y + vaiven);
            estilo.DibujarSprite(g, ClaveCadete(clase, poseEspecial, fotograma, px, ropa),
            () => CrearFotogramaCadete(clase, poseEspecial, fotograma, px, ropa), destinoX, destinoY);
        }
        protected void DibujarCadeteEstela(Graphics g, float x, float y, float escala, Color ropa, ClaseCadete? claseOverride, int alfa)
        {
            ClaseCadete clase = claseOverride ?? juego.Clase;
            int px = Math.Max(2, (int)Math.Round(4 * escala));
            int destinoX = (int)Math.Round(x + 20 * escala - 7 * px);
            int destinoY = (int)Math.Round(y);
            estilo.DibujarSprite(g, ClaveCadete(clase, true, 0, px, ropa),
            () => CrearFotogramaCadete(clase, true, 0, px, ropa), destinoX, destinoY, alfa);
        }
        protected void DibujarProyectilHerramienta(Graphics g, float x, float y, int tamano = 8)
        {
            Color colorNucleo = Color.White;
            Color colorBorde = C(Rol.EnemigoElectricidad);
            int px = (int)Math.Round(x);
            int py = (int)Math.Round(y);
            g.FillRectangle(estilo.Brocha(colorBorde), px - 2, py, tamano + 4, tamano);
            g.FillRectangle(estilo.Brocha(colorBorde), px, py - 2, tamano, tamano + 4);
            g.FillRectangle(estilo.Brocha(colorNucleo), px, py, tamano, tamano);
        }
        // ------------------------------------------------------------------
        //  SUPERPOSICIONES COMUNES (ESTILO SLATEWORK)
        // ------------------------------------------------------------------
        void DibujarDialogo(Graphics g)
        {
            Dialogo dialogo = juego.Dialogo;
            if (dialogo == null) return;
            g.FillRectangle(estilo.Brocha(Rol.Velo), ClientRectangle);
            var r = new Rectangle(ClientSize.Width / 2 - 200, ClientSize.Height / 2 - 100, 400, 200);
            Marco(g, r, dialogo.Titulo, Rol.Acento);
            TextoCentro(g, dialogo.Pregunta, estilo.Normal, Rol.Texto, new RectangleF(r.X + 10, r.Y + 45, r.Width - 20, 45));
            TextoCentro(g, "[E] Sí", estilo.Negrita, Rol.Exito, new RectangleF(r.X, r.Y + 105, r.Width, 30));
            TextoCentro(g, "[X] No", estilo.Negrita, Rol.Peligro, new RectangleF(r.X, r.Y + 140, r.Width, 30));
        }
        void DibujarEscena(Graphics g)
        {
            Escena escena = juego.EscenaActual;
            if (escena == null || escena.Terminada) return;
            LineaEscena linea = escena.Actual;
            g.FillRectangle(estilo.Brocha(Color.FromArgb(175, 8, 10, 18)), ClientRectangle);
            bool habla = linea.ClaveOrador == Historia.OradorIris;
            Color colorOrador = habla ? C(Rol.Peligro) : C(Rol.Aviso);
            var caja = new Rectangle(60, ClientSize.Height - 210, ClientSize.Width - 120, 170);
            estilo.DibujarCajaPixel(g, caja, C(Rol.Superficie), C(Rol.TextoSuave), C(Rol.Acento), 3);
            // Pestaña superior con el nombre del orador (estilo Slatework "Mira")
            string orador = Idiomas.T(linea.ClaveOrador);
            int anchoTab = Math.Max(140, orador.Length * 13 + 36);
            var tab = new Rectangle(caja.X + 18, caja.Y - 22, anchoTab, 32);
            estilo.DibujarCajaPixel(g, tab, colorOrador, ControlPaint.Dark(colorOrador, 0.3f), Color.White, 2);
            TextoCentro(g, orador, estilo.Negrita, Color.White, tab);
            string texto = Idiomas.T(linea.ClaveTexto);
            int visibles = Math.Max(0, Math.Min(texto.Length, (juego.Tick - escena.TickLinea) * Escena.CaracteresPorTick));
            TextoCaja(g, texto.Substring(0, visibles), estilo.Normal, Rol.Texto, new RectangleF(caja.X + 24, caja.Y + 26, caja.Width - 48, caja.Height - 64));
            if (visibles >= texto.Length)
            {
                int parpadeo = (juego.Tick / 8) % 2 == 0 ? 0 : 3;
                Texto(g, Idiomas.T("escena.continuar") + " ▼", estilo.Pequena, Rol.Aviso, caja.X + 24, caja.Bottom - 32 + parpadeo);
            }
            Texto(g, (escena.Indice + 1) + "/" + escena.Total, estilo.Pequena, Rol.TextoSuave, caja.Right - 70, caja.Bottom - 32);
        }
        void DibujarAviso(Graphics g)
        {
            if (juego.AvisoTicks <= 0 || juego.Aviso.Length == 0) return;
            var r = new Rectangle(80, ClientSize.Height - 54, ClientSize.Width - 160, 38);
            estilo.DibujarCajaPixel(g, r, C(Rol.AvisoFondo), C(Rol.Aviso), C(Rol.TextoSuave), 2);
            TextoCentro(g, juego.Aviso, estilo.Normal, Rol.Aviso, r);
        }
    }
}