using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Reloj de la noche (versión prototipo). Más adelante lo reemplaza el NightDirector,
    /// que hace saltar la hora con cada evento. Por ahora corre solo y despacio.
    /// </summary>
    public class NightClock : MonoBehaviour
    {
        public static NightClock Instance { get; private set; }

        [Tooltip("Hora de arranque (0-23).")]
        public int startHour = 23;
        public int startMinute = 0;
        [Tooltip("Cuántos segundos reales dura un minuto de la noche.")]
        public float secondsPerGameMinute = 15f;

        float elapsedGameMinutes;

        void Awake()
        {
            Instance = this;
        }

        void Update()
        {
            elapsedGameMinutes += Time.deltaTime / Mathf.Max(0.01f, secondsPerGameMinute);
        }

        /// <summary>Minutos desde la medianoche (0..1439).</summary>
        public int TotalMinutes => ((startHour * 60 + startMinute + Mathf.FloorToInt(elapsedGameMinutes)) % 1440 + 1440) % 1440;

        public int Hour => TotalMinutes / 60;
        public int Minute => TotalMinutes % 60;

        public string Formatted => $"{Hour:00}:{Minute:00}";

        /// <summary>Para el menú de desarrollo: saltar a una hora.</summary>
        public void JumpTo(int hour, int minute)
        {
            startHour = hour;
            startMinute = minute;
            elapsedGameMinutes = 0f;
        }
    }
}
