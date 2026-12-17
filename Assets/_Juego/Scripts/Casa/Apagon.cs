using System.Collections.Generic;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Con la luz cortada la casa queda negra de verdad: baja la luz "de relleno" que ayuda a ver de noche.
    /// Sólo queda lo que tiene un motivo: la luna en las ventanas, los rayos, las velas y la linterna.
    /// </summary>
    public class Apagon : MonoBehaviour
    {
        const float Fill = 0.36f, Ambient = 0.85f;
        static Apagon current;
        readonly Dictionary<Light, float> before = new();
        Color ambient;

        public static void Set(bool dark)
        {
            if (dark == (current != null)) return;
            if (dark)
            {
                current = new GameObject("Apagon").AddComponent<Apagon>();
                current.ambient = RenderSettings.ambientLight;
                RenderSettings.ambientLight *= Ambient;
                foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
                {
                    if (!l.name.StartsWith("Relleno_") || l.name.StartsWith("Relleno_Ventana_")) continue;
                    current.before[l] = l.intensity;
                    l.intensity *= Fill;
                }
                return;
            }
            RenderSettings.ambientLight = current.ambient;
            foreach (var kv in current.before) if (kv.Key != null) kv.Key.intensity = kv.Value;
            Destroy(current.gameObject);
            current = null;
        }
    }
}
