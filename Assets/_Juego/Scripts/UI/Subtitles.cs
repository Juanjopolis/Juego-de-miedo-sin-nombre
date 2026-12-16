using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Subtítulos de los diálogos y pensamientos de Luis.
    /// Los pensamientos van en cursiva y más tenues; las voces con el nombre de quién habla.
    /// </summary>
    public class Subtitles : MonoBehaviour
    {
        static Subtitles instance;
        Text text;
        Image back;
        readonly Queue<(string speaker, string line, float dur, bool thought)> queue = new();
        Coroutine runner;
        float endsAt;                  // cuándo termina lo último de la historia
        float commentUntil;            // comentario al paso que se está mostrando (la historia lo pisa)
        string pendingComment;
        float pendingUntil;

        public static Subtitles Instance
        {
            get
            {
                if (instance == null)
                {
                    var canvas = UIKit.Canvas("UI_Subtitulos", 200);
                    instance = canvas.gameObject.AddComponent<Subtitles>();
                    var rt = UIKit.Rect("Caja", canvas.transform);
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0, 90);
                    rt.sizeDelta = new Vector2(1400, 120);
                    instance.back = rt.gameObject.AddComponent<Image>();
                    instance.back.color = new Color(0, 0, 0, 0f);
                    instance.back.raycastTarget = false;
                    instance.text = UIKit.Label(rt, "", 32, TextAnchor.LowerCenter);
                    UIKit.Stretch(instance.text.rectTransform, 10);
                    instance.text.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
                    instance.text.supportRichText = true;
                }
                return instance;
            }
        }

        /// <summary>Avisa cada línea que aparece (lo usa el robot de prueba para anotar todo).</summary>
        public static event System.Action<string, string, bool> Shown;

        public static float DurationFor(string line) => Mathf.Clamp(1.4f + line.Length * 0.055f, 2f, 9f);

        /// <summary>Alguien habla. Devuelve cuánto falta para que termine, para esperar con yield.</summary>
        public static float Say(string speaker, string line, float duration = -1f)
        {
            float d = duration > 0 ? duration : DurationFor(line);
            Shown?.Invoke(speaker, line, false);
            return Instance.Enqueue(speaker, line, d, false);
        }

        /// <summary>Luis piensa (o dice algo para sí).</summary>
        public static float Think(string line, float duration = -1f)
        {
            float d = duration > 0 ? duration : DurationFor(line);
            Shown?.Invoke("Luis", line, true);
            return Instance.Enqueue("Luis", line, d, true);
        }

        /// <summary>
        /// Comentario al paso por algo que tocó el jugador ("No hay luz"). Nunca atrasa la historia:
        /// si alguien está hablando espera un poco, y si la historia sigue lo pisa.
        /// </summary>
        public static void Comment(string line)
        {
            var i = Instance;
            Shown?.Invoke("Luis", line, true);
            if (i.runner != null) { i.pendingComment = line; i.pendingUntil = Time.time + 5f; return; }
            i.ShowComment(line);
        }

        void ShowComment(string line)
        {
            pendingComment = null;
            commentUntil = Time.time + DurationFor(line);
            Show("Luis", line, true);
        }

        void Update()
        {
            if (runner != null) return;
            if (pendingComment != null)
            {
                if (Time.time < pendingUntil) ShowComment(pendingComment);
                pendingComment = null;
            }
            if (commentUntil > 0f && Time.time > commentUntil)
            {
                commentUntil = 0f;
                Show(null, null, false);
            }
        }

        public static void Clear()
        {
            if (instance == null) return;
            instance.queue.Clear();
            if (instance.runner != null) instance.StopCoroutine(instance.runner);
            instance.runner = null;
            instance.endsAt = instance.commentUntil = 0f;
            instance.pendingComment = null;
            instance.Show(null, null, false);
        }

        float Enqueue(string speaker, string line, float dur, bool thought)
        {
            commentUntil = 0f;
            queue.Enqueue((speaker, line, dur, thought));
            endsAt = Mathf.Max(Time.time, endsAt) + dur;
            if (runner == null) runner = StartCoroutine(Run());
            return endsAt - Time.time;
        }

        IEnumerator Run()
        {
            while (queue.Count > 0)
            {
                var (speaker, line, dur, thought) = queue.Dequeue();
                Show(speaker, line, thought);
                yield return new WaitForSeconds(dur);
            }
            Show(null, null, false);
            runner = null;
        }

        void Show(string speaker, string line, bool thought)
        {
            text.fontSize = GameSettings.SubtitleFontSize;
            if (string.IsNullOrEmpty(line))
            {
                text.text = "";
                back.color = new Color(0, 0, 0, 0f);
                return;
            }
            back.color = new Color(0, 0, 0, 0.35f);
            string color = speaker switch
            {
                "Mariana" => "#e8b4a0",
                "Guardia" => "#a8c0d8",
                "Abu" => "#d8c890",
                "Tiago" => "#a8d8a8",
                _ => "#ffffff",
            };
            text.text = thought
                ? $"<i><color=#cfcac0>{line}</color></i>"
                : $"<color={color}><b>{speaker}:</b></color> {line}";
        }
    }
}
