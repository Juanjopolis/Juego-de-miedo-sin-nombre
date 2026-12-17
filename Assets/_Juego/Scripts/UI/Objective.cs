using UnityEngine;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Cartelito arriba a la izquierda con lo que hay que hacer ahora ("Tapá el espejo con la toalla").
    /// Se puede apagar en Opciones → "Mostrar qué hacer".
    /// </summary>
    public class Objective : MonoBehaviour
    {
        static Objective instance;
        Text text;
        Image back;
        CanvasGroup group;
        string current = "";
        float shownAt;

        static Objective Instance
        {
            get
            {
                if (instance == null)
                {
                    var canvas = UIKit.Canvas("UI_Objetivo", 120);
                    instance = canvas.gameObject.AddComponent<Objective>();
                    instance.group = canvas.gameObject.AddComponent<CanvasGroup>();
                    instance.group.blocksRaycasts = false;
                    instance.back = UIKit.Panel("Fondo", canvas.transform, new Color(0, 0, 0, 0.45f));
                    var rt = instance.back.rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                    rt.pivot = new Vector2(0, 1);
                    rt.anchoredPosition = new Vector2(40, -40);
                    rt.sizeDelta = new Vector2(640, 70);
                    instance.text = UIKit.Label(instance.back.transform, "", 26, TextAnchor.MiddleLeft, UIKit.TextColor);
                    instance.text.supportRichText = true;
                    UIKit.Stretch(instance.text.rectTransform, 16);
                    instance.group.alpha = 0f;
                }
                return instance;
            }
        }

        /// <summary>Muestra qué hacer. Vacío o null lo esconde.</summary>
        public static void Set(string what)
        {
            var o = Instance;
            what ??= "";
            if (what == o.current) return;
            o.current = what;
            o.shownAt = Time.time;
            Guide.Restart();
            if (what.Length > 0)
            {
                o.text.text = "<color=#bfa98a>Qué hacer:</color>  " + what;
                int lines = 0;
                foreach (var l in what.Split('\n')) lines += 1 + StripTags(l).Length / 46;
                o.back.rectTransform.sizeDelta = new Vector2(640, 40 + lines * 32);
                GameAudio.Play2D(SynthSounds.Get("click"), SoundCategory.Efectos, 0.15f, 1.6f);
            }
        }

        static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");

        public static void Clear() => Set("");

        /// <summary>El texto que se está mostrando ahora ("" si no hay nada).</summary>
        public static string Current => instance != null ? instance.current ?? "" : "";

        /// <summary>Hace titilar el cartel para recordar qué hacer.</summary>
        public static void Pulse() => Instance.shownAt = Time.time;

        void Update()
        {
            bool show = current.Length > 0 && GameSettings.ShowObjectives && !PauseMenu.IsPaused;
            // Un parpadeo suave al aparecer, para que se note
            float target = show ? (Time.time - shownAt < 1.2f ? 0.6f + 0.4f * Mathf.Abs(Mathf.Sin((Time.time - shownAt) * 8f)) : 1f) : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 4f);
        }
    }
}
