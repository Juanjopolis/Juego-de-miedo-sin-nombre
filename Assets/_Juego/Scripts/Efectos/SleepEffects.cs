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
    /// para ver bien un rato. Un toque de Espacio es un pestañeo. Varios sustos se resuelven así (la silueta era una rama).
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
        /// <summary>El jugador pestañeó (avisa justo cuando los ojos están cerrados del todo).</summary>
        public event System.Action PlayerBlinked;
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
            vig.intensity.Override(0.44f);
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
            rt.sizeDelta = new Vector2(80, 1080);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = LidTexture();
            if (!top) img.uvRect = new Rect(0, 1, 1, -1);
            img.color = Color.black;
            img.raycastTarget = false;
            return rt;
        }

        static Texture2D lidTexture;

        /// <summary>Párpado: borde curvo y difuso (las pestañas fuera de foco), no una barra negra recta.</summary>
        static Texture2D LidTexture()
        {
            if (lidTexture != null) return lidTexture;
            const int w = 128, h = 256;
            lidTexture = new Texture2D(w, h, TextureFormat.Alpha8, false) { wrapMode = TextureWrapMode.Clamp, name = "Parpado" };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h;
                    float edge = 0.17f * (1f - u * u);            // en el medio el ojo queda abierto más tiempo
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((v - edge) / 0.2f));
                    px[y * w + x] = new Color32(0, 0, 0, (byte)(a * 255f));
                }
            lidTexture.SetPixels32(px);
            lidTexture.Apply();
            return lidTexture;
        }

        void Update()
        {
            if (PauseMenu.IsPaused) return;
            var kb = Keyboard.current;
            bool holding = Inp.Held(Key.Space) && Inp.CursorOk;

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

            // Un toque corto: pestañea
            if (Inp.Down(Key.Space) && Inp.CursorOk && !blinking && lids < 0.05f) StartCoroutine(Blink(0.26f, 0.1f, 0.45f, () => PlayerBlinked?.Invoke()));

            if (clearTimer > 0) clearTimer -= Time.deltaTime;
            float goal = clearTimer > 0 ? 0f : targetBlur;
            blur = Mathf.MoveTowards(blur, goal, Time.deltaTime * (goal < blur ? 1.2f : 0.08f));
            volume.weight = Mathf.Max(blur, Mathf.Clamp01(lids * 1.4f)); // al cerrar los ojos también se desenfoca

            // Parpadeo automático cuando hay sueño
            if (AutoBlink && !blinking && Time.time > nextBlink && targetBlur > 0.2f)
            {
                StartCoroutine(Blink());
                nextBlink = Time.time + Random.Range(5f, 10f) * (1.3f - targetBlur);
            }

            float rubLids = Mathf.Clamp01(rubTimer / rubHoldSeconds) * 0.85f;
            SetLids(Mathf.Max(lids, rubLids));
        }

        void SetLids(float closed)
        {
            float screen = ((RectTransform)topLid.parent).rect.height;
            topLid.sizeDelta = bottomLid.sizeDelta = new Vector2(80, screen);
            float h = screen * 0.92f * closed;
            topLid.anchoredPosition = new Vector2(0, -h);
            bottomLid.anchoredPosition = new Vector2(0, h);
            topLid.gameObject.SetActive(closed > 0.001f);
            bottomLid.gameObject.SetActive(closed > 0.001f);
        }

        /// <summary>Pestañeo suave: baja rápido y frena, y abre más despacio. "whenClosed" pasa con los ojos cerrados.</summary>
        public IEnumerator Blink(float close = 0.2f, float hold = 0.06f, float open = 0.34f, System.Action whenClosed = null)
        {
            blinking = true;
            for (float t = 0; t < close; t += Time.deltaTime) { lids = Mathf.SmoothStep(0f, 1f, t / close); yield return null; }
            lids = 1f;
            yield return null;
            whenClosed?.Invoke();
            yield return new WaitForSeconds(hold);
            for (float t = 0; t < open; t += Time.deltaTime) { lids = 1f - Mathf.SmoothStep(0f, 1f, t / open); yield return null; }
            lids = 0f;
            blinking = false;
        }

        /// <summary>Ojos cerrados del todo (para dormirse o despertarse).</summary>
        public IEnumerator CloseEyes(float seconds)
        {
            while (blinking) yield return null;
            blinking = true; // que un pestañeo no los abra en el medio
            for (float t = 0; t < seconds; t += Time.deltaTime) { lids = Mathf.Max(lids, Mathf.SmoothStep(0f, 1f, t / seconds)); yield return null; }
            lids = 1f;
        }

        public IEnumerator OpenEyes(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) { lids = 1f - Mathf.SmoothStep(0f, 1f, t / seconds); yield return null; }
            lids = 0f;
            blinking = false;
        }

        /// <summary>Ojos abiertos y sin nada a medias (al saltar de momento o cargar).</summary>
        public void ResetEyes()
        {
            StopAllCoroutines();
            lids = 0f;
            rubTimer = 0f;
            blinking = false;
            AutoBlink = true;
        }

        public void SetBlurInstant(float value)
        {
            blur = targetBlur = value;
            clearTimer = 0f;
        }

        public bool EyesClear => clearTimer > 0f;
    }
}
