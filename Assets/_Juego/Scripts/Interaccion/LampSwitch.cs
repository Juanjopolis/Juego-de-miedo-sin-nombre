using System.Collections;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// La lamparita de la mesa de luz: luz cálida muy débil, con un titileo suave.
    /// A las 2:30 se quema y no se reemplaza.
    /// </summary>
    public class LampSwitch : Interactable
    {
        public Light lampLight;
        [Tooltip("La pantalla/foco de la lámpara, para que brille cuando está prendida.")]
        public Renderer bulbRenderer;
        public bool isOn;

        [Header("Estado")]
        public bool burned;
        [Tooltip("Si es false, Luis no la quiere tocar todavía (con un motivo).")]
        public bool usable = true;
        public string notUsableThought = "Si prendo la luz no me duermo más.";

        [Header("Titileo")]
        public float flickerAmount = 0.06f;
        public float flickerSpeed = 7f;

        [Header("Cadenita")]
        [Tooltip("La cadenita de la que se tira: baja y vuelve, y queda hamacándose.")]
        public Transform chain;
        float pulledAt = -9f;
        Vector3 chainHome;

        float baseIntensity;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        Color emissionOn;
        bool flickeringOut;

        void Awake()
        {
            baseIntensity = lampLight.intensity;
            if (chain != null) chainHome = chain.localPosition;
            if (bulbRenderer != null) emissionOn = bulbRenderer.sharedMaterial.GetColor(EmissionColor);
            Apply();
        }

        public override string Prompt => burned ? "Lamparita (quemada)" : isOn ? "Apagar lamparita" : "Prender lamparita";

        public override void Interact(PlayerController player)
        {
            GameAudio.PlayAt(SynthSounds.Get("click"), transform.position, SoundCategory.Efectos, 0.5f);
            pulledAt = Time.time;
            if (burned) { Subtitles.Comment("Se quemó. No hay otro foco en toda la casa."); return; }
            if (!usable && !isOn) { Subtitles.Comment(notUsableThought); return; }
            SetOn(!isOn);
        }

        public void SetOn(bool on)
        {
            isOn = on && !burned;
            Apply();
        }

        public void SetBurnedInstant()
        {
            burned = true;
            isOn = false;
            Apply();
        }

        /// <summary>Titila unos segundos y se quema.</summary>
        public IEnumerator BurnOut()
        {
            flickeringOut = true;
            float[] pattern = { 0.12f, 0.08f, 0.3f, 0.05f, 0.6f, 0.04f, 0.1f, 0.04f, 0.25f };
            for (int i = 0; i < pattern.Length; i++)
            {
                lampLight.enabled = i % 2 == 1;
                SetEmission(i % 2 == 1);
                yield return new WaitForSeconds(pattern[i]);
            }
            GameAudio.PlayAt(SynthSounds.Get("foco_quemado"), transform.position, SoundCategory.Efectos, 0.9f);
            flickeringOut = false;
            SetBurnedInstant();
        }

        void Update()
        {
            float t = Time.time - pulledAt;
            if (chain != null && t < 2.5f)
            {
                chain.localPosition = chainHome + Vector3.down * (0.028f * Mathf.Clamp01(Mathf.Min(t / 0.07f, (0.26f - t) / 0.14f)));
                chain.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 11f) * 14f * Mathf.Clamp01(1f - t / 2.4f));
            }
            if (!isOn || flickeringOut) return;
            float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, 0.37f) - 0.5f;
            lampLight.intensity = baseIntensity * (1f + noise * 2f * flickerAmount);
        }

        void Apply()
        {
            lampLight.enabled = isOn;
            SetEmission(isOn);
        }

        void SetEmission(bool on)
        {
            if (bulbRenderer == null) return;
            var block = new MaterialPropertyBlock();
            bulbRenderer.GetPropertyBlock(block);
            block.SetColor(EmissionColor, on ? emissionOn : Color.black);
            bulbRenderer.SetPropertyBlock(block);
        }
    }
}
