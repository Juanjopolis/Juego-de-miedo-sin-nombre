using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Luces del arbolito: cuatro colores que se prenden y se apagan de a poco, por turnos. Sin luz, se apagan.</summary>
    public class TreeLights : MonoBehaviour
    {
        public Renderer[] bulbs;
        public Light glow;
        public float period = 3.2f;

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly Color[] Colors = { new(1f, 0.12f, 0.06f), new(0.1f, 0.9f, 0.2f), new(1f, 0.6f, 0.1f), new(0.12f, 0.3f, 1f) };
        MaterialPropertyBlock[] blocks;
        float power = 1f, glowBase;

        void Awake()
        {
            glowBase = glow.intensity;
            blocks = new MaterialPropertyBlock[4];
            for (int i = 0; i < 4; i++) blocks[i] = new MaterialPropertyBlock();
        }

        void OnEnable() => power = LightSwitch.PowerOn ? 1f : 0f;

        void Update()
        {
            power = LightSwitch.PowerOn ? Mathf.MoveTowards(power, 1f, Time.deltaTime * 2f) : 0f;
            Color sum = Color.black;
            for (int c = 0; c < 4; c++)
            {
                float k = Mathf.Pow(Mathf.Clamp01(0.5f + 0.75f * Mathf.Sin((Time.time / period + c * 0.25f) * Mathf.PI * 2f)), 1.5f) * power;
                blocks[c].SetColor(EmissionColor, Colors[c] * (k * 5f));
                sum += Colors[c] * k;
            }
            for (int i = 0; i < bulbs.Length; i++) bulbs[i].SetPropertyBlock(blocks[i % 4]);
            glow.enabled = power > 0f;
            float m = Mathf.Max(0.01f, sum.maxColorComponent);
            glow.color = Color.Lerp(new Color(1f, 0.7f, 0.5f), sum / m, 0.5f);
            glow.intensity = glowBase * Mathf.Clamp01(m);
        }
    }
}
