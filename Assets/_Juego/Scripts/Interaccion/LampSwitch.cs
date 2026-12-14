using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// La lamparita de la mesa de luz: luz cálida muy débil, con un titileo suave.
    /// Más adelante (2:30) se va a quemar.
    /// </summary>
    public class LampSwitch : Interactable
    {
        public Light lampLight;
        [Tooltip("La pantalla/foco de la lámpara, para que brille cuando está prendida.")]
        public Renderer bulbRenderer;
        public bool isOn;

        [Header("Titileo")]
        public float flickerAmount = 0.06f;
        public float flickerSpeed = 7f;

        float baseIntensity;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        Color emissionOn;

        void Awake()
        {
            baseIntensity = lampLight.intensity;
            if (bulbRenderer != null)
            {
                emissionOn = bulbRenderer.sharedMaterial.GetColor(EmissionColor);
            }
            Apply();
        }

        public override string Prompt => isOn ? "Apagar lamparita" : "Prender lamparita";

        public override void Interact(PlayerController player)
        {
            isOn = !isOn;
            Apply();
        }

        void Update()
        {
            if (!isOn) return;
            float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, 0.37f) - 0.5f;
            lampLight.intensity = baseIntensity * (1f + noise * 2f * flickerAmount);
        }

        void Apply()
        {
            lampLight.enabled = isOn;
            if (bulbRenderer != null)
            {
                // Usamos un MaterialPropertyBlock para no modificar el material guardado.
                var block = new MaterialPropertyBlock();
                bulbRenderer.GetPropertyBlock(block);
                block.SetColor(EmissionColor, isOn ? emissionOn : Color.black);
                bulbRenderer.SetPropertyBlock(block);
            }
        }
    }
}
