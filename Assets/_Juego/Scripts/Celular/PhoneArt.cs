using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>Los dibujitos de la pantalla del celular (globos, corazones, íconos), hechos por código: blancos, se tiñen con el color.</summary>
    public static class PhoneArt
    {
        static readonly Dictionary<string, Sprite> made = new();

        static Sprite Make(string name, int size, Func<float, float, float> dist, Vector4 border = default)
        {
            if (made.TryGetValue(name, out var s) && s != null) return s;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Distancia al borde en pixeles (negativa adentro): da el suavizado
                    float d = dist((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f) * size * 0.5f;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255f));
                }
            t.SetPixels32(px);
            t.Apply();
            return made[name] = Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        static float Box(float x, float y, float cx, float cy, float w, float h, float r)
        {
            float dx = Mathf.Abs(x - cx) - w + r, dy = Mathf.Abs(y - cy) - h + r;
            return Mathf.Min(Mathf.Max(dx, dy), 0f) + new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude - r;
        }
        static float Seg(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            Vector2 p = new(x - ax, y - ay), b = new(bx - ax, by - ay);
            return (p - b * Mathf.Clamp01(Vector2.Dot(p, b) / b.sqrMagnitude)).magnitude - r;
        }
        static float Min(params float[] v) => Mathf.Min(v);

        /// <summary>Rectángulo de puntas redondas: se estira sin deformarse.</summary>
        public static Sprite Rounded => Make("redondo", 96, (x, y) => Box(x, y, 0, 0, 1f, 1f, 0.62f), Vector4.one * 32f);
        public static Sprite Circle => Make("circulo", 96, (x, y) => new Vector2(x, y).magnitude - 0.98f);
        public static Sprite Play => Make("play", 64, (x, y) => Mathf.Max(-0.55f - x, Mathf.Abs(y) * 0.87f + x * 0.5f - 0.42f));
        public static Sprite Heart => Make("corazon", 96, (x, y) =>
        {
            float ax = Mathf.Abs(x);
            float lobes = new Vector2(ax - 0.4f, y - 0.28f).magnitude - 0.47f;
            float tip = Mathf.Max(ax * 0.74f - y * 0.67f - 0.555f, y - 0.28f);
            return Mathf.Min(lobes, Mathf.Max(tip, -y - 0.9f));
        });
        public static Sprite Comment => Make("comentario", 96, (x, y) =>
        {
            float d = Mathf.Min(new Vector2(x, (y - 0.12f) * 1.12f).magnitude - 0.82f, Seg(x, y, -0.35f, -0.5f, -0.62f, -0.86f, 0.1f));
            foreach (float cx in new[] { -0.36f, 0f, 0.36f }) d = Mathf.Max(d, 0.1f - new Vector2(x - cx, y - 0.12f).magnitude);
            return d;
        });
        public static Sprite Share => Make("compartir", 96, (x, y) => Min(Seg(x, y, -0.75f, -0.55f, -0.35f, 0.1f, 0.15f), Seg(x, y, -0.35f, 0.1f, 0.25f, 0.2f, 0.17f),
            Mathf.Max(0.05f - x, Mathf.Abs(y - 0.2f) * 0.8f + x * 0.75f - 0.68f)));
        public static Sprite Note => Make("nota", 64, (x, y) => Min(new Vector2(x + 0.5f, (y + 0.6f) * 1.2f).magnitude - 0.3f, new Vector2(x - 0.4f, (y + 0.45f) * 1.2f).magnitude - 0.3f,
            Seg(x, y, -0.25f, -0.55f, -0.25f, 0.7f, 0.07f), Seg(x, y, 0.65f, -0.4f, 0.65f, 0.85f, 0.07f), Seg(x, y, -0.25f, 0.65f, 0.65f, 0.8f, 0.14f)));
        public static Sprite Torch => Make("linterna", 64, (x, y) => Min(Box(x, y, 0, -0.35f, 0.26f, 0.55f, 0.1f), Box(x, y, 0, 0.35f, 0.45f, 0.18f, 0.08f),
            Seg(x, y, 0, 0.7f, 0, 0.9f, 0.06f), Seg(x, y, -0.4f, 0.66f, -0.55f, 0.84f, 0.06f), Seg(x, y, 0.4f, 0.66f, 0.55f, 0.84f, 0.06f)));
        public static Sprite Thumb => Make("pulgar", 128, (x, y) => Min(Box(x, y, -0.66f, -0.3f, 0.2f, 0.5f, 0.08f), Box(x, y, 0.16f, -0.3f, 0.5f, 0.5f, 0.2f), Seg(x, y, -0.08f, 0f, 0.1f, 0.66f, 0.2f),
            Box(x, y, 0.36f, -0.02f, 0.42f, 0.15f, 0.14f), Box(x, y, 0.4f, -0.3f, 0.42f, 0.15f, 0.14f), Box(x, y, 0.34f, -0.58f, 0.4f, 0.15f, 0.14f)));
        public static Sprite Wifi => Make("wifi", 64, (x, y) =>
        {
            float r = new Vector2(x, y + 0.7f).magnitude, wedge = Mathf.Abs(x) * 0.75f - (y + 0.7f) * 0.66f;
            return Mathf.Max(wedge, Min(r - 0.2f, Mathf.Abs(r - 0.62f) - 0.11f, Mathf.Abs(r - 1.08f) - 0.11f));
        });

        // ---- Piezas para armar pantallas. Todo se ubica desde el centro del padre.
        public static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 pos, Vector2 size)
        {
            var rt = UIKit.Rect(name, parent);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var i = rt.gameObject.AddComponent<Image>();
            i.sprite = sprite; i.color = color; i.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero) i.type = Image.Type.Sliced;
            return i;
        }

        public static Text Txt(Transform parent, string text, int size, Vector2 pos, Vector2 box, TextAnchor align, Color color, FontStyle style = FontStyle.Normal)
        {
            var t = UIKit.Label(parent, text, size, align, color, style);
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = box;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            // Sombrita: sobre los videos claros si no, no se lee
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.55f); sh.effectDistance = new Vector2(2, -2);
            return t;
        }
    }
}
