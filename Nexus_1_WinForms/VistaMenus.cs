using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinForms
{
    public sealed class VistaMenus : VistaJuego
    {
        Pantalla modo = Pantalla.Titulo;
        int glitchPaso;
        bool glitchEnCurso;
        bool glitchPendiente;
        int secuenciaGlitchId;

        // Nuevos estados para mejoras visuales y de interacción
        bool confirmarSalida;
        Rectangle cajaLogoGlobal;
        readonly Rectangle[] cajasTitulo = new Rectangle[3];
        readonly Rectangle[] cajasSeleccionClase = new Rectangle[5];
        readonly Rectangle[] cajasMenuOperaciones = new Rectangle[4];

        readonly Action<Graphics, Size> pintarFondoBase;
        readonly Action<Graphics, Size> pintarPuntos;

        const int PasoCuadricula = 48;

        /// <summary>
        /// Sustituye al antiguo SendKeys: la vista pide a Form1 que procese esta tecla
        /// (clic sobre una opcion = pulsar ENTER sobre ella).
        /// </summary>
        public event Action<Keys> TeclaSimulada;

        static readonly int[][] StatsClases =
        {
            new[] { 85, 90, 80, 75 }, // FISICO: Vida, Ataque, Defensa, Velocidad
            new[] { 75, 95, 65, 80 }, // ARMAMENTO
            new[] { 65, 90, 60, 95 }, // MANA
            new[] { 80, 70, 95, 75 }  // HERRAMIENTAS
        };

        static readonly string[] LogoNexPixel = new[]
        {
            "NN...N.EEEEE.X...X.U...U..SSSS",
            "NNN..N.E......X.X..U...U.S....",
            "N.N..N.EEEE....X...U...U..SSS.",
            "N..NNN.E......X.X..U...U.....S",
            "N...NN.EEEEE.X...X..UUU..SSSS."
        };

        static readonly string[] SpriteEmblemaNexus = new[]
        {
            "....AAAA....",
            "..AALLLLAA..",
            ".ALCCCCCCLA.",
            "ALCCPPPPCCLA",
            "ACCPWWWWPCCA",
            "ACCPWWWWPCCA",
            "ACCPWWWWPCCA",
            "ACCPWWWWPCCA",
            "ALCCPPPPCCLA",
            ".ALCCCCCCLA.",
            "..AALLLLAA..",
            "....AAAA...."
        };

        sealed class Nota
        {
            public readonly int Frecuencia;
            public readonly int Duracion;
            public readonly int Pausa;

            public Nota(int frecuencia, int duracion, int pausa)
            {
                Frecuencia = frecuencia;
                Duracion = duracion;
                Pausa = pausa;
            }
        }

        static readonly Nota[][] SecuenciaGlitch =
        {
            new[] { new Nota(587, 100, 30), new Nota(587, 100, 30) },
            new[] { new Nota(1174, 150, 50) },
            new[] { new Nota(880, 200, 50) },
            new[] { new Nota(830, 150, 30), new Nota(784, 150, 30), new Nota(698, 300, 0) }
        };

        public VistaMenus(Juego juego, EstiloVisual estilo) : base(juego, estilo)
        {
            pintarFondoBase = PintarFondoBase;
            pintarPuntos = PintarPuntos;
        }

        public new Pantalla Modo
        {
            get { return modo; }
            set
            {
                modo = value;
                confirmarSalida = false;
                Invalidate();
            }
        }

        public override void AlMostrar()
        {
            if (modo == Pantalla.Titulo) IniciarGlitch();
            base.AlMostrar();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!glitchPendiente) return;

            glitchPendiente = false;
            int id = secuenciaGlitchId;
            BeginInvoke(new Action(() => EjecutarGlitchAsync(id)));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) secuenciaGlitchId++;
            base.Dispose(disposing);
        }

        void IniciarGlitch()
        {
            secuenciaGlitchId++;
            glitchPaso = 1;
            glitchEnCurso = true;
            confirmarSalida = false;

            if (!IsHandleCreated)
            {
                glitchPendiente = true;
                return;
            }
            EjecutarGlitchAsync(secuenciaGlitchId);
        }

        bool GlitchVigente(int id)
        {
            return id == secuenciaGlitchId && modo == Pantalla.Titulo && !IsDisposed;
        }

        async void EjecutarGlitchAsync(int id)
        {
            for (int i = 0; i < SecuenciaGlitch.Length; i++)
            {
                glitchPaso = i + 1;
                glitchEnCurso = glitchPaso < SecuenciaGlitch.Length;
                Invalidate();
                Update();

                foreach (Nota nota in SecuenciaGlitch[i])
                {
                    await ReproducirBeep(nota.Frecuencia, nota.Duracion);
                    await Task.Delay(nota.Pausa);
                    if (!GlitchVigente(id)) return;
                }
            }
        }

        static Task ReproducirBeep(int frecuencia, int duracion)
        {
            return Task.Run(() =>
            {
                try { Console.Beep(frecuencia, duracion); }
                catch (Exception) { }
            });
        }

        protected override bool Animada
        {
            get
            {
                if (modo == Pantalla.Titulo || modo == Pantalla.Registro || modo == Pantalla.Seleccion || modo == Pantalla.Menu) return true;
                return modo == Pantalla.Manual && juego.ManualSub == 2 && LineasVisibles() < Juego.Archivos.Length;
            }
        }

        int LineasVisibles()
        {
            int transcurridas = (juego.Tick - juego.ArchivoTick) / Juego.TicksPorLineaArchivo;
            return Math.Min(Juego.Archivos.Length, transcurridas + 1);
        }

        #region Interacción con Mouse y Teclado

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (modo == Pantalla.Titulo && !glitchEnCurso && !confirmarSalida)
            {
                for (int i = 0; i < cajasTitulo.Length; i++)
                {
                    if (cajasTitulo[i].Contains(Local(e.Location)) && juego.SeleccionTitulo != i)
                    {
                        juego.SeleccionTitulo = i;
                        Invalidate();
                        return;
                    }
                }
            }
            else if (modo == Pantalla.Seleccion)
            {
                for (int i = 0; i < cajasSeleccionClase.Length; i++)
                {
                    if (cajasSeleccionClase[i].Contains(Local(e.Location)) && juego.SeleccionClase != i)
                    {
                        juego.SeleccionClase = i;
                        Invalidate();
                        return;
                    }
                }
            }
            else if (modo == Pantalla.Menu)
            {
                for (int i = 0; i < cajasMenuOperaciones.Length; i++)
                {
                    if (cajasMenuOperaciones[i].Contains(Local(e.Location)) && juego.SeleccionMenu != i)
                    {
                        juego.SeleccionMenu = i;
                        Invalidate();
                        return;
                    }
                }
            }
        }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;

            if (modo == Pantalla.Titulo && !glitchEnCurso)
            {
                if (confirmarSalida)
                {
                    Application.Exit();
                    return;
                }

                // Clic en el banner superior vuelve a reproducir la animación glitch
                if (cajaLogoGlobal.Contains(Local(e.Location)))
                {
                    IniciarGlitch();
                    return;
                }

                for (int i = 0; i < cajasTitulo.Length; i++)
                {
                    if (cajasTitulo[i].Contains(Local(e.Location)))
                    {
                        juego.SeleccionTitulo = i;
                        EjecutarOpcionTitulo(i);
                        return;
                    }
                }
            }
            else if (modo == Pantalla.Seleccion)
            {
                for (int i = 0; i < cajasSeleccionClase.Length; i++)
                {
                    if (cajasSeleccionClase[i].Contains(Local(e.Location)))
                    {
                        juego.SeleccionClase = i;
                        // Pide a Form1 confirmar la seleccion como si se pulsara Enter
                        TeclaSimulada?.Invoke(Keys.Enter);
                        return;
                    }
                }
            }
            else if (modo == Pantalla.Menu)
            {
                for (int i = 0; i < cajasMenuOperaciones.Length; i++)
                {
                    if (cajasMenuOperaciones[i].Contains(Local(e.Location)))
                    {
                        juego.SeleccionMenu = i;
                        TeclaSimulada?.Invoke(Keys.Enter);
                        return;
                    }
                }
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (modo == Pantalla.Titulo && !glitchEnCurso)
            {
                if (confirmarSalida)
                {
                    if (keyData == Keys.Enter || keyData == Keys.E || keyData == Keys.S)
                    {
                        Application.Exit();
                        return true;
                    }
                    if (keyData == Keys.Escape || keyData == Keys.X || keyData == Keys.N)
                    {
                        confirmarSalida = false;
                        Invalidate();
                        return true;
                    }
                    return true;
                }

                // Intercepta Salir para mostrar confirmación antes de cerrar
                if (keyData == Keys.Enter && juego.SeleccionTitulo == 2)
                {
                    confirmarSalida = true;
                    Invalidate();
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        void EjecutarOpcionTitulo(int opcion)
        {
            if (opcion == 2)
            {
                confirmarSalida = true;
                Invalidate();
            }
            else
            {
                // Delega la accion al manejador de teclado de Form1
                TeclaSimulada?.Invoke(Keys.Enter);
            }
        }

        #endregion

        /// <summary>Tamaño de diseño de las pantallas de menú; se centra dentro de la ventana, sea cual sea su tamaño.</summary>
        static readonly Size AreaMenu = new Size(960, 640);

        Point OrigenMenu
        {
            get
            {
                return new Point(Math.Max(0, (ClientSize.Width - AreaMenu.Width) / 2),
                                 Math.Max(0, (ClientSize.Height - AreaMenu.Height) / 2));
            }
        }

        /// <summary>Convierte una posición del mouse (ventana) a coordenadas del área de menú.</summary>
        Point Local(Point p)
        {
            Point o = OrigenMenu;
            return new Point(p.X - o.X, p.Y - o.Y);
        }

        protected override void Dibujar(Graphics g)
        {
            DibujarFondoRetro(g);

            Point origen = OrigenMenu;
            g.TranslateTransform(origen.X, origen.Y);
            DibujarPantalla(g);
            g.ResetTransform();
        }

        void DibujarPantalla(Graphics g)
        {
            switch (modo)
            {
                case Pantalla.Titulo: DibujarTitulo(g); break;
                case Pantalla.Registro: DibujarRegistro(g); break;
                case Pantalla.Seleccion: DibujarSeleccion(g); break;
                case Pantalla.Menu: DibujarMenu(g); break;
                case Pantalla.Capacidades: DibujarCapacidades(g); break;
                case Pantalla.Manual: DibujarManual(g); break;
                case Pantalla.Nexo: DibujarNexo(g); break;
                case Pantalla.Terminal: DibujarTerminal(g); break;
                case Pantalla.DetalleMision: DibujarDetalleMision(g); break;
                case Pantalla.Fin: DibujarFin(g); break;
            }
        }
        void DibujarFondoRetro(Graphics g)
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;

            // Degradado + lineas de escaneo: una sola capa pre-renderizada.
            DibujarCapaEstatica(g, "menus_fondo", pintarFondoBase);

            // Cuadricula de puntos: tambien pre-renderizada; en el titulo solo se desplaza.
            int offset = modo == Pantalla.Titulo ? (juego.Tick / 3) % PasoCuadricula : 0;
            Bitmap puntos = estilo.ObtenerCapa("menus_puntos", new Size(ClientSize.Width + PasoCuadricula, ClientSize.Height + PasoCuadricula), pintarPuntos);
            g.DrawImageUnscaled(puntos, offset - PasoCuadricula, offset - PasoCuadricula);
        }

        void PintarFondoBase(Graphics g, Size tam)
        {
            var area = new Rectangle(0, 0, tam.Width, tam.Height);
            using (var fondo = new LinearGradientBrush(area, Color.FromArgb(8, 12, 27), Color.FromArgb(24, 22, 45), LinearGradientMode.Vertical))
                g.FillRectangle(fondo, area);

            using (var lineas = new Pen(Color.FromArgb(12, 150, 180, 220)))
                for (int y = 0; y < tam.Height; y += 4)
                    g.DrawLine(lineas, 0, y, tam.Width, y);
        }

        void PintarPuntos(Graphics g, Size tam)
        {
            Brush puntos = estilo.Brocha(Color.FromArgb(35, 0, 210, 225));
            for (int x = 0; x < tam.Width; x += PasoCuadricula)
                for (int y = 0; y < tam.Height; y += PasoCuadricula)
                    g.FillRectangle(puntos, x, y, 2, 2);
        }

        void DibujarEmblema(Graphics g, int x, int y, int px)
        {
            bool pulsoNucleo = (juego.Tick / 15) % 2 == 0;
            Color acento = C(Rol.Acento);
            Color luz = ControlPaint.Light(acento, 0.35f);
            DibujarSpritePixel(g, "emblema|" + px + "|" + (pulsoNucleo ? 1 : 0), SpriteEmblemaNexus, () => new Dictionary<char, Color>
            {
                { 'A', acento },
                { 'L', luz },
                { 'P', C(Rol.Aviso) },
                { 'W', pulsoNucleo ? Color.White : luz },
                { 'C', C(Rol.Superficie) }
            }, px, x, y);
        }

        /// <summary>Logo NEXUS completo (sombra, color y brillo) dibujado una sola vez en un Bitmap.</summary>
        Bitmap CrearLogoNex(int px, Color colorPrincipal)
        {
            Color sombra = Color.FromArgb(15, 15, 22);
            Color brillo = ControlPaint.Light(colorPrincipal, 0.35f);
            var bmp = new Bitmap(LogoNexPixel[0].Length * px + 4, LogoNexPixel.Length * px + 4, PixelFormat.Format32bppPArgb);
            using (Graphics gb = Graphics.FromImage(bmp))
            {
                gb.Clear(Color.Transparent);
                for (int fila = 0; fila < LogoNexPixel.Length; fila++)
                {
                    string linea = LogoNexPixel[fila];
                    for (int col = 0; col < linea.Length; col++)
                    {
                        if (linea[col] == '.') continue;
                        int bx = col * px;
                        int by = fila * px;
                        gb.FillRectangle(estilo.Brocha(sombra), bx + 4, by + 4, px, px);
                        gb.FillRectangle(estilo.Brocha(colorPrincipal), bx, by, px, px);
                        gb.FillRectangle(estilo.Brocha(brillo), bx, by, px, Math.Max(2, px / 4));
                    }
                }
            }
            return bmp;
        }

        void DibujarBloquesNex(Graphics g, int x, int y, int px, Color colorPrincipal)
        {
            estilo.DibujarSprite(g, "logo|" + px + "|" + colorPrincipal.ToArgb(), () => CrearLogoNex(px, colorPrincipal), x, y);
        }

        void DibujarTitulo(Graphics g)
        {
            int boxW = 640;
            int boxH = 210;
            int centroX = (AreaMenu.Width - boxW) / 2;
            int centroY = 70;
            int posX = centroX;
            int posY = centroY;
            Color colorMarco = C(Rol.Acento);
            Color colorLogo = C(Rol.Acento);
            switch (glitchPaso)
            {
                case 1:
                    posX = 25;
                    posY = 25;
                    colorMarco = Color.Cyan;
                    colorLogo = Color.Cyan;
                    break;
                case 2:
                    posX = Math.Min(AreaMenu.Width - boxW - 25, 260);
                    posY = 160;
                    colorMarco = Color.DodgerBlue;
                    colorLogo = Color.DeepSkyBlue;
                    break;
                case 3:
                    posX = 55;
                    posY = 135;
                    colorMarco = Color.DarkCyan;
                    colorLogo = Color.MediumTurquoise;
                    break;
                default:
                    posY = centroY + (int)(Math.Sin(juego.Tick * 0.2) * 3);
                    break;
            }
            cajaLogoGlobal = new Rectangle(posX, posY, boxW, boxH);
            estilo.DibujarCajaPixel(g, cajaLogoGlobal, C(Rol.Superficie), colorMarco, C(Rol.Especial), 3);
            DibujarEmblema(g, posX + 30, posY + 42, 10);
            // CORRECCIÓN: Usar LogoNexPixel[0].Length (30 columnas) y tamPixel = 12 para encajar perfectamente
            int tamPixel = 12;
            int logoAncho = LogoNexPixel[0].Length * tamPixel; // 360 px
            int logoAlto = LogoNexPixel.Length * tamPixel;     // 60 px
            int areaTextoX = posX + 170;
            int areaTextoW = boxW - 190;
            int logoX = areaTextoX + (areaTextoW - logoAncho) / 2;
            int logoY = posY + 46;
            DibujarBloquesNex(g, logoX, logoY, tamPixel, colorLogo);
            TextoCentro(
            g,
            Idiomas.T("titulo.subtitulo"),
            estilo.Negrita,
            Rol.Aviso,
            new RectangleF(areaTextoX, logoY + logoAlto + 24, areaTextoW, 30)
            );
            if (!glitchEnCurso)
            {
                int zonaInferiorY = centroY + boxH + 45;
                // Placa "UNIFRANZ" como sello institucional discreto en la esquina inferior izquierda
                var cajaUnifranz = new Rectangle(28, AreaMenu.Height - 68, 176, 40);
                estilo.DibujarCajaPixel(g, cajaUnifranz, C(Rol.Fondo), Color.FromArgb(242, 101, 34), C(Rol.TextoSuave), 2);
                TextoCentro(g, "UNIFRANZ", estilo.Negrita, Rol.Aviso, cajaUnifranz);
                // Opciones centradas o alineadas a la derecha con soporte de hitboxes
                // Opciones centradas con hitboxes y selección más visible.
                string[] opciones =
                {
    Idiomas.T("menu.iniciar"),
    Idiomas.T("menu.continuar"),
    Idiomas.T("menu.salir")
};

                int anchoBoton = 360;
                int derX = centroX + (boxW - anchoBoton) / 2;

                for (int i = 0; i < opciones.Length; i++)
                {
                    bool sel = i == juego.SeleccionTitulo;
                    var caja = new Rectangle(derX, zonaInferiorY + i * 52, anchoBoton, 44);
                    cajasTitulo[i] = caja;

                    if (sel)
                    {
                        // Resplandor exterior cian.
                        using (var brillo = new Pen(Color.FromArgb(55, 0, 225, 235), 8))
                        {
                            g.DrawRectangle(brillo, caja.X - 2, caja.Y - 2,
                                caja.Width + 4, caja.Height + 4);
                        }

                        estilo.DibujarCajaPixel(
                            g,
                            caja,
                            C(Rol.SuperficieSeleccion),
                            Color.FromArgb(0, 225, 235),
                            Color.FromArgb(255, 211, 65),
                            2);
                    }
                    else
                    {
                        estilo.DibujarCajaPixel(
                            g,
                            caja,
                            C(Rol.Superficie),
                            Color.FromArgb(100, 112, 140),
                            C(Rol.Fondo),
                            1);
                    }

                    string marcador = sel ? "▶ " : "  ";
                    TextoCentro(
                        g,
                        marcador + opciones[i],
                        estilo.Negrita,
                        sel ? Rol.Aviso : Rol.Texto,
                        caja);
                }
                TextoCentro(
                g,
                Idiomas.T("menu.ayuda_titulo"),
                estilo.Pequena,
                Rol.TextoSuave,
                new RectangleF(derX - 30, zonaInferiorY + 168, anchoBoton + 60, 24)
                );
                // Diálogo modal de confirmación al salir
                if (confirmarSalida)
                {
                    g.FillRectangle(estilo.Brocha(Color.FromArgb(170, 10, 12, 18)), ClientRectangle);
                    var modal = new Rectangle(AreaMenu.Width / 2 - 220, AreaMenu.Height / 2 - 75, 440, 150);
                    estilo.DibujarCajaPixel(g, modal, C(Rol.Superficie), C(Rol.Peligro), C(Rol.Aviso), 3);
                    TextoCentro(g, "¿SALIR DE NEXUS?", estilo.Grande, Rol.Aviso, new RectangleF(modal.X, modal.Y + 24, modal.Width, 35));
                    TextoCentro(g, "[ENTER] Sí, salir   ·   [ESC] Cancelar", estilo.Normal, Rol.Texto, new RectangleF(modal.X, modal.Y + 82, modal.Width, 30));
                }
            }
        }
        void DibujarRegistro(Graphics g)
        {
            var r = new Rectangle(AreaMenu.Width / 2 - 260, 170, 520, 230);
            Marco(g, r, "REGISTRO DE CADETE", Rol.Especial);
            TextoCentro(g, "¿Cómo debo llamarte?", estilo.Grande, Rol.Acento, new RectangleF(r.X, r.Y + 50, r.Width, 40));
            var caja = new Rectangle(r.X + 60, r.Y + 108, r.Width - 120, 48);
            estilo.DibujarCajaPixel(g, caja, C(Rol.Fondo), C(Rol.Acento), C(Rol.TextoSuave), 2);
            string cursor = (juego.Tick / 12) % 2 == 0 ? "█" : " ";
            Texto(g, juego.NombreEntrada + cursor, estilo.Grande, Rol.Texto, caja.X + 14, caja.Y + 10);
            TextoCentro(g, "ENTER para continuar · ESC para volver", estilo.Pequena, Rol.TextoSuave, new RectangleF(r.X, r.Y + 180, r.Width, 30));
        }
        void DibujarSeleccion(Graphics g)
        {
            var r = new Rectangle(AreaMenu.Width / 2 - 360, 40, 720, 560);
            Marco(g, r, "SELECT YOUR CADET // NEXUS", Rol.Especial);
            int totalSlots = Juego.Clases.Length + 1;
            int slotW = 108, slotH = 95, espacio = 16;
            int inicioX = r.X + (r.Width - (totalSlots * slotW + (totalSlots - 1) * espacio)) / 2;
            int filaY = r.Y + 52;
            for (int i = 0; i < totalSlots; i++)
            {
                var slot = new Rectangle(inicioX + i * (slotW + espacio), filaY, slotW, slotH);
                if (i < cajasSeleccionClase.Length) cajasSeleccionClase[i] = slot;
                bool sel = i == juego.SeleccionClase;
                estilo.DibujarCajaPixel(g, slot, C(sel ? Rol.SuperficieSeleccion : Rol.Fondo), C(sel ? Rol.Aviso : Rol.TextoSuave), C(sel ? Rol.Acento : Rol.Superficie), sel ? 3 : 2);
                if (i == 0)
                {
                    TextoCentro(g, "?", estilo.Titulo, sel ? Rol.Aviso : Rol.Texto, new RectangleF(slot.X, slot.Y + 12, slot.Width, 45));
                    TextoCentro(g, "RANDOM", estilo.Pequena, Rol.TextoSuave, new RectangleF(slot.X, slot.Bottom - 24, slot.Width, 20));
                }
                else
                {
                    ClaseCadete clase = Juego.Clases[i - 1];
                    DibujarCadete(g, slot.X + 28, slot.Y + 12, 0.55f, ColorClase(clase), 0, false, clase);
                    TextoCentro(g, clase.Codigo(), estilo.Pequena, sel ? Rol.Aviso : Rol.Texto, new RectangleF(slot.X, slot.Bottom - 24, slot.Width, 20));
                }
            }
            int idxReal = juego.SeleccionClase == 0 ? (juego.Tick / 8) % Juego.Clases.Length : juego.SeleccionClase - 1;
            ClaseCadete claseActual = Juego.Clases[idxReal];
            Color colorClase = ColorClase(claseActual);
            var tarjeta = new Rectangle(r.X + 40, filaY + slotH + 24, r.Width - 80, 320);
            estilo.DibujarCajaPixel(g, tarjeta, C(Rol.Fondo), colorClase, C(Rol.Aviso), 3);
            int pulso = (juego.Tick / 10) % 2 == 0 ? 3 : 0;
            DibujarCadete(g, tarjeta.X + 55, tarjeta.Y + 45, 1.45f, colorClase, pulso, false, claseActual);
            string nombreMostrar = juego.SeleccionClase == 0 ? "> ALEATORIO <" : "> " + claseActual.Codigo() + " <";
            TextoCentro(g, nombreMostrar, estilo.Grande, Rol.Aviso, new RectangleF(tarjeta.X + 15, tarjeta.Bottom - 55, 220, 36));
            int[] st = StatsClases[idxReal];
            int sx = tarjeta.X + 260, sy = tarjeta.Y + 35;
            DibujarBarraStat(g, Idiomas.T("stat.vida"), st[0], sx, sy, C(Rol.Exito));
            DibujarBarraStat(g, Idiomas.T("stat.atq"), st[1], sx, sy + 38, C(Rol.Peligro));
            DibujarBarraStat(g, Idiomas.T("stat.def"), st[2], sx, sy + 76, C(Rol.Acento));
            DibujarBarraStat(g, Idiomas.T("stat.vel"), st[3], sx, sy + 114, C(Rol.Aviso));
            TextoCaja(g, Juego.DescClases[idxReal], estilo.Normal, Rol.Texto, new RectangleF(sx, sy + 165, tarjeta.Width - 290, 95));
            TextoCentro(g, Idiomas.T("menu.ayuda_titulo"), estilo.Pequena, Rol.TextoSuave, new RectangleF(r.X, r.Bottom - 32, r.Width, 24));
        }
        void DibujarBarraStat(Graphics g, string etiqueta, int valor, int x, int y, Color color)
        {
            Texto(g, etiqueta, estilo.Negrita, Rol.Texto, x, y);
            int bx = x + 95, bw = 240, bh = 16;
            g.FillRectangle(estilo.Brocha(Rol.Superficie), bx, y + 3, bw, bh);
            g.FillRectangle(estilo.Brocha(color), bx, y + 3, (int)((valor / 100f) * bw), bh);
            using (var pen = new Pen(C(Rol.TextoSuave), 2)) g.DrawRectangle(pen, bx, y + 3, bw, bh);
        }
        void DibujarMenu(Graphics g)
        {
            Cadete cadete = juego.Cadete;
            var cabecera = new Rectangle(30, 25, AreaMenu.Width - 60, 82);
            Marco(g, cabecera, "", Rol.Aviso);
            TextoCentro(g, "NEXUS  SYSTEM  [V1.0]", estilo.Grande, Rol.Aviso, new RectangleF(cabecera.X, cabecera.Y + 8, cabecera.Width, 34));
            TextoCentro(g, "EXPLORADOR: " + cadete.Nombre + "   |   REALIDAD: GENESIS", estilo.Normal, Rol.Texto, new RectangleF(cabecera.X, cabecera.Y + 46, cabecera.Width, 28));
            var estado = new Rectangle(30, 125, 560, 170);
            Marco(g, estado, "ESTADO", Rol.Aviso);
            Barra(g, estado.X + 20, estado.Y + 50, estado.Width - 40, 26, cadete.Energia, Rol.Acento, "Energía");
            Barra(g, estado.X + 20, estado.Y + 90, estado.Width - 40, 26, cadete.Estabilidad, Rol.Exito, "Estabilidad");
            Texto(g, "Clase: " + juego.TipoPersonaje, estilo.Normal, Rol.Texto, estado.X + 20, estado.Y + 130);
            var sistema = new Rectangle(610, 125, 320, 170);
            Marco(g, sistema, "SISTEMA", Rol.Aviso);
            Mision actual = juego.MisionActual;
            string mision = actual != null
            ? actual.Nombre + (actual.ObjetivoCumplido ? " (completar en Terminal)" : "")
            : "Todas completadas";
            Texto(g, "Nivel: " + cadete.Nivel + "   XP: " + cadete.Experiencia, estilo.Normal, Rol.Texto, sistema.X + 16, sistema.Y + 44);
            Texto(g, "Misión:", estilo.Normal, Rol.TextoSuave, sistema.X + 16, sistema.Y + 78);
            TextoCaja(g, mision, estilo.Pequena, Rol.Texto, new RectangleF(sistema.X + 16, sistema.Y + 102, sistema.Width - 32, 60));
            var operaciones = new Rectangle(30, 315, AreaMenu.Width - 60, 275);
            Marco(g, operaciones, "OPERACIONES DISPONIBLES", Rol.Acento);
            for (int i = 0; i < Juego.TextosMenu.Length; i++)
            {
                var fila = new Rectangle(operaciones.X + 36, operaciones.Y + 48 + i * 54, operaciones.Width - 72, 46);
                if (i < cajasMenuOperaciones.Length) cajasMenuOperaciones[i] = fila;
                bool seleccionada = i == juego.SeleccionMenu;
                if (seleccionada)
                {
                    estilo.DibujarCajaPixel(g, fila, C(Rol.SuperficieSeleccion), C(Rol.Aviso), C(Rol.Acento), 2);
                }
                string cursor = seleccionada ? "▶ " : "  ";
                Texto(g, cursor + Juego.TextosMenu[i], estilo.Grande, seleccionada ? Rol.Aviso : Rol.Texto, fila.X + 18, fila.Y + 10);
            }
        }
        void DibujarCapacidades(Graphics g)
        {
            Cadete cadete = juego.Cadete;
            var r = new Rectangle(AreaMenu.Width / 2 - 320, 80, 640, 470);
            Marco(g, r, "CAPACIDADES", Rol.Acento);
            Texto(g, "CADETE: " + cadete.Nombre, estilo.Normal, Rol.Texto, r.X + 30, r.Y + 50);
            Texto(g, "CLASE : " + juego.TipoPersonaje, estilo.Normal, Rol.Texto, r.X + 30, r.Y + 78);
            DibujarCadete(g, r.Right - 130, r.Y + 50, 1f, ColorJugador, 0);
            Barra(g, r.X + 30, r.Y + 125, r.Width - 60, 28, cadete.Vida, Rol.Peligro, "Vida ");
            Barra(g, r.X + 30, r.Y + 165, r.Width - 60, 28, cadete.Poder, Rol.Aviso, "Poder");
            Texto(g, "EQUIPAMIENTO", estilo.Negrita, Rol.Acento, r.X + 30, r.Y + 220);
            Texto(g, "Arma: " + (juego.TieneArma ? "EQUIPADA" : "[DESCONOCIDO]"), estilo.Normal, Rol.Texto, r.X + 30, r.Y + 250);
            string estadoCapacidad = cadete.CapacidadActiva ? "ACTIVA · turnos restantes: " + cadete.TurnosCapacidad : "inactiva";
            Texto(g, "Capacidad especial: " + estadoCapacidad, estilo.Normal, cadete.CapacidadActiva ? Rol.Exito : Rol.TextoSuave, r.X + 30, r.Y + 280);
            Texto(g, "[1] Activar habilidad de poder (Poder ≥ " + Juego.UmbralPoder + ")", estilo.Normal, Rol.Aviso, r.X + 30, r.Y + 345);
            Texto(g, "[0] Regresar", estilo.Normal, Rol.Aviso, r.X + 30, r.Y + 375);
        }
        void DibujarManual(Graphics g)
        {
            if (juego.ManualSub == 0)
            {
                var menu = new Rectangle(AreaMenu.Width / 2 - 260, 150, 520, 280);
                Marco(g, menu, "NEXUS // MANUAL", Rol.Acento);
                Texto(g, "[1] Manual de uso", estilo.Grande, Rol.Texto, menu.X + 50, menu.Y + 60);
                Texto(g, "[2] Archivos históricos", estilo.Grande, Rol.Texto, menu.X + 50, menu.Y + 110);
                Texto(g, "[0] Regresar", estilo.Grande, Rol.Texto, menu.X + 50, menu.Y + 160);
                return;
            }
            var r = new Rectangle(60, 50, AreaMenu.Width - 120, 540);
            if (juego.ManualSub == 1)
            {
                Marco(g, r, "NEXUS // MANUAL DE USO", Rol.Acento);
                string[] lineas =
                {
"[CONTROLES]",
"W A S D / Flechas: moverte por la Base y el mapa.",
"E: confirmar interacciones (cama, terminal, salida).   X: cancelar.",
"Esc: volver al menú.   C: cambiar el tema visual.   L: idioma.",
"",
"[COMBATE EN TIEMPO REAL]",
"J: atacar   K: defender   Espacio: saltar   M: mapa   I: inventario.",
"Doble toque en una dirección (o Shift/H): dash. Solo la clase Físico.",
"",
"[VIDA Y ENERGÍA]",
"Si tu Vida llega a 0, la conexión termina de emergencia.",
"",
"[PODER]",
"Al llegar a " + Juego.UmbralPoder + " de Poder puedes activar tu capacidad especial",
"desde Capacidades / Equipamiento.",
"",
"[MISIONES]",
"Derrota slimes del elemento de cada misión y reclama la recompensa en el Terminal.",
"",
"ENTER para regresar"
};
                for (int i = 0; i < lineas.Length; i++)
                {
                    bool encabezado = lineas[i].StartsWith("[");
                    Texto(g, lineas[i], encabezado ? estilo.Negrita : estilo.Normal, encabezado ? Rol.Aviso : Rol.Texto, r.X + 30, r.Y + 45 + i * 24);
                }
                return;
            }
            Marco(g, r, "ARCHIVOS HISTÓRICOS · IRIS", Rol.Aviso);
            int visibles = LineasVisibles();
            for (int i = 0; i < visibles; i++)
            {
                bool deNexus = Juego.Archivos[i].StartsWith("NEXUS");
                Texto(g, Juego.Archivos[i], estilo.Normal, deNexus ? Rol.Acento : Rol.Texto, r.X + 30, r.Y + 45 + i * 24);
            }
            if (visibles >= Juego.Archivos.Length)
                Texto(g, "ENTER para regresar", estilo.Normal, Rol.TextoSuave, r.X + 30, r.Bottom - 34);
        }
        void DibujarNexo(Graphics g)
        {
            var r = new Rectangle(AreaMenu.Width / 2 - 260, 90, 520, 440);
            Marco(g, r, "NEXO MULTIVERSAL", Rol.Acento);
            for (int i = 0; i < Juego.Reinos.Length; i++)
            {
                bool disponible = juego.ReinoDisponible(i);
                string marca = disponible ? "◆ " : "  ";
                Texto(g, marca + "[" + (i + 1) + "] " + Juego.Reinos[i], estilo.Grande, disponible ? Rol.Texto : Rol.TextoSuave, r.X + 50, r.Y + 55 + i * 50);
            }
        }
        void DibujarTerminal(Graphics g)
        {
            var r = new Rectangle(AreaMenu.Width / 2 - 340, 110, 680, 380);
            Marco(g, r, "NEXUS // TERMINAL DE MISIONES", Rol.Acento);
            for (int i = 0; i < juego.Misiones.Count; i++)
            {
                string estado = juego.EstadoMision(i);
                Rol rolEstado = Rol.Acento;
                if (estado == "COMPLETADA") rolEstado = Rol.Exito;
                else if (estado == "BLOQUEADA") rolEstado = Rol.TextoSuave;
                else if (estado == "ACTUAL") rolEstado = Rol.Aviso;
                var fila = new Rectangle(r.X + 24, r.Y + 55 + i * 80, r.Width - 48, 68);
                estilo.DibujarCajaPixel(g, fila, C(Rol.Fondo), C(rolEstado), C(Rol.TextoSuave), 2);
                Texto(g, "[" + (i + 1) + "] " + juego.Misiones[i].Nombre, estilo.Negrita, Rol.Texto, fila.X + 14, fila.Y + 10);
                Texto(g, estado, estilo.Normal, rolEstado, fila.X + 14, fila.Y + 38);
            }
            Texto(g, "[0] Salir del terminal", estilo.Normal, Rol.Aviso, r.X + 24, r.Bottom - 34);
        }
        void DibujarDetalleMision(Graphics g)
        {
            Mision m = juego.Misiones[juego.MisionDetalle];
            bool esActual = juego.MisionDetalle == juego.MisionIndice;
            var r = new Rectangle(AreaMenu.Width / 2 - 340, 110, 680, 380);
            Marco(g, r, m.Nombre, Rol.Acento);
            Texto(g, m.Descripcion, estilo.Normal, Rol.Texto, r.X + 30, r.Y + 55);
            TextoCaja(g, "⚠ " + m.Consejo, estilo.Normal, Rol.Aviso, new RectangleF(r.X + 30, r.Y + 100, r.Width - 60, 70));
            if (m.Completada)
            {
                Texto(g, "Misión completada.", estilo.Negrita, Rol.Exito, r.X + 30, r.Y + 210);
            }
            else if (!esActual)
            {
                Texto(g, "Bloqueada: completa primero la misión anterior.", estilo.Normal, Rol.TextoSuave, r.X + 30, r.Y + 210);
            }
            else if (!m.ObjetivoCumplido)
            {
                Texto(g, "Derrota a un slime " + m.TipoEnemigo.Codigo() + " y regresa a la Base.", estilo.Normal, Rol.Acento, r.X + 30, r.Y + 210);
            }
            else
            {
                Texto(g, "+" + m.RecompensaPoder + " PODER", estilo.Negrita, Rol.Acento, r.X + 30, r.Y + 210);
                Texto(g, "+" + m.RecompensaXp + " XP", estilo.Negrita, Rol.Aviso, r.X + 30, r.Y + 240);
                Texto(g, "[S] Reclamar recompensa", estilo.Grande, Rol.Exito, r.X + 30, r.Y + 290);
            }
            Texto(g, "[Esc] Regresar", estilo.Pequena, Rol.TextoSuave, r.X + 30, r.Bottom - 30);
        }
        void DibujarFin(Graphics g)
        {
            Cadete cadete = juego.Cadete;
            string nombre = cadete != null ? cadete.Nombre : "";
            int nivel = cadete != null ? cadete.Nivel : 1;
            TextoCentro(g, "SESIÓN FINALIZADA", estilo.Titulo, Rol.Acento, new RectangleF(0, 190, AreaMenu.Width, 60));
            TextoCentro(g, juego.MensajeFin, estilo.Normal, Rol.Texto, new RectangleF(0, 270, AreaMenu.Width, 40));
            TextoCentro(g, "Cadete " + nombre + " · Nivel " + nivel, estilo.Normal, Rol.Aviso, new RectangleF(0, 320, AreaMenu.Width, 30));
            TextoCentro(g, "ENTER para cerrar", estilo.Pequena, Rol.TextoSuave, new RectangleF(0, 400, AreaMenu.Width, 30));
        }
    }
}