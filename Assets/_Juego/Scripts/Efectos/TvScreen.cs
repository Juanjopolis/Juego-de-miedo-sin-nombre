using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// La imagen de la tele: una película vieja de tango que se mueve cuadro a cuadro e ilumina el living.
    /// Al apagarse se achica hasta un puntito, como las de antes.
    /// </summary>
    public class TvScreen : MonoBehaviour
    {
        public Renderer picture;
        public Light glow;
        public Texture2D[] frames;
        public float frameSeconds = 0.42f;

        static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap"), EmissionColor = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        Vector3 size;
        float glowBase, off = 1f, startedAt;
        bool on;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            size = picture.transform.localScale;
            glowBase = glow.intensity;
            picture.enabled = false;
            glow.enabled = false;
        }

        public void SetOn(bool value, bool instant = false)
        {
            if (value && !on) startedAt = Time.time;
            on = value;
            if (!on) off = instant || !picture.enabled ? 1f : 0f;
            if (!on && off >= 1f) { picture.enabled = false; glow.enabled = false; }
        }

        void Update()
        {
            if (!on && off >= 1f) return;
            float light;
            if (on)
            {
                float t = Time.time - startedAt;
                int f = Mathf.FloorToInt(t / frameSeconds) % frames.Length;
                // Proyector viejo: parpadeo y algún salto
                float flick = 0.86f + 0.14f * Mathf.PerlinNoise(Time.time * 14f, 0.3f) * 2f - (Mathf.PerlinNoise(Time.time * 2.3f, 7f) > 0.8f ? 0.25f : 0f);
                float open = Mathf.Clamp01(t / 0.18f);
                picture.enabled = true;
                picture.transform.localScale = new Vector3(size.x, size.y * Mathf.Max(0.02f, open), size.z);
                block.SetTexture(EmissionMap, frames[f]);
                block.SetColor(EmissionColor, new Color(0.86f, 0.93f, 1f) * (1.35f * flick));
                light = flick * (0.8f + 0.2f * Mathf.Sin(f * 2.1f));
            }
            else
            {
                off = Mathf.MoveTowards(off, 1f, Time.deltaTime / 0.4f);
                float y = Mathf.Clamp01(1f - off / 0.3f), x = Mathf.Clamp01(1f - (off - 0.3f) / 0.6f);
                picture.transform.localScale = new Vector3(size.x * Mathf.Max(0.004f, x), size.y * Mathf.Max(0.006f, y), size.z);
                block.SetTexture(EmissionMap, Texture2D.whiteTexture);
                block.SetColor(EmissionColor, Color.white * (4f * (1f - off)));
                light = (1f - off) * 0.5f;
                if (off >= 1f) { picture.enabled = false; glow.enabled = false; return; }
            }
            picture.SetPropertyBlock(block);
            glow.enabled = true;
            glow.intensity = glowBase * light;
        }
    }
}
