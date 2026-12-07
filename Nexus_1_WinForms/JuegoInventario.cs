namespace WinForms
{
    public sealed partial class Juego
    {
        public bool UsarBotiquin()
        {
            if (Cadete == null) return false;

            if (Cadete.Recursos <= 0)
            {
                Avisar("NO TIENES BOTIQUINES DISPONIBLES");
                return false;
            }

            if (Cadete.VidaCompleta)
            {
                Avisar("La vida ya está al máximo.");
                return false;
            }

            int antes = Cadete.Vida;
            Cadete.GastarRecurso();
            Cadete.RecuperarVida(Cadete.CuraBotiquin);

            Avisar("BOTIQUÍN USADO · Vida +" + (Cadete.Vida - antes) + " · Vida actual: " + Cadete.Vida + "/" + Cadete.VidaMaxima);
            Registrar("BOTIQUIN_USADO", Aviso);
            Guardar();
            return true;
        }
    }
}