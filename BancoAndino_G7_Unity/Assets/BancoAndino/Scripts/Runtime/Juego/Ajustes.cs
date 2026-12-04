using System;
using UnityEngine;

namespace BancoAndino
{
    /// <summary>Capas físicas usadas por los raycasts de exploración.</summary>
    public static class Capas
    {
        public const int Navegacion = 8;
        public const int Interactivo = 9;
        public const int Obstaculo = 10;
        /// <summary>Muebles: bloquean el paso, pero un toque puede alcanzar lo que está apoyado sobre ellos.</summary>
        public const int Mueble = 11;

        public static int MascaraNavegacion => 1 << Navegacion;
        public static int MascaraInteractivo => 1 << Interactivo;
        /// <summary>Lo que bloquea la vista y el paso: paredes, puertas, muebles (Default incluido).</summary>
        public static int MascaraObstaculos => (1 << Obstaculo) | (1 << Mueble) | 1;
        /// <summary>Lo que tapa la vista de un toque: paredes, puertas y estructuras (no los muebles).</summary>
        public static int MascaraParedes => (1 << Obstaculo) | 1;
        /// <summary>Lo que puede recibir un toque en el mundo.</summary>
        public static int MascaraToque => MascaraNavegacion | MascaraInteractivo | MascaraObstaculos;
    }

    /// <summary>Preferencias del jugador guardadas en PlayerPrefs (independientes de la partida).</summary>
    public static class Ajustes
    {
        public static event Action Cambio;

        static float F(string k, float d) { try { return PlayerPrefs.GetFloat("BA." + k, d); } catch { return d; } }
        static void W(string k, float v) { try { PlayerPrefs.SetFloat("BA." + k, v); PlayerPrefs.Save(); } catch { } Cambio?.Invoke(); }

        public static float VolumenGeneral { get => F("volGeneral", 0.8f); set => W("volGeneral", Mathf.Clamp01(value)); }
        public static float VolumenMusica { get => F("volMusica", 0.35f); set => W("volMusica", Mathf.Clamp01(value)); }
        public static float VolumenAmbiente { get => F("volAmbiente", 0.6f); set => W("volAmbiente", Mathf.Clamp01(value)); }
        public static float VolumenEfectos { get => F("volEfectos", 0.8f); set => W("volEfectos", Mathf.Clamp01(value)); }
        public static bool Silencio { get => F("silencio", 0f) > 0.5f; set => W("silencio", value ? 1f : 0f); }
        /// <summary>Multiplicador de sensibilidad de la cámara (0,3 a 2).</summary>
        public static float Sensibilidad { get => F("sensibilidad", 1f); set => W("sensibilidad", Mathf.Clamp(value, 0.3f, 2f)); }
        /// <summary>true = fundido breve en vez de desplazamiento suave (reduce mareos).</summary>
        public static bool TransicionFundido { get => F("fundido", 0f) > 0.5f; set => W("fundido", value ? 1f : 0f); }
        public static bool Subtitulos { get => F("subtitulos", 1f) > 0.5f; set => W("subtitulos", value ? 1f : 0f); }
        /// <summary>Volumen del narrador (la música y el ambiente bajan solos mientras habla).</summary>
        public static float VolumenVoz { get => F("volVoz", 1f); set => W("volVoz", Mathf.Clamp01(value)); }
        public static bool SubtitulosNarracion { get => F("subNarracion", 1f) > 0.5f; set => W("subNarracion", value ? 1f : 0f); }
        public static bool GuiaNarrada { get => F("guiaNarrada", 1f) > 0.5f; set => W("guiaNarrada", value ? 1f : 0f); }
        public static bool InvertirY { get => F("invertirY", 0f) > 0.5f; set => W("invertirY", value ? 1f : 0f); }
    }
}
