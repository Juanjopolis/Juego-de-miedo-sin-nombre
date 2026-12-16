using UnityEngine;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>Cartel chico con la tecla que hace falta ahora ("Espacio: pestañear"). Va aparte de los subtítulos para no atrasarlos.</summary>
    public class KeyHint : MonoBehaviour
    {
        static KeyHint instance;
        Text text;
        CanvasGroup group;
        float until;

        static KeyHint Instance
        {
            get
            {
                if (instance == null)
                {
                    var canvas = UIKit.Canvas("UI_Teclas", 125);
                    instance = canvas.gameObject.AddComponent<KeyHint>();
                    instance.group = canvas.gameObject.AddComponent<CanvasGroup>();
                    instance.group.blocksRaycasts = false;
                    instance.group.alpha = 0f;
                    instance.text = UIKit.Label(canvas.transform, "", 28, TextAnchor.MiddleCenter, new Color(0.85f, 0.8f, 0.7f));
                    var rt = instance.text.rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0, 235);
                    rt.sizeDelta = new Vector2(1500, 60);
                    instance.text.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
                }
                return instance;
            }
        }

        /// <summary>Lo muestra unos segundos. Con 0, queda hasta que se llame a Clear.</summary>
        public static void Show(string what, float seconds = 6f)
        {
            Instance.text.text = what;
            Instance.until = seconds > 0 ? Time.time + seconds : float.MaxValue;
        }

        public static void Clear()
        {
            if (instance != null) instance.until = 0f;
        }

        void Update()
        {
            bool show = Time.time < until && !PauseMenu.IsPaused;
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 2.5f);
        }
    }
}
