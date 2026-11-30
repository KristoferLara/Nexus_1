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

    public sealed class EnemigoGuardado
    {
        public int Fila { get; set; }
        public int Columna { get; set; }
        public string Efecto { get; set; }
        public int Vida { get; set; }
    }

    public sealed class CeldaGuardada
    {
        public int Fila { get; set; }
        public int Columna { get; set; }
        public bool Explorada { get; set; }
        public bool Consumida { get; set; }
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
        public int Distancia { get; set; }
        public int BaseFila { get; set; }
        public int BaseColumna { get; set; }
        public int GenesisFila { get; set; }
        public int GenesisColumna { get; set; }
        public List<MisionGuardada> Misiones { get; } = new List<MisionGuardada>();
        public List<EnemigoGuardado> Enemigos { get; } = new List<EnemigoGuardado>();
        public List<CeldaGuardada> Celdas { get; } = new List<CeldaGuardada>();
    }

    public interface IPersistencia
    {
        PartidaGuardada Buscar(string nombre);
        void Iniciar(Juego juego);
        void Retomar(PartidaGuardada partida);
        void Guardar(Juego juego, string estado);
        void IniciarCombate(Juego juego);
        void FinalizarCombate(Juego juego, string resultado, bool huyo);
        void Evento(string tipo, string descripcion);
    }

    public sealed class SinPersistencia : IPersistencia
    {
        public PartidaGuardada Buscar(string nombre) { return null; }
        public void Iniciar(Juego juego) { }
        public void Retomar(PartidaGuardada partida) { }
        public void Guardar(Juego juego, string estado) { }
        public void IniciarCombate(Juego juego) { }
        public void FinalizarCombate(Juego juego, string resultado, bool huyo) { }
        public void Evento(string tipo, string descripcion) { }
    }
}
