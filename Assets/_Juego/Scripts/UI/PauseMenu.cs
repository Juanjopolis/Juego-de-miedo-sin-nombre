using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Esc pausa el juego: Continuar, Opciones, Volver al menú y Salir.
    /// La partida ya se guarda sola en cada momento clave, así que no hace falta "Guardar".
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }
        public static bool Blocked { get; set; } // durante cinemáticas cortas o el final

        Canvas canvas;
        GameObject page, options;

        void Start()
        {
            UIKit.EnsureEventSystem();
            canvas = UIKit.Canvas("UI_Pausa", 400);
            canvas.gameObject.SetActive(false);
            IsPaused = false;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (IsPaused)
                {
                    if (options != null) { Destroy(options); page.SetActive(true); }
                    else Resume();
                }
                else if (!Blocked) Pause();
            }
            // Si se pierde el foco del mouse sin pausa, un clic lo vuelve a tomar
            if (!IsPaused && Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                LockCursor(true);
        }

        /// <summary>Si la ventana pierde el foco (Alt+Tab, una notificación...), el juego se pausa solo.</summary>
        void OnApplicationFocus(bool focus)
        {
            if (!focus && !IsPaused && !Blocked && canvas != null && !Application.isBatchMode && !Application.isEditor) Pause();
        }

        public void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            LockCursor(false);
            canvas.gameObject.SetActive(true);
            Build();
        }

        public void Resume()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (page != null) Destroy(page);
            if (options != null) Destroy(options);
            canvas.gameObject.SetActive(false);
            LockCursor(true);
        }

        void Build()
        {
            if (page != null) Destroy(page);
            page = UIKit.Panel("Pausa", canvas.transform, new Color(0, 0, 0, 0.8f)).gameObject;
            var title = UIKit.Label(page.transform, "PAUSA", 56, TextAnchor.MiddleCenter, UIKit.TextColor, FontStyle.Bold);
            title.rectTransform.sizeDelta = new Vector2(800, 90);
            title.rectTransform.anchoredPosition = new Vector2(0, 260);

            string where = GameState.Current != null ? "Último guardado: " + GameState.CheckpointLabel(GameState.Current.Checkpoint) : "";
            var info = UIKit.Label(page.transform, where, 24, TextAnchor.MiddleCenter, UIKit.DimText);
            info.rectTransform.sizeDelta = new Vector2(1000, 40);
            info.rectTransform.anchoredPosition = new Vector2(0, 200);

            var col = UIKit.Column("Botones", page.transform, new Vector2(480, 400), new Vector2(0, -40));
            UIKit.Button(col, "Continuar", Resume);
            UIKit.Button(col, "Opciones", () =>
            {
                page.SetActive(false);
                options = OptionsPanel.Build(canvas.transform, () => { Destroy(options); options = null; page.SetActive(true); });
            });
            UIKit.Button(col, "Volver al menú", () =>
            {
                Resume();
                Subtitles.Clear();
                SceneManager.LoadScene("MenuPrincipal");
            });
            UIKit.Button(col, "Salir del juego", () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void OnDestroy()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}
