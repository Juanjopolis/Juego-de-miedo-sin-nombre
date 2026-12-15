using UnityEngine;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// El celular de mamá en el final alternativo: queda prendido arriba de la mesa con el chat del papá.
    /// Luis no lo agarra, sólo lo ve. El chat habla del papá que no viene; la llamada, de lo que le pasa a Luis.
    /// </summary>
    public class MomPhoneChat : MonoBehaviour
    {
        const float W = 680, H = 1420;
        Text status;

        /// <summary>Arma la pantalla arriba del celular acostado en la mesa. "top" es hacia dónde apunta la parte de arriba.</summary>
        public static MomPhoneChat Create(Vector3 phoneCenter, Vector3 top)
        {
            var go = new GameObject("Chat_Mama");
            go.transform.SetPositionAndRotation(phoneCenter + Vector3.up * 0.0056f, Quaternion.LookRotation(Vector3.down, top));
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = new Vector2(W, H);
            go.transform.localScale = Vector3.one * 0.0001f;
            var chat = go.AddComponent<MomPhoneChat>();
            chat.Build();
            return chat;
        }

        public void Typing(bool on) => status.text = on ? "escribiendo..." : "en línea";

        void Build()
        {
            Box(Vector2.zero, new Vector2(W, H), new Color(0.05f, 0.07f, 0.09f));
            Box(new Vector2(0, H / 2 - 95), new Vector2(W, 190), new Color(0.11f, 0.15f, 0.18f));
            Label("Papá de Lu", 54, new Vector2(20, H / 2 - 65), new Vector2(W - 80, 70), Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            status = Label("", 38, new Vector2(20, H / 2 - 135), new Vector2(W - 80, 60), new Color(0.6f, 0.68f, 0.7f), TextAnchor.MiddleLeft);
            Typing(false);

            float y = H / 2 - 250;
            Day("JUEVES", ref y);
            Bubble("Luis preguntó si venís el sábado", 2, true, ref y);
            Bubble("No llego, tengo laburo", 1, false, ref y);
            Day("AYER", ref y);
            Bubble("Te estuvo esperando", 1, true, ref y);
            Bubble("Llamalo aunque sea 5 minutos", 2, true, ref y);
            Bubble("Te extraña, aunque no lo diga", 2, true, ref y);
            Label("Visto", 36, new Vector2(0, y - 10), new Vector2(W - 60, 50), new Color(0.6f, 0.68f, 0.7f), TextAnchor.MiddleRight);

            // Lágrimas de mamá sobre el vidrio
            Drop(new Vector2(-215, -60), 74);
            Drop(new Vector2(-250, -330), 46);
            Drop(new Vector2(60, -540), 92);
        }

        void Day(string text, ref float y)
        {
            Label(text, 34, new Vector2(0, y), new Vector2(W, 50), new Color(0.5f, 0.57f, 0.6f), TextAnchor.MiddleCenter);
            y -= 45;
        }

        void Bubble(string text, int lines, bool mine, ref float y)
        {
            float h = 40 + lines * 56, w = 520;
            var pos = new Vector2(mine ? W / 2 - w / 2 - 24 : -W / 2 + w / 2 + 24, y - h / 2);
            Box(pos, new Vector2(w, h), mine ? new Color(0.03f, 0.28f, 0.24f) : new Color(0.14f, 0.18f, 0.21f));
            Label(text, 46, pos, new Vector2(w - 44, h), new Color(0.92f, 0.94f, 0.94f), TextAnchor.MiddleLeft);
            y -= h + 22;
        }

        void Drop(Vector2 pos, float size)
        {
            Circle(pos, size, new Color(0.7f, 0.85f, 0.95f, 0.16f));
            Circle(pos + new Vector2(size * 0.03f, size * 0.05f), size * 0.88f, new Color(0.02f, 0.04f, 0.06f, 0.55f));
            Circle(pos + new Vector2(-size * 0.2f, size * 0.24f), size * 0.13f, new Color(1f, 1f, 1f, 0.7f));
        }

        Image Box(Vector2 pos, Vector2 size, Color color)
        {
            var img = UIKit.Rect("Caja", transform).gameObject.AddComponent<Image>();
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = size;
            img.color = color;
            return img;
        }

        void Circle(Vector2 pos, float size, Color color) => Box(pos, new Vector2(size, size), color).sprite = CircleSprite;

        Text Label(string text, int size, Vector2 pos, Vector2 box, Color color, TextAnchor align, FontStyle style = FontStyle.Normal)
        {
            var t = UIKit.Label(transform, text, size, align, color, style);
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = box;
            return t;
        }

        static Sprite circle;
        static Sprite CircleSprite
        {
            get
            {
                if (circle != null) return circle;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = new Vector2(x - 31.5f, y - 31.5f).magnitude;
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31f - d)));
                    }
                tex.Apply();
                return circle = Sprite.Create(tex, new Rect(0, 0, n, n), Vector2.one * 0.5f);
            }
        }
    }
}
