using System;
using System.Collections.Generic;
using System.Drawing;

namespace WinForms
{
    public enum Direccion2D { Abajo = 0, Arriba = 1, Izquierda = 2, Derecha = 3 }

    public class SlimeMapa
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float VelZ { get; set; }
        public int Vida { get; set; } = 30;
        public int VidaMax { get; set; } = 30;
        public bool Derrotado => Vida <= 0;
        public int TicksGolpe { get; set; }
        public int CooldownAtaque { get; set; }
        public float DirPatrullaX { get; set; }
        public float DirPatrullaY { get; set; }
        public int TicksPatrulla { get; set; }
        public bool EsJefe { get; set; }
    }

    public class MotorExploracion
    {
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
        public int TicksInvulnerable { get; private set; }

        public List<RectangleF> Obstaculos { get; } = new List<RectangleF>();
        public List<SlimeMapa> Slimes { get; } = new List<SlimeMapa>();

        Rectangle limites = Rectangle.Empty;

        static float Dentro(float valor, float minimo, float maximo)
        {
            if (maximo < minimo) return minimo;
            return Math.Max(minimo, Math.Min(valor, maximo));
        }

        public void ConfigurarSalaInicial(int anchoSala, int altoSala)
        {
            ConfigurarSalaInicial(new Rectangle(0, 0, anchoSala, altoSala));
        }

        public void ConfigurarSalaInicial(Rectangle campo)
        {
            limites = campo;

            X = Dentro(160f, campo.Left + 14, campo.Right - 14);
            Y = campo.Top + campo.Height / 2f;
            Z = 0f;
            VelZ = 0f;
            Caminando = false;
            FrameCaminar = 0;
            TicksAtaque = 0;
            TicksDefensa = 0;
            TicksInvulnerable = 0;

            Obstaculos.Clear();
            Obstaculos.Add(CrearObstaculo(320, 120, 140, 90));
            Obstaculos.Add(CrearObstaculo(560, 310, 110, 110));

            Slimes.Clear();
            Slimes.Add(CrearSlime(480, 220, 30, false));
            Slimes.Add(CrearSlime(650, 180, 30, false));
            Slimes.Add(CrearSlime(780, 340, 80, true));
        }

        RectangleF CrearObstaculo(float x, float y, float ancho, float alto)
        {
            float px = Dentro(x, limites.Left, limites.Right - ancho);
            float py = Dentro(y, limites.Top, limites.Bottom - alto);
            return new RectangleF(px, py, ancho, alto);
        }

        SlimeMapa CrearSlime(float x, float y, int vida, bool esJefe)
        {
            var slime = new SlimeMapa
            {
                X = Dentro(x, limites.Left + 40, limites.Right - 40),
                Y = Dentro(y, limites.Top + 30, limites.Bottom - 30),
                Vida = vida,
                VidaMax = vida,
                EsJefe = esJefe
            };

            for (int i = 0; i < 40 && !PuedeMoverseA(slime.X, slime.Y); i++)
            {
                if (i % 2 == 0)
                    slime.X = Dentro(slime.X - 24f, limites.Left + 40, limites.Right - 40);
                else
                    slime.Y = Dentro(slime.Y + 24f, limites.Top + 30, limites.Bottom - 30);
            }
            return slime;
        }

        void AjustarALimites(Rectangle nuevos)
        {
            limites = nuevos;

            X = Dentro(X, limites.Left + 14, limites.Right - 14);
            Y = Dentro(Y, limites.Top + 6, limites.Bottom - 10);

            foreach (var s in Slimes)
            {
                s.X = Dentro(s.X, limites.Left + 14, limites.Right - 14);
                s.Y = Dentro(s.Y, limites.Top + 6, limites.Bottom - 10);
            }

            for (int i = 0; i < Obstaculos.Count; i++)
            {
                RectangleF o = Obstaculos[i];
                Obstaculos[i] = new RectangleF(
                    Dentro(o.X, limites.Left, limites.Right - o.Width),
                    Dentro(o.Y, limites.Top, limites.Bottom - o.Height),
                    o.Width,
                    o.Height);
            }
        }

        public void Saltar()
        {
            if (!EnElAire)
                VelZ = 11.5f;
        }

        public void Atacar(Cadete cadete)
        {
            if (TicksAtaque > 0) return;
            TicksAtaque = 10;

            float alcance = 54f;
            float cx = X + (Direccion == Direccion2D.Izquierda ? -alcance : Direccion == Direccion2D.Derecha ? alcance : 0);
            float cy = Y + (Direccion == Direccion2D.Arriba ? -alcance : Direccion == Direccion2D.Abajo ? alcance : 0);
            var hitboxEspada = new RectangleF(cx - 28, cy - 28, 56, 56);

            foreach (var s in Slimes)
            {
                if (s.Derrotado) continue;
                var hitboxSlime = new RectangleF(s.X - 20, s.Y - 20, 40, 40);
                if (!hitboxEspada.IntersectsWith(hitboxSlime)) continue;

                s.Vida = Math.Max(0, s.Vida - 12);
                s.TicksGolpe = 8;

                float dx = s.X - X;
                float dy = s.Y - Y;
                float dist = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
                EmpujarSlime(s, (dx / dist) * 24f, (dy / dist) * 24f);

                if (s.Derrotado && cadete != null)
                    cadete.GanarExperiencia(s.EsJefe ? 100 : 20);
            }
        }

        public void Defender()
        {
            if (TicksDefensa > 0) return;
            TicksDefensa = 14;
        }

        public void Actualizar(int tick, float moveX, float moveY, Rectangle limitesSala, Cadete cadete)
        {
            if (limitesSala != limites) AjustarALimites(limitesSala);

            if (TicksAtaque > 0) TicksAtaque--;
            if (TicksDefensa > 0) TicksDefensa--;
            if (TicksInvulnerable > 0) TicksInvulnerable--;

            Caminando = moveX != 0 || moveY != 0;
            if (Caminando)
            {
                float len = (float)Math.Sqrt(moveX * moveX + moveY * moveY);
                float velocidad = TicksDefensa > 0 ? 2.2f : 4.4f;
                float nx = X + (moveX / len) * velocidad;
                float ny = Y + (moveY / len) * velocidad;

                if (Math.Abs(moveX) > Math.Abs(moveY))
                    Direccion = moveX < 0 ? Direccion2D.Izquierda : Direccion2D.Derecha;
                else
                    Direccion = moveY < 0 ? Direccion2D.Arriba : Direccion2D.Abajo;

                if (PuedeMoverseA(nx, Y)) X = nx;
                if (PuedeMoverseA(X, ny)) Y = ny;

                if (tick % 6 == 0) FrameCaminar = (FrameCaminar + 1) % 4;
            }
            else
            {
                FrameCaminar = 0;
            }

            if (EnElAire)
            {
                Z += VelZ;
                VelZ -= 1.15f;
                if (Z <= 0f)
                {
                    Z = 0f;
                    VelZ = 0f;
                }
            }

            ActualizarSlimes(cadete);
        }

        bool PuedeMoverseA(float nx, float ny)
        {
            var pies = new RectangleF(nx - 14, ny - 6, 28, 16);
            if (!limites.Contains(Rectangle.Round(pies))) return false;

            foreach (var obs in Obstaculos)
                if (pies.IntersectsWith(obs)) return false;

            return true;
        }

        void EmpujarSlime(SlimeMapa s, float dx, float dy)
        {
            if (PuedeMoverseA(s.X + dx, s.Y)) s.X += dx;
            if (PuedeMoverseA(s.X, s.Y + dy)) s.Y += dy;
        }

        void ActualizarSlimes(Cadete cadete)
        {
            foreach (var s in Slimes)
            {
                if (s.Derrotado) continue;
                if (s.TicksGolpe > 0) s.TicksGolpe--;
                if (s.CooldownAtaque > 0) s.CooldownAtaque--;

                if (s.Z > 0f || s.VelZ != 0f)
                {
                    s.Z += s.VelZ;
                    s.VelZ -= 1.1f;
                    if (s.Z <= 0f) { s.Z = 0f; s.VelZ = 0f; }
                }

                float dx = X - s.X;
                float dy = Y - s.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);

                if (dist < 240f)
                {
                    if (dist > 36f)
                    {
                        float vel = s.EsJefe ? 2.4f : 1.9f;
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
                                cadete.RecibirDanio(s.EsJefe ? 14 : 6);
                                TicksInvulnerable = 30;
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
    }
}