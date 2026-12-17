using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Velador de enchufe: alumbra apenas el pasillo y la escalera toda la noche. Si se corta la luz, se muere con ella.</summary>
    public class NightLight : MonoBehaviour
    {
        public Light lamp;
        public Renderer shade;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        bool? lit;

        void Update()
        {
            bool on = LightSwitch.PowerOn;
            if (lit == on) return;
            lit = on;
            lamp.enabled = on;
            var b = new MaterialPropertyBlock();
            b.SetColor(EmissionColor, on ? new Color(1f, 0.55f, 0.2f) * 1.4f : Color.black);
            shade.SetPropertyBlock(b);
        }
    }
}
