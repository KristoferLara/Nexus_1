using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace WinForms
{
    public static class Idiomas
    {
        static readonly Dictionary<string, Dictionary<string, string>> diccionarios = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        static List<string> disponibles = new List<string> { "es" };
        public static string Actual { get; private set; } = "es";

        static Idiomas()
        {
            Recargar();
        }

        public static void Recargar()
        {
            diccionarios.Clear();
            string carpeta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Idiomas");

            if (!Directory.Exists(carpeta)) return;

            foreach (string archivo in Directory.GetFiles(carpeta, "*.json"))
            {
                try
                {
                    string codigo = Path.GetFileNameWithoutExtension(archivo).ToLowerInvariant();
                    string json = File.ReadAllText(archivo);
                    var datos = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                    if (datos != null)
                        diccionarios[codigo] = datos;
                }
                catch { }
            }

            if (diccionarios.Count > 0)
            {
                disponibles = diccionarios.Keys.OrderBy(k => k).ToList();
                if (!diccionarios.ContainsKey(Actual))
                    Actual = diccionarios.ContainsKey("es") ? "es" : disponibles[0];
            }
        }

        public static void Siguiente()
        {
            if (disponibles.Count <= 1) return;
            int idx = disponibles.IndexOf(Actual);
            Actual = disponibles[(idx + 1) % disponibles.Count];
        }

        public static string T(string clave)
        {
            if (diccionarios.TryGetValue(Actual, out var mapa) && mapa.TryGetValue(clave, out string valor))
                return valor;

            // Respaldo en español si falta una traducción en otro idioma
            if (Actual != "es" && diccionarios.TryGetValue("es", out var respaldo) && respaldo.TryGetValue(clave, out string valorEs))
                return valorEs;

            return clave;
        }
    }
}
