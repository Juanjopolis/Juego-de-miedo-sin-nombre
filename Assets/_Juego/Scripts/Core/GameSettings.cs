using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Opciones del jugador (volumen, mouse, subtítulos). Se guardan solas en la PC.
    /// Salvo el brillo, no hay opciones gráficas: el juego se ajusta una vez para la PC de Joaquín.
    /// </summary>
    public static class GameSettings
    {
        public static float MasterVolume { get => Get("vol_master", 0.9f); set => Set("vol_master", value); }
        public static float AmbienceVolume { get => Get("vol_ambiente", 0.9f); set => Set("vol_ambiente", value); }
        public static float EffectsVolume { get => Get("vol_efectos", 1f); set => Set("vol_efectos", value); }
        public static float VoiceVolume { get => Get("vol_voces", 1f); set => Set("vol_voces", value); }
        public static float MusicVolume { get => Get("vol_musica", 0.8f); set => Set("vol_musica", value); }

        /// <summary>Sensibilidad del mouse (0.02 a 0.25).</summary>
        public static float MouseSensitivity { get => Get("mouse_sens", 0.08f); set => Set("mouse_sens", value); }
        public static bool InvertY { get => PlayerPrefs.GetInt("mouse_invert", 0) == 1; set { PlayerPrefs.SetInt("mouse_invert", value ? 1 : 0); PlayerPrefs.Save(); } }

        /// <summary>0 chico, 1 mediano, 2 grande.</summary>
        public static int SubtitleSize { get => PlayerPrefs.GetInt("subs_size", 1); set { PlayerPrefs.SetInt("subs_size", value); PlayerPrefs.Save(); } }

        /// <summary>Brillo: 0 oscuro, 0.5 normal, 1 claro.</summary>
        public static float Brightness { get => Get("brillo", 0.5f); set => Set("brillo", value); }

        public static bool ShowObjectives { get => PlayerPrefs.GetInt("show_objectives", 1) == 1; set { PlayerPrefs.SetInt("show_objectives", value ? 1 : 0); PlayerPrefs.Save(); } }

        public static int SubtitleFontSize => SubtitleSize switch { 0 => 26, 2 => 40, _ => 32 };

        static float Get(string key, float def) => PlayerPrefs.GetFloat(key, def);

        static void Set(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
        }
    }
}
