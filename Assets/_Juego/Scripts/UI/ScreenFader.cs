using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Pantalla negra para fundidos, carteles de hora ("01:00") y finales.
    /// Se crea sola la primera vez que se usa.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        static ScreenFader instance;
        Image black;
        Text title;
        Text subtitle;

        public static ScreenFader Instance
        {
            get
            {
                if (instance == null)
                {
                    var canvas = UIKit.Canvas("UI_Fundido", 500);
                    instance = canvas.gameObject.AddComponent<ScreenFader>();
                    instance.black = UIKit.Panel("Negro", canvas.transform, Color.black);
                    instance.black.raycastTarget = false;
                    instance.title = UIKit.Label(canvas.transform, "", 64, TextAnchor.MiddleCenter, UIKit.TextColor);
                    instance.title.rectTransform.sizeDelta = new Vector2(1600, 120);
                    instance.title.rectTransform.anchoredPosition = new Vector2(0, 40);
                    instance.subtitle = UIKit.Label(canvas.transform, "", 30, TextAnchor.MiddleCenter, UIKit.DimText);
                    instance.subtitle.rectTransform.sizeDelta = new Vector2(1400, 200);
                    instance.subtitle.rectTransform.anchoredPosition = new Vector2(0, -60);
                    instance.SetAlpha(0f);
                    instance.SetCard("", "");
                }
                return instance;
            }
        }

        public float Alpha => black.color.a;

        public void SetAlpha(float a)
        {
            black.color = new Color(0, 0, 0, Mathf.Clamp01(a));
        }

        /// <summary>Texto largo en el centro (créditos del final).</summary>
        public void SetCredits(string text)
        {
            title.text = "";
            subtitle.supportRichText = true;
            subtitle.rectTransform.sizeDelta = new Vector2(1400, 900);
            subtitle.rectTransform.anchoredPosition = Vector2.zero;
            subtitle.color = UIKit.TextColor;
            subtitle.text = text;
        }

        public void SetCard(string t, string s)
        {
            subtitle.rectTransform.sizeDelta = new Vector2(1400, 200);
            subtitle.rectTransform.anchoredPosition = new Vector2(0, -60);
            subtitle.color = UIKit.DimText;
            title.text = t;
            subtitle.text = s;
        }

        public IEnumerator FadeTo(float target, float seconds)
        {
            float start = Alpha;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(start, target, t / seconds));
                yield return null;
            }
            SetAlpha(target);
        }

        /// <summary>Negro, cartel con la hora y vuelta a la imagen.</summary>
        public IEnumerator TimeCard(string time, string caption, float hold = 2.2f)
        {
            yield return FadeTo(1f, 1.2f);
            SetCard(time, caption);
            yield return new WaitForSeconds(hold);
            SetCard("", "");
            yield return FadeTo(0f, 1.5f);
        }
    }
}
