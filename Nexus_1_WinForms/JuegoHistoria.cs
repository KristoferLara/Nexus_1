using System;
using System.Linq;

namespace WinForms
{
    public sealed partial class Juego
    {
        public const int ReinoGenesis = 0;
        public const int ReinoOmega = 5;
        public const int ReinoTau = 4;
        public const int UmbralDerrotaPrologo = 35;
        public const int LimiteCamaraIris = 900;
        public const int VidaMinimaTrasExilio = 40;

        public static readonly int[] OrdenReconquista = { 5, 4, 3, 2, 1, 0 };

        bool introIrisVista;
        int ticksCamaraIris;
        Pantalla? cambioPantalla;

        public Acto ActoActual { get; private set; } = Acto.Prologo;
        public int ReinoActual { get; private set; }
        public bool[] ReinosDesbloqueados { get; private set; } = new bool[Reinos.Length - 1];
        public Escena EscenaActual { get; private set; }
        public bool EnPrologo { get { return ActoActual == Acto.Prologo; } }

        void ReiniciarHistoria()
        {
            ActoActual = Acto.Prologo;
            ReinoActual = ReinoGenesis;
            ReinosDesbloqueados = new bool[Reinos.Length - 1];
            ReinosDesbloqueados[ReinoGenesis] = true;
            EscenaActual = null;
            introIrisVista = false;
            ticksCamaraIris = 0;
            cambioPantalla = null;
            Exploracion.PrologoActivo = true;
            Exploracion.ReiniciarProgreso();
        }

        public bool ReinoDisponible(int indice)
        {
            if (indice == Reinos.Length - 1) return true;
            return indice >= 0 && indice < ReinosDesbloqueados.Length && ReinosDesbloqueados[indice];
        }

        public bool ViajarAReino(int indice)
        {
            if (!ReinoDisponible(indice))
            {
                bool sellado = indice == ReinoGenesis && ActoActual == Acto.Reconquista;
                Avisar(Idiomas.T(sellado ? "nexo.genesis_sellado" : "nexo.reino_no_disponible"));
                return false;
            }

            ReinoActual = indice;
            Exploracion.CambiarReino(indice);
            return true;
        }

        public bool PuedeExplorarReinoActual()
        {
            if (ActoActual == Acto.Prologo) return true;
            if (ReinoActual == ReinoOmega) return true;

            Avisar(Idiomas.T("omega.en_reconstruccion"));
            return false;
        }

        public void AlEntrarNodo(NodoMapa nodo)
        {
            ticksCamaraIris = 0;
            if (!EnPrologo || !nodo.EsJefeFinal || introIrisVista) return;

            introIrisVista = true;
            MostrarEscena(Historia.IrisIntro());
        }

        void AlCompletarNodo(NodoMapa nodo)
        {
            Avisar(Idiomas.T("mapa.nodo_completado") + " · " + Idiomas.T(nodo.ClaveNombre));

            if (ActoActual == Acto.Reconquista && ReinoActual == ReinoOmega && nodo.EsJefeFinal)
            {
                DesbloquearReino(ReinoTau);
                return;
            }

            NodoMapa nucleo = Exploracion.Nodos.FirstOrDefault(n => n.EsJefeFinal);
            if (nucleo != null && nucleo.Desbloqueado && !nucleo.Completado)
                Avisar(Idiomas.T("mapa.nucleo_abierto"));
        }

        public void ActualizarPrologo()
        {
            if (!EnPrologo || EscenaActual != null || Cadete == null) return;
            if (!Exploracion.EnCamaraNucleo) return;

            ticksCamaraIris++;
            if (ticksCamaraIris >= LimiteCamaraIris || Cadete.Vida <= UmbralDerrotaPrologo)
                IniciarDerrotaPrologo();
        }

        void IniciarDerrotaPrologo()
        {
            Registrar("PROLOGO_DERROTA", "Camara del nucleo · I.R.I.S.");
            Escena confrontacion = Historia.IrisConfrontacion(() => MostrarEscena(Historia.LlegadaOmega(ExiliarAOmega)));
            MostrarEscena(confrontacion);
        }

        void ExiliarAOmega()
        {
            ActoActual = Acto.Reconquista;
            Exploracion.PrologoActivo = false;

            ReinosDesbloqueados[ReinoGenesis] = false;
            ReinosDesbloqueados[ReinoOmega] = true;
            ReinoActual = ReinoOmega;
            Exploracion.CambiarReino(ReinoOmega);

            if (Cadete.Vida < VidaMinimaTrasExilio)
                Cadete.RecuperarVida(VidaMinimaTrasExilio - Cadete.Vida);

            Registrar("EXILIO_OMEGA", "Retirada de emergencia a OMEGA");
            Avisar(Idiomas.T("omega.aviso_llegada"));
            cambioPantalla = Pantalla.Menu;
        }

        void DesbloquearReino(int indice)
        {
            if (ReinosDesbloqueados[indice]) return;

            ReinosDesbloqueados[indice] = true;
            Registrar("REINO_DESBLOQUEADO", Reinos[indice]);
            Avisar(Idiomas.T("omega.tau_desbloqueado"));
        }

        public ProgresoHistoria CapturarHistoria()
        {
            int mascara = 0;
            for (int i = 0; i < ReinosDesbloqueados.Length; i++)
                if (ReinosDesbloqueados[i]) mascara |= 1 << i;

            return new ProgresoHistoria
            {
                Acto = (int)ActoActual,
                Reino = ReinoActual,
                ReinosMascara = mascara,
                NodosGenesis = Exploracion.MascaraCompletados(ReinoGenesis),
                NodosOmega = Exploracion.MascaraCompletados(ReinoOmega),
                IntroIris = introIrisVista
            };
        }

        void AplicarHistoria(ProgresoHistoria progreso)
        {
            ActoActual = progreso.Acto == (int)Acto.Reconquista ? Acto.Reconquista : Acto.Prologo;
            ReinosDesbloqueados = new bool[Reinos.Length - 1];
            for (int i = 0; i < ReinosDesbloqueados.Length; i++)
                ReinosDesbloqueados[i] = (progreso.ReinosMascara & (1 << i)) != 0;

            ReinoActual = progreso.Reino >= 0 && progreso.Reino < ReinosDesbloqueados.Length && ReinosDesbloqueados[progreso.Reino]
                ? progreso.Reino
                : (ActoActual == Acto.Prologo ? ReinoGenesis : ReinoOmega);

            introIrisVista = progreso.IntroIris;
            Exploracion.PrologoActivo = EnPrologo;
            Exploracion.RestaurarCompletados(ReinoGenesis, progreso.NodosGenesis);
            Exploracion.RestaurarCompletados(ReinoOmega, progreso.NodosOmega);
            Exploracion.CambiarReino(ReinoActual);
        }

        public Pantalla? TomarCambioPantalla()
        {
            Pantalla? pendiente = cambioPantalla;
            cambioPantalla = null;
            return pendiente;
        }

        void MostrarEscena(Escena escena)
        {
            escena.Iniciar(Tick);
            EscenaActual = escena;
        }

        public void AvanzarEscena()
        {
            Escena actual = EscenaActual;
            if (actual == null || actual.Terminada) return;

            string texto = Idiomas.T(actual.Actual.ClaveTexto);
            int visibles = (Tick - actual.TickLinea) * Escena.CaracteresPorTick;
            if (visibles < texto.Length)
            {
                actual.TickLinea = Tick - texto.Length;
                return;
            }

            actual.Siguiente(Tick);
            if (!actual.Terminada) return;

            EscenaActual = null;
            actual.Finalizar();
        }
    }
}