using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace JuegoDeMiedo
{
    /// <summary>El "Brillo" de Opciones: aclara u oscurece sobre todo las sombras, sin quemar las luces.</summary>
    public class Brightness : MonoBehaviour
    {
        LiftGammaGain curve;
        float applied = -1f;

        void Start() => GetComponent<Volume>().profile.TryGet(out curve);

        void Update()
        {
            float b = GameSettings.Brightness;
            if (curve == null || Mathf.Approximately(b, applied)) return;
            applied = b;
            curve.gamma.Override(new Vector4(1f, 1f, 1f, Mathf.Lerp(-0.12f, 0.52f, b)));
        }
    }
}
