using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Reflejos de una pieza (piso encerado, espejo, metales). Se actualiza de a poco, así acompaña
    /// cuando se prenden o se apagan las luces, y sólo mientras la cámara está cerca.
    /// </summary>
    [RequireComponent(typeof(ReflectionProbe))]
    public class LiveProbe : MonoBehaviour
    {
        public float interval = 0.7f;
        ReflectionProbe probe;
        float next;

        void Awake()
        {
            QualitySettings.realtimeReflectionProbes = true;
            probe = GetComponent<ReflectionProbe>();
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            var cam = Camera.main;
            if (cam == null) return;
            var b = probe.bounds;
            b.Expand(3f);
            if (!b.Contains(cam.transform.position)) return;
            next = Time.unscaledTime + interval;
            probe.RenderProbe();
        }
    }
}
