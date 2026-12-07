using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace WinForms
{
    public sealed class EstiloVisual : Component
    {
        public const int MaxSprites = 512;
        const int MaxBrochas = 256;
        const int MaxCapas = 24;

        public Tema Tema { get; private set; }
        public Font Gigante { get; }
        public Font Titulo { get; }
        public Font Grande { get; }
        public Font Normal { get; }
        public Font Negrita { get; }
        public Font Pequena { get; }

        public event EventHandler TemaCambiado;

        readonly Dictionary<string, Bitmap> sprites = new Dictionary<string, Bitmap>(MaxSprites);
        readonly Dictionary<int, SolidBrush> brochas = new Dictionary<int, SolidBrush>();
        readonly Dictionary<string, Bitmap> capas = new Dictionary<string, Bitmap>();
        readonly Dictionary<int, ImageAttributes> atributosAlfa = new Dictionary<int, ImageAttributes>();

        public EstiloVisual(Tema tema)
        {
            Tema = tema;
            Gigante = new Font("Consolas", 64, FontStyle.Bold);
            Titulo = new Font("Consolas", 26, FontStyle.Bold);
            Grande = new Font("Consolas", 16, FontStyle.Bold);
            Normal = new Font("Consolas", 12);
            Negrita = new Font("Consolas", 12, FontStyle.Bold);
            Pequena = new Font("Consolas", 10);
        }

        public void AplicarTema(Tema tema)
        {
            if (tema == null || tema == Tema) return;
            Tema = tema;
            VaciarCaches();
            TemaCambiado?.Invoke(this, EventArgs.Empty);
        }

        public SolidBrush Brocha(Color color)
        {
            int clave = color.ToArgb();
            SolidBrush brocha;
            if (brochas.TryGetValue(clave, out brocha)) return brocha;

            if (brochas.Count >= MaxBrochas) brochas.Clear();
            brocha = new SolidBrush(color);
            brochas[clave] = brocha;
            return brocha;
        }

        public SolidBrush Brocha(Rol rol)
        {
            return Brocha(Tema[rol]);
        }

        void VaciarBrochas()
        {
            foreach (var b in brochas.Values) b.Dispose();
            brochas.Clear();
        }

        public Bitmap ObtenerSprite(string clave, Func<Bitmap> fabrica)
        {
            Bitmap bmp;
            if (sprites.TryGetValue(clave, out bmp)) return bmp;

            if (sprites.Count >= MaxSprites) VaciarSprites();
            bmp = fabrica();
            sprites[clave] = bmp;
            return bmp;
        }

        public bool TryObtenerSprite(string clave, out Bitmap bmp)
        {
            return sprites.TryGetValue(clave, out bmp);
        }

        public Bitmap GuardarSprite(string clave, Bitmap bmp)
        {
            if (sprites.Count >= MaxSprites) VaciarSprites();
            sprites[clave] = bmp;
            return bmp;
        }

        public void DibujarSprite(Graphics g, string clave, Func<Bitmap> fabrica, int x, int y, int alfa = 255)
        {
            DibujarBitmap(g, ObtenerSprite(clave, fabrica), x, y, alfa);
        }

        public void DibujarBitmap(Graphics g, Bitmap bmp, int x, int y, int alfa = 255)
        {
            alfa = Math.Max(0, Math.Min(255, alfa));
            if (alfa == 0) return;
            if (alfa == 255)
            {
                g.DrawImageUnscaled(bmp, x, y);
                return;
            }

            int nivel = alfa & ~15;
            ImageAttributes atributos;
            if (!atributosAlfa.TryGetValue(nivel, out atributos))
            {
                var matriz = new ColorMatrix(new float[][]
                {
                    new float[] { 1, 0, 0, 0, 0 },
                    new float[] { 0, 1, 0, 0, 0 },
                    new float[] { 0, 0, 1, 0, 0 },
                    new float[] { 0, 0, 0, nivel / 255f, 0 },
                    new float[] { 0, 0, 0, 0, 1 }
                });
                atributos = new ImageAttributes();
                atributos.SetColorMatrix(matriz, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                atributosAlfa[nivel] = atributos;
            }

            g.DrawImage(bmp, new Rectangle(x, y, bmp.Width, bmp.Height), 0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel, atributos);
        }

        void VaciarSprites()
        {
            foreach (var b in sprites.Values) b.Dispose();
            sprites.Clear();
        }

        public Bitmap ObtenerCapa(string clave, Size tamano, Action<Graphics, Size> pintar)
        {
            if (tamano.Width <= 0 || tamano.Height <= 0) tamano = new Size(1, 1);
            string llave = clave + "|" + tamano.Width + "x" + tamano.Height;

            Bitmap bmp;
            if (capas.TryGetValue(llave, out bmp)) return bmp;

            if (capas.Count >= MaxCapas) VaciarCapas();

            bmp = new Bitmap(tamano.Width, tamano.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                pintar(g, tamano);
            }
            capas[llave] = bmp;
            return bmp;
        }

        public void DibujarCapaParallax(Graphics g, Bitmap capa, Rectangle vista, float desplazamientoX, float desplazamientoY)
        {
            int ancho = capa.Width;
            int alto = capa.Height;
            if (ancho <= 0 || alto <= 0) return;

            int dx = -(int)Math.Round(desplazamientoX) % ancho;
            if (dx > 0) dx -= ancho;

            int maxY = Math.Max(0, alto - vista.Height);
            int dy = -Math.Max(0, Math.Min(maxY, (int)Math.Round(desplazamientoY)));

            var anterior = g.Clip;
            g.SetClip(vista, CombineMode.Intersect);
            for (int x = dx; x < vista.Width; x += ancho)
                g.DrawImageUnscaled(capa, vista.X + x, vista.Y + dy);
            g.Clip = anterior;
        }

        public void VaciarCaches()
        {
            VaciarSprites();
            VaciarCapas();
            VaciarBrochas();
        }

        void VaciarCapas()
        {
            foreach (var b in capas.Values) b.Dispose();
            capas.Clear();
        }

        public void DibujarCajaPixel(Graphics g, Rectangle rect, Color fondo, Color bordePrincipal, Color bordeSecundario, int escala = 3)
        {
            if (rect.Width <= escala * 4 || rect.Height <= escala * 4) return;

            g.FillRectangle(Brocha(Color.FromArgb(140, 0, 0, 0)), rect.X + escala * 2, rect.Y + escala * 2, rect.Width, rect.Height);
            g.FillRectangle(Brocha(fondo), rect.X + escala, rect.Y + escala, rect.Width - escala * 2, rect.Height - escala * 2);

            Brush ext = Brocha(bordePrincipal);
            g.FillRectangle(ext, rect.X + escala, rect.Y, rect.Width - escala * 2, escala);
            g.FillRectangle(ext, rect.X + escala, rect.Bottom - escala, rect.Width - escala * 2, escala);
            g.FillRectangle(ext, rect.X, rect.Y + escala, escala, rect.Height - escala * 2);
            g.FillRectangle(ext, rect.Right - escala, rect.Y + escala, escala, rect.Height - escala * 2);

            Brush interior = Brocha(bordeSecundario);
            g.FillRectangle(interior, rect.X + escala * 2, rect.Y + escala, rect.Width - escala * 4, escala);
            g.FillRectangle(interior, rect.X + escala * 2, rect.Bottom - escala * 2, rect.Width - escala * 4, escala);
            g.FillRectangle(interior, rect.X + escala, rect.Y + escala * 2, escala, rect.Height - escala * 4);
            g.FillRectangle(interior, rect.Right - escala * 2, rect.Y + escala * 2, escala, rect.Height - escala * 4);

            g.FillRectangle(interior, rect.X + escala, rect.Y + escala, escala, escala);
            g.FillRectangle(interior, rect.Right - escala * 2, rect.Y + escala, escala, escala);
            g.FillRectangle(interior, rect.X + escala, rect.Bottom - escala * 2, escala, escala);
            g.FillRectangle(interior, rect.Right - escala * 2, rect.Bottom - escala * 2, escala, escala);
        }

        /// <summary>
        /// Barra estilo Slatework UI: marco biselado limpio sin rayas internas para máxima legibilidad,
        /// con brillo superior y remaches laterales dorados.
        /// </summary>
        public void DibujarBarraPixel(Graphics g, Rectangle rect, int actual, int maximo, Color colorLleno, Color colorVacio, Color borde)
        {
            if (maximo <= 0) maximo = 1;
            float porcentaje = Math.Max(0f, Math.Min(1f, (float)actual / maximo));

            Brush bMarcoOscuro = Brocha(Color.FromArgb(18, 20, 28));
            Brush bBorde = Brocha(borde);

            // Sombra dura + marco oscuro exterior
            g.FillRectangle(bMarcoOscuro, rect.X + 2, rect.Y + 2, rect.Width, rect.Height);
            g.FillRectangle(bMarcoOscuro, rect);

            // Borde biselado
            g.FillRectangle(bBorde, rect.X + 2, rect.Y + 2, Math.Max(0, rect.Width - 4), Math.Max(0, rect.Height - 4));

            // Interior hueco
            Rectangle interior = new Rectangle(rect.X + 4, rect.Y + 4, Math.Max(0, rect.Width - 8), Math.Max(0, rect.Height - 8));
            g.FillRectangle(Brocha(colorVacio), interior);
            g.FillRectangle(Brocha(Color.FromArgb(90, 0, 0, 0)), interior.X, interior.Y, interior.Width, 2);

            // Relleno sólido con brillo superior y borde de corte brillante
            int anchoLleno = (int)(interior.Width * porcentaje);
            if (anchoLleno > 0)
            {
                g.FillRectangle(Brocha(colorLleno), interior.X, interior.Y, anchoLleno, interior.Height);
                g.FillRectangle(Brocha(Color.FromArgb(115, 255, 255, 255)), interior.X, interior.Y, anchoLleno, Math.Max(2, interior.Height / 3));
                g.FillRectangle(Brocha(Color.FromArgb(70, 0, 0, 0)), interior.X, interior.Bottom - 2, anchoLleno, 2);
                if (anchoLleno < interior.Width - 2)
                    g.FillRectangle(Brocha(Color.White), interior.X + anchoLleno - 2, interior.Y, 2, interior.Height);
            }
        }
        public static Bitmap CrearSprite(string[] filas, Dictionary<char, Color> paleta, int escala = 3)
        {
            int alto = filas.Length;
            int ancho = filas[0].Length;
            var bmp = new Bitmap(ancho * escala, alto * escala, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.Clear(Color.Transparent);
                var brochasLocales = new Dictionary<char, SolidBrush>();
                try
                {
                    for (int y = 0; y < alto; y++)
                    {
                        string fila = filas[y];
                        for (int x = 0; x < fila.Length && x < ancho; x++)
                        {
                            char c = fila[x];
                            if (c == '.' || c == ' ') continue;
                            SolidBrush brocha;
                            if (!brochasLocales.TryGetValue(c, out brocha))
                            {
                                Color color;
                                if (!paleta.TryGetValue(c, out color)) continue;
                                brocha = new SolidBrush(color);
                                brochasLocales[c] = brocha;
                            }
                            g.FillRectangle(brocha, x * escala, y * escala, escala, escala);
                        }
                    }
                }
                finally
                {
                    foreach (var b in brochasLocales.Values) b.Dispose();
                }
            }
            return bmp;
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                TemaCambiado = null;
                VaciarCaches();
                foreach (var a in atributosAlfa.Values) a.Dispose();
                atributosAlfa.Clear();
                Gigante.Dispose();
                Titulo.Dispose();
                Grande.Dispose();
                Normal.Dispose();
                Negrita.Dispose();
                Pequena.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}