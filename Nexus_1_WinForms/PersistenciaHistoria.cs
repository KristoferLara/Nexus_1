namespace WinForms
{
    public sealed class ProgresoHistoria
    {
        public int Acto { get; set; }
        public int Reino { get; set; }
        public int ReinosMascara { get; set; }
        public int NodosGenesis { get; set; }
        public int NodosOmega { get; set; }
        public bool IntroIris { get; set; }
    }

    public interface IPersistenciaHistoria
    {
        ProgresoHistoria LeerHistoria(long partidaId);
    }
}