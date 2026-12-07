using System;
using System.Globalization;
using System.Text;

namespace WinForms
{
    public enum Pantalla { Titulo, Registro, Seleccion, Menu, Capacidades, Manual, Nexo, Base, Genesis, Terminal, DetalleMision, Fin }

    // ------------------------------------------------------------------
    //  CLASES DEL CADETE
    // ------------------------------------------------------------------

    public enum ClaseCadete { Fisico, Armamento, Mana, Herramientas }

    public static class ClaseExt
    {
        /// <summary>Codigo estable usado en la base de datos y en los JSON ("FISICO", "MANA"...).</summary>
        public static string Codigo(this ClaseCadete clase)
        {
            switch (clase)
            {
                case ClaseCadete.Fisico: return "FISICO";
                case ClaseCadete.Armamento: return "ARMAMENTO";
                case ClaseCadete.Mana: return "MANA";
                default: return "HERRAMIENTAS";
            }
        }

        /// <summary>
        /// Convierte un texto (con o sin tildes, cualquier capitalizacion) en clase.
        /// Se llama UNA vez al crear o cargar la partida; el resto del juego usa el enum.
        /// Un valor desconocido cae en Herramientas, igual que el antiguo "default" de los switch.
        /// </summary>
        public static ClaseCadete ParseClase(string texto)
        {
            switch (Normalizar(texto))
            {
                case "FISICO": return ClaseCadete.Fisico;
                case "ARMAMENTO": return ClaseCadete.Armamento;
                case "MANA": return ClaseCadete.Mana;
                default: return ClaseCadete.Herramientas;
            }
        }

        /// <summary>Por ahora solo la clase Fisico puede ejecutar el dash por doble pulsacion.</summary>
        public static bool PuedeDash(this ClaseCadete clase)
        {
            return clase == ClaseCadete.Fisico;
        }

        /// <summary>Fisico y Mana pueden hacer la picada aerea (saltar + S + J): ataque de area hacia abajo.</summary>
        public static bool PuedePicada(this ClaseCadete clase)
        {
            return clase == ClaseCadete.Fisico || clase == ClaseCadete.Mana;
        }

        /// <summary>Armamento, Mana y Herramientas atacan a distancia (Fisico es cuerpo a cuerpo).</summary>
        public static bool AtacaADistancia(this ClaseCadete clase)
        {
            return clase == ClaseCadete.Armamento || clase == ClaseCadete.Mana || clase == ClaseCadete.Herramientas;
        }

        internal static string Normalizar(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return "";

            var sb = new StringBuilder(texto.Length);
            foreach (char c in texto.Trim().Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToUpperInvariant(c));
            return sb.ToString();
        }
    }

    // ------------------------------------------------------------------
    //  ELEMENTOS DE LOS SLIMES
    // ------------------------------------------------------------------

    public enum EfectoEnemigo { Ninguno, Liquido, Fuego, Veneno, Electricidad, Roca, Vapor }

    /// <summary>Ajustes de combate en tiempo real que aporta cada elemento.</summary>
    public sealed class PropiedadesEfecto
    {
        /// <summary>Multiplica el dano que el slime recibe del jugador.</summary>
        public float MultDanioRecibido { get; }
        /// <summary>Multiplica el dano de contacto que el slime inflige.</summary>
        public float MultDanioContacto { get; }
        /// <summary>Dano plano extra por contacto (veneno, vapor).</summary>
        public int DanioExtraContacto { get; }
        /// <summary>Multiplica la velocidad de persecucion.</summary>
        public float MultVelocidad { get; }
        /// <summary>Multiplica la vida con la que nace el slime.</summary>
        public float MultVida { get; }
        /// <summary>Ticks que queda aturdido el cadete al recibir el contacto (electricidad).</summary>
        public int TicksAturdir { get; }

        internal PropiedadesEfecto(float danioRecibido, float danioContacto, int danioExtra, float velocidad, float vida, int aturdir)
        {
            MultDanioRecibido = danioRecibido;
            MultDanioContacto = danioContacto;
            DanioExtraContacto = danioExtra;
            MultVelocidad = velocidad;
            MultVida = vida;
            TicksAturdir = aturdir;
        }
    }

    public static class EfectoExt
    {
        static readonly PropiedadesEfecto PNinguno = new PropiedadesEfecto(1.00f, 1.00f, 0, 1.00f, 1.00f, 0);
        static readonly PropiedadesEfecto PLiquido = new PropiedadesEfecto(0.70f, 1.00f, 0, 1.00f, 1.00f, 0);  // reduce el dano de tus ataques
        static readonly PropiedadesEfecto PFuego = new PropiedadesEfecto(1.00f, 1.15f, 0, 1.00f, 1.00f, 0);  // golpea mas fuerte
        static readonly PropiedadesEfecto PVeneno = new PropiedadesEfecto(0.95f, 1.00f, 5, 1.00f, 1.00f, 0);  // drena vida extra
        static readonly PropiedadesEfecto PElectricidad = new PropiedadesEfecto(1.00f, 1.00f, 0, 1.25f, 0.90f, 8);  // rapido, aturde brevemente
        static readonly PropiedadesEfecto PRoca = new PropiedadesEfecto(0.60f, 1.20f, 0, 0.70f, 1.50f, 0);  // lento, blindado y resistente
        static readonly PropiedadesEfecto PVapor = new PropiedadesEfecto(0.85f, 1.00f, 3, 1.40f, 0.80f, 0);  // muy rapido, fragil, quema

        public static PropiedadesEfecto Propiedades(this EfectoEnemigo efecto)
        {
            switch (efecto)
            {
                case EfectoEnemigo.Liquido: return PLiquido;
                case EfectoEnemigo.Fuego: return PFuego;
                case EfectoEnemigo.Veneno: return PVeneno;
                case EfectoEnemigo.Electricidad: return PElectricidad;
                case EfectoEnemigo.Roca: return PRoca;
                case EfectoEnemigo.Vapor: return PVapor;
                default: return PNinguno;
            }
        }

        /// <summary>Codigo estable para base de datos y misiones ("LIQUIDO", "ELECTRICIDAD"...).</summary>
        public static string Codigo(this EfectoEnemigo efecto)
        {
            return efecto.ToString().ToUpperInvariant();
        }

        // ---- Proyectiles y charcos de los slimes, por elemento ----
        public static int DanioBola(this EfectoEnemigo e)
        {
            switch (e)
            {
                case EfectoEnemigo.Liquido: return 5;
                case EfectoEnemigo.Fuego: return 8;
                case EfectoEnemigo.Veneno: return 5;
                case EfectoEnemigo.Electricidad: return 6;
                case EfectoEnemigo.Roca: return 9;
                case EfectoEnemigo.Vapor: return 4;
                default: return 6;
            }
        }

        public static float VelBola(this EfectoEnemigo e)
        {
            switch (e)
            {
                case EfectoEnemigo.Liquido: return 4.5f;
                case EfectoEnemigo.Fuego: return 5.5f;
                case EfectoEnemigo.Veneno: return 4.0f;
                case EfectoEnemigo.Electricidad: return 8.0f;
                case EfectoEnemigo.Roca: return 3.5f;
                case EfectoEnemigo.Vapor: return 6.5f;
                default: return 5.0f;
            }
        }

        /// <summary>Dano que hace el charco cada vez que golpea (cada ~24 ticks mientras pisas).</summary>
        public static int DanioCharco(this EfectoEnemigo e)
        {
            switch (e)
            {
                case EfectoEnemigo.Liquido: return 2;
                case EfectoEnemigo.Fuego: return 4;
                case EfectoEnemigo.Veneno: return 3;
                case EfectoEnemigo.Electricidad: return 3;
                case EfectoEnemigo.Roca: return 3;
                case EfectoEnemigo.Vapor: return 2;
                default: return 0;
            }
        }

        // Orden de columnas: Liquido, Fuego, Veneno, Electricidad, Roca, Vapor. Filas: Fisico, Armamento, Mana, Herramientas.
        // Dano que el CADETE RECIBE de cada elemento segun su clase (se suma a las propiedades base del elemento).
        static readonly float[][] RecibidoPorClase =
        {
            new[] { 1.00f, 1.20f, 0.90f, 1.00f, 0.80f, 1.10f },   // Fisico: aguanta roca, sufre quemaduras
            new[] { 0.90f, 1.00f, 1.00f, 1.30f, 0.90f, 1.10f },   // Armamento: metal conduce la electricidad
            new[] { 0.85f, 1.15f, 0.80f, 1.00f, 1.20f, 0.90f },   // Mana: resiste veneno y agua, debil a roca
            new[] { 1.30f, 1.10f, 1.20f, 1.40f, 1.00f, 1.20f }    // Herramientas: la tecnologia sufre con agua y electricidad
        };

        // Dano que el CADETE INFLIGE a cada elemento segun su clase (se multiplica con la resistencia propia del slime).
        static readonly float[][] InfligidoPorClase =
        {
            new[] { 1.00f, 0.90f, 1.10f, 1.00f, 0.85f, 1.20f },
            new[] { 1.10f, 1.00f, 1.00f, 1.15f, 1.00f, 0.90f },
            new[] { 1.30f, 1.00f, 1.20f, 1.00f, 1.10f, 1.00f },
            new[] { 1.00f, 1.00f, 1.00f, 0.80f, 1.20f, 1.10f }
        };

        static float Mult(float[][] tabla, EfectoEnemigo e, ClaseCadete clase)
        {
            int i = (int)e - 1;
            return i < 0 ? 1f : tabla[(int)clase][i];
        }

        public static float MultRecibidoPor(this EfectoEnemigo e, ClaseCadete clase) { return Mult(RecibidoPorClase, e, clase); }
        public static float MultInfligidoA(this EfectoEnemigo e, ClaseCadete clase) { return Mult(InfligidoPorClase, e, clase); }

        public static EfectoEnemigo ParseEfecto(string texto)
        {
            EfectoEnemigo resultado;
            return Enum.TryParse(ClaseExt.Normalizar(texto), true, out resultado) ? resultado : EfectoEnemigo.Ninguno;
        }
    }

    // ------------------------------------------------------------------
    //  CADETE
    // ------------------------------------------------------------------

    public class Cadete
    {
        public const int VidaMaxima = 100;
        public const int EnergiaMaxima = 100;
        public const int EstabilidadMaxima = 100;
        public const int PoderMaximo = 100;
        public const int CuraBotiquin = 25;
        public const int XpPorNivel = 100;

        public string Nombre { get; }
        public int Energia { get; private set; } = EnergiaMaxima;
        public int Estabilidad { get; private set; } = EstabilidadMaxima;
        public int Vida { get; private set; } = VidaMaxima;
        public int Poder { get; private set; }
        public int Experiencia { get; private set; }
        public int Recursos { get; private set; }
        public int TurnosCapacidad { get; private set; }
        public int Nivel => Experiencia / XpPorNivel + 1;
        public bool CapacidadActiva => TurnosCapacidad > 0;
        public bool VidaCompleta => Vida >= VidaMaxima;

        public Cadete(string nombre)
        {
            Nombre = nombre;
        }

        public void RecuperarVida(int c) { Vida = Math.Min(VidaMaxima, Vida + c); }
        public void RecibirDanio(int c) { Vida = Math.Max(0, Vida - c); }
        public void GanarPoder(int c) { Poder = Math.Min(PoderMaximo, Poder + c); }
        public void ConsumirPoder(int c) { Poder = Math.Max(0, Poder - c); }
        public void GanarExperiencia(int c) { Experiencia += c; }
        public void RecolectarRecurso() { Recursos++; }
        public bool GastarRecurso()
        {
            if (Recursos <= 0) return false;
            Recursos--;
            return true;
        }
        public void ActivarCapacidad(int turnos) { TurnosCapacidad = turnos; }

        public void Restaurar(int energia, int estabilidad, int vida, int poder, int experiencia, int recursos, int turnosCapacidad)
        {
            Energia = energia;
            Estabilidad = estabilidad;
            Vida = vida;
            Poder = poder;
            Experiencia = experiencia;
            Recursos = recursos;
            TurnosCapacidad = turnosCapacidad;
        }

        public bool DescontarTurnoCapacidad()
        {
            if (TurnosCapacidad <= 0) return false;
            TurnosCapacidad--;
            return TurnosCapacidad == 0;
        }
    }

    // ------------------------------------------------------------------
    //  MISIONES
    // ------------------------------------------------------------------

    public class Mision
    {
        public string Nombre { get; }
        public string Descripcion { get; }
        public EfectoEnemigo TipoEnemigo { get; }
        public string Consejo { get; }
        public int RecompensaPoder { get; }
        public int RecompensaXp { get; }
        public bool ObjetivoCumplido { get; private set; }
        public bool Completada { get; private set; }

        public Mision(string nombre, string descripcion, EfectoEnemigo tipo, string consejo, int poder, int xp)
        {
            Nombre = nombre;
            Descripcion = descripcion;
            TipoEnemigo = tipo;
            Consejo = consejo;
            RecompensaPoder = poder;
            RecompensaXp = xp;
        }

        public void MarcarObjetivo() { ObjetivoCumplido = true; }
        public void MarcarCompletada() { Completada = true; }
    }

    // ------------------------------------------------------------------
    //  BALANCE (valores que antes estaban repartidos como numeros magicos)
    // ------------------------------------------------------------------

    public static class Balance
    {
        public const int DanioEspada = 12;            // golpe cuerpo a cuerpo
        public const int DanioProyectilMana = 15;
        public const int DanioProyectilArmamento = 16;
        public const int DanioDash = 18;              // golpe del dash (Fisico)

        public const int DanioProyectilHerramienta = 11;
        public const int TicksCargaCompleta = 38;     // ticks manteniendo J para el ataque cargado (~1.2 s)
        public const int TicksCargaVisible = 8;       // desde aqui se ve el aura de carga
        public const int DanioCargadoFisico = 42;
        public const int DanioCargadoMana = 40;
        public const int DanioCargadoArmamento = 42;
        public const int DanioCargadoRayo = 55;
        public const int DanioPicada = 32;            // ataque de area en picada (Fisico y Mana)
        public const float RadioPicada = 100f;

        public const int VidaSlimeBase = 25;          // + peligro del nodo * VidaSlimePorPeligro
        public const int VidaSlimePorPeligro = 10;
        public const int VidaJefe = 140;
        public const int VidaEscolta = 40;

        public const int DanioContactoSlime = 6;
        public const int DanioContactoJefe = 14;
        public const int DanioContactoIris = 20;

        public const int XpSlime = 20;
        public const int XpJefe = 100;
        public const int PoderPorSlime = 5;           // Poder que gana el cadete por cada slime derrotado (no jefe)
        public const double ProbBotiquinSlime = 0.25; // probabilidad de que un slime suelte un botiquin

        /// <summary>Fraccion superior del campo que queda fuera de juego (cielo y fondo lejano); el cadete solo camina por debajo.</summary>
        public const float FraccionHorizonte = 0.40f;

        // Guardian del Nucleo (jefe pre-final de Genesis)
        public const int VidaGuardian = 110;
        public const int DanioEmbestidaGuardian = 22;
        public const int DanioOndaGuardian = 16;
        public const int HitstopMuerteJefe = 8;
        public const int DuracionMuerteJefe = 90;     // ticks de animacion de muerte del jefe
        public const int DuracionMuerteCadete = 75;   // ticks de animacion antes de la pantalla final

        public const int HitstopGolpe = 1;            // frames de congelacion logica
        public const int HitstopDash = 2;
        public const int VentanaDobleToqueMs = 220;
    }
}