using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Una pantalla o un led prendido: si se corta la luz, se apaga.</summary>
    public class PoweredGlow : MonoBehaviour
    {
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        Renderer rend;
        bool on = true;

        void Awake() => rend = GetComponent<Renderer>();

        void Update()
        {
            if (LightSwitch.PowerOn == on) return;
            on = LightSwitch.PowerOn;
            if (on) { rend.SetPropertyBlock(null); return; }
            var b = new MaterialPropertyBlock();
            b.SetColor(Emission, Color.black);
            rend.SetPropertyBlock(b);
        }
    }
}
