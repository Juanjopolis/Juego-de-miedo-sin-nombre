using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Ayudas para armar la interfaz por código (menús, subtítulos, pantallas negras).
    /// Estilo: sobrio, texto blanco sobre negro, sin adornos.
    /// </summary>
    public static class UIKit
    {
        public static readonly Color TextColor = new(0.92f, 0.9f, 0.86f);
        public static readonly Color DimText = new(0.6f, 0.58f, 0.55f);
        public static readonly Color Accent = new(0.75f, 0.2f, 0.18f);
        public static readonly Color ButtonColor = new(1f, 1f, 1f, 0.04f);
        public static readonly Color ButtonHover = new(1f, 1f, 1f, 0.12f);

        static Font font;
        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
            UnityEngine.Object.DontDestroyOnLoad(es);
        }

        public static Canvas Canvas(string name, int sortOrder, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt, float margin = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
        }

        public static Image Panel(string name, Transform parent, Color color)
        {
            var rt = Rect(name, parent);
            Stretch(rt);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, TextAnchor align = TextAnchor.MiddleCenter, Color? color = null, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect("Texto", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.fontStyle = style;
            t.color = color ?? TextColor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>Contenedor vertical centrado (para listas de botones).</summary>
        public static RectTransform Column(string name, Transform parent, Vector2 size, Vector2 position, float spacing = 14)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            return rt;
        }

        public static Button Button(Transform parent, string text, Action onClick, float height = 64, int fontSize = 30)
        {
            var rt = Rect("Boton_" + text, parent);
            rt.sizeDelta = new Vector2(480, height);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.white;
            var btn = rt.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = ButtonColor;
            colors.highlightedColor = ButtonHover;
            colors.selectedColor = ButtonColor;
            colors.pressedColor = new Color(1, 1, 1, 0.2f);
            colors.disabledColor = new Color(1, 1, 1, 0.01f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.Vertical;
            btn.navigation = nav;
            var label = Label(rt, text, fontSize);
            Stretch(label.rectTransform, 6);
            if (onClick != null) btn.onClick.AddListener(() =>
            {
                GameAudio.Play2D(SynthSounds.Get("click"), SoundCategory.Efectos, 0.6f);
                onClick();
            });
            return btn;
        }

        public static Text ButtonText(Button b) => b.GetComponentInChildren<Text>();

        /// <summary>Fila con nombre a la izquierda y un control a la derecha.</summary>
        public static RectTransform Row(Transform parent, string label, float height = 56)
        {
            var rt = Rect("Fila_" + label, parent);
            rt.sizeDelta = new Vector2(820, height);
            var l = Label(rt, label, 28, TextAnchor.MiddleLeft);
            l.rectTransform.anchorMin = new Vector2(0, 0);
            l.rectTransform.anchorMax = new Vector2(0.45f, 1);
            l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
            return rt;
        }

        public static Slider Slider(Transform row, float min, float max, float value, Action<float> onChange)
        {
            var rt = Rect("Slider", row);
            rt.anchorMin = new Vector2(0.48f, 0.3f);
            rt.anchorMax = new Vector2(0.9f, 0.7f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(1, 1, 1, 0.08f);
            var slider = rt.gameObject.AddComponent<Slider>();

            var fillArea = Rect("Relleno", rt);
            Stretch(fillArea);
            var fill = Rect("Barra", fillArea);
            Stretch(fill);
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.color = new Color(0.85f, 0.83f, 0.8f, 0.7f);

            var handleArea = Rect("Zona", rt);
            Stretch(handleArea);
            var handle = Rect("Manija", handleArea);
            handle.sizeDelta = new Vector2(18, 0);
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = Color.white;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;

            var pct = Label(row, "", 24, TextAnchor.MiddleRight, DimText);
            pct.rectTransform.anchorMin = new Vector2(0.9f, 0);
            pct.rectTransform.anchorMax = new Vector2(1f, 1);
            pct.rectTransform.offsetMin = pct.rectTransform.offsetMax = Vector2.zero;
            void Show(float v) => pct.text = max <= 1.01f && min >= 0 ? Mathf.RoundToInt((v - min) / (max - min) * 100) + "%" : v.ToString("0.00");
            Show(value);
            slider.onValueChanged.AddListener(v => { Show(v); onChange(v); });
            return slider;
        }

        /// <summary>Botón que va pasando por opciones (Sí/No, Chico/Mediano/Grande).</summary>
        public static Button Cycle(Transform row, string[] options, int index, Action<int> onChange)
        {
            int current = Mathf.Clamp(index, 0, options.Length - 1);
            var rt = Rect("Opcion", row);
            rt.anchorMin = new Vector2(0.48f, 0.1f);
            rt.anchorMax = new Vector2(1f, 0.9f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.white;
            var btn = rt.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = ButtonColor;
            colors.highlightedColor = ButtonHover;
            colors.selectedColor = ButtonColor;
            btn.colors = colors;
            var label = Label(rt, "‹  " + options[current] + "  ›", 26);
            Stretch(label.rectTransform);
            btn.onClick.AddListener(() =>
            {
                current = (current + 1) % options.Length;
                label.text = "‹  " + options[current] + "  ›";
                GameAudio.Play2D(SynthSounds.Get("click"), SoundCategory.Efectos, 0.6f);
                onChange(current);
            });
            return btn;
        }
    }
}
