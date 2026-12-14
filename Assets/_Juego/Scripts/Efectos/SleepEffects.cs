using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Sueño: la imagen se blurrea, Luis parpadea solo, y manteniendo Espacio se refriega los ojos
    /// para ver bien un rato. Varios sustos se resuelven así (la silueta era una rama).
    /// </summary>
    public class SleepEffects : MonoBehaviour
    {
        public static SleepEffects Instance { get; private set; }

        [Tooltip("Blur actual (0 = se ve bien, 1 = muy borroso).")]
        [Range(0, 1)] public float blur;
        [Tooltip("Blur al que tiende (lo decide el director según el momento).")]
        [Range(0, 1)] public float targetBlur;
        public float rubHoldSeconds = 1.1f;
        public float clearSeconds = 12f;

        public event System.Action RubbedEyes;
        public bool AutoBlink { get; set; } = true;

        Volume volume;
        RectTransform topLid, bottomLid;
        float lids; // 0 abiertos, 1 cerrados
        float rubTimer;
        float clearTimer;
        float nextBlink;
        bool blinking;

        void Awake()
        {
            Instance = this;
            var go = new GameObject("Volumen_Sueño");
            go.transform.SetParent(transform, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var dof = profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(0.2f);
            dof.gaussianEnd.Override(1.2f);
            dof.gaussianMaxRadius.Override(1.5f);
            dof.highQualitySampling.Override(true);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.55f);
            vig.smoothness.Override(0.6f);
            volume.sharedProfile = profile;
            volume.weight = 0f;

            var canvas = UIKit.Canvas("UI_Parpados", 150);
            canvas.transform.SetParent(transform, false);
            topLid = Lid(canvas.transform, true);
            bottomLid = Lid(canvas.transform, false);
            nextBlink = Time.time + Random.Range(6f, 12f);
        }

        static RectTransform Lid(Transform parent, bool top)
        {
            var rt = UIKit.Rect(top ? "Parpado_Arriba" : "Parpado_Abajo", parent);
            rt.anchorMin = new Vector2(0, top ? 1 : 0);
            rt.anchorMax = new Vector2(1, top ? 1 : 0);
            rt.pivot = new Vector2(0.5f, top ? 0 : 1);
            rt.sizeDelta = new Vector2(0, 560);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.black;
            img.raycastTarget = false;
            return rt;
        }

        void Update()
        {
            if (PauseMenu.IsPaused) return;
            var kb = Keyboard.current;
            bool holding = kb != null && kb.spaceKey.isPressed && Cursor.lockState == CursorLockMode.Locked;

            // Refregarse los ojos
            if (holding && targetBlur > 0.05f)
            {
                rubTimer += Time.deltaTime;
                if (rubTimer >= rubHoldSeconds)
                {
                    rubTimer = 0f;
                    clearTimer = clearSeconds;
                    RubbedEyes?.Invoke();
                }
            }
            else rubTimer = Mathf.MoveTowards(rubTimer, 0f, Time.deltaTime * 2f);

            if (clearTimer > 0) clearTimer -= Time.deltaTime;
            float goal = clearTimer > 0 ? 0f : targetBlur;
            blur = Mathf.MoveTowards(blur, goal, Time.deltaTime * (goal < blur ? 1.2f : 0.08f));
            volume.weight = blur;

            // Parpadeo automático cuando hay sueño
            if (AutoBlink && !blinking && Time.time > nextBlink && targetBlur > 0.2f)
            {
                StartCoroutine(Blink(0.12f, 0.08f));
                nextBlink = Time.time + Random.Range(5f, 10f) * (1.3f - targetBlur);
            }

            float rubLids = Mathf.Clamp01(rubTimer / rubHoldSeconds) * 0.85f;
            SetLids(Mathf.Max(lids, rubLids));
        }

        void SetLids(float closed)
        {
            float h = 560f * closed;
            topLid.anchoredPosition = new Vector2(0, -h);
            bottomLid.anchoredPosition = new Vector2(0, h);
        }

        public IEnumerator Blink(float close = 0.12f, float hold = 0.08f)
        {
            blinking = true;
            for (float t = 0; t < close; t += Time.deltaTime) { lids = t / close; yield return null; }
            lids = 1f;
            yield return new WaitForSeconds(hold);
            for (float t = 0; t < close * 1.5f; t += Time.deltaTime) { lids = 1f - t / (close * 1.5f); yield return null; }
            lids = 0f;
            blinking = false;
        }

        /// <summary>Ojos cerrados del todo (para dormirse o despertarse).</summary>
        public IEnumerator CloseEyes(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) { lids = Mathf.Max(lids, t / seconds); yield return null; }
            lids = 1f;
        }

        public IEnumerator OpenEyes(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) { lids = 1f - t / seconds; yield return null; }
            lids = 0f;
        }

        public void SetBlurInstant(float value)
        {
            blur = targetBlur = value;
            clearTimer = 0f;
        }

        public bool EyesClear => clearTimer > 0f;
    }
}
