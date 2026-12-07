using System;
using System.Collections.Generic;

namespace WinForms
{
    public enum Acto { Prologo, Reconquista }

    public sealed class LineaEscena
    {
        public string ClaveOrador { get; }
        public string ClaveTexto { get; }

        public LineaEscena(string claveOrador, string claveTexto)
        {
            ClaveOrador = claveOrador;
            ClaveTexto = claveTexto;
        }
    }

    public sealed class Escena
    {
        public const int CaracteresPorTick = 2;

        readonly List<LineaEscena> lineas;
        readonly Action alTerminar;

        public int Indice { get; private set; }
        public int TickLinea { get; set; }
        public int Total { get { return lineas.Count; } }
        public bool Terminada { get { return Indice >= lineas.Count; } }
        public LineaEscena Actual { get { return Terminada ? null : lineas[Indice]; } }

        public Escena(IEnumerable<LineaEscena> lineas, Action alTerminar = null)
        {
            this.lineas = new List<LineaEscena>(lineas);
            this.alTerminar = alTerminar;
        }

        public void Iniciar(int tick)
        {
            Indice = 0;
            TickLinea = tick;
        }

        public void Siguiente(int tick)
        {
            if (Terminada) return;
            Indice++;
            TickLinea = tick;
        }

        public void Finalizar()
        {
            if (alTerminar != null) alTerminar();
        }
    }

    public static class Historia
    {
        public const string OradorIris = "orador.iris";
        public const string OradorNexus = "orador.nexus";

        public static Escena IrisIntro()
        {
            return new Escena(new[]
            {
                new LineaEscena(OradorNexus, "iris.intro.1"),
                new LineaEscena(OradorIris, "iris.intro.2"),
                new LineaEscena(OradorIris, "iris.intro.3"),
                new LineaEscena(OradorNexus, "iris.intro.4")
            });
        }

        public static Escena IrisConfrontacion(Action alTerminar)
        {
            return new Escena(new[]
            {
                new LineaEscena(OradorNexus, "iris.derrota.1"),
                new LineaEscena(OradorIris, "iris.derrota.2"),
                new LineaEscena(OradorIris, "iris.derrota.3"),
                new LineaEscena(OradorIris, "iris.derrota.4"),
                new LineaEscena(OradorIris, "iris.derrota.5"),
                new LineaEscena(OradorIris, "iris.derrota.6"),
                new LineaEscena(OradorNexus, "iris.derrota.7"),
                new LineaEscena(OradorIris, "iris.derrota.8")
            }, alTerminar);
        }

        public static Escena LlegadaOmega(Action alTerminar)
        {
            return new Escena(new[]
            {
                new LineaEscena(OradorNexus, "omega.llegada.1"),
                new LineaEscena(OradorNexus, "omega.llegada.2"),
                new LineaEscena(OradorNexus, "omega.llegada.3")
            }, alTerminar);
        }
    }
}