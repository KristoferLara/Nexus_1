using System;
using System.Collections.Generic;

namespace WinForms
{
    public static class EstadoPartida
    {
        public const string Activa = "ACTIVA";
        public const string Pausada = "PAUSADA";
        public const string Finalizada = "FINALIZADA";
        public const string Derrota = "DERROTA";
    }

    public sealed class MisionGuardada
    {
        public int Orden { get; set; }
        public bool ObjetivoCumplido { get; set; }
        public bool Completada { get; set; }
    }

    public sealed class PartidaGuardada
    {
        public long PartidaId { get; set; }
        public string Nombre { get; set; }
        public string Clase { get; set; }
        public DateTime FechaActualizacion { get; set; }
        public int Energia { get; set; }
        public int Estabilidad { get; set; }
        public int Vida { get; set; }
        public int Poder { get; set; }
        public int Experiencia { get; set; }
        public int TurnosCapacidad { get; set; }
        public bool TieneArma { get; set; }
        public int Botiquines { get; set; }
        public int MisionIndice { get; set; }
        public int BaseFila { get; set; }
        public int BaseColumna { get; set; }
        public List<MisionGuardada> Misiones { get; } = new List<MisionGuardada>();
    }

    /// <summary>
    /// Guardar y Evento no deben bloquear el hilo de juego: las implementaciones reales
    /// los encolan y los escriben en segundo plano.
    /// </summary>
    public interface IPersistencia
    {
        PartidaGuardada Buscar(string nombre);
        void Iniciar(Juego juego);
        void Retomar(PartidaGuardada partida);
        void Guardar(Juego juego, string estado);
        void Evento(string tipo, string descripcion);
    }

    public sealed class SinPersistencia : IPersistencia
    {
        public PartidaGuardada Buscar(string nombre) { return null; }
        public void Iniciar(Juego juego) { }
        public void Retomar(PartidaGuardada partida) { }
        public void Guardar(Juego juego, string estado) { }
        public void Evento(string tipo, string descripcion) { }
    }
}