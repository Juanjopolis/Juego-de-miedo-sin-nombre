using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JuegoDeMiedo
{
    /// <summary>Menú de prueba (F12): saltar a cualquier momento de la noche.</summary>
    public class DevMenu : MonoBehaviour
    {
        public NightDirector director;
        GameObject panel;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.f12Key.wasPressedThisFrame) return;
            if (panel != null) { Close(); return; }
            if (PauseMenu.IsPaused) return;
            Open();
        }

        void Open()
        {
            UIKit.EnsureEventSystem();
            var canvas = UIKit.Canvas("UI_Prueba", 400);
            panel = canvas.gameObject;
            UIKit.Panel("Fondo", canvas.transform, new Color(0, 0, 0, 0.8f));
            var col = UIKit.Column("Lista", canvas.transform, new Vector2(620, 960), Vector2.zero, 6);
            UIKit.Label(col, "Menú de prueba: saltar a un momento", 30);
            foreach (Checkpoint c in Enum.GetValues(typeof(Checkpoint)))
            {
                var cp = c;
                UIKit.Button(col, GameState.CheckpointLabel(cp), () => { Close(); director.Jump(cp); }, 54, 26);
            }
            UIKit.Button(col, "Cerrar (F12)", Close, 54, 26);
            Time.timeScale = 0f;
            PauseMenu.LockCursor(false);
            director.P.InputLocked = true;
        }

        void Close()
        {
            if (panel != null) Destroy(panel);
            panel = null;
            Time.timeScale = 1f;
            PauseMenu.LockCursor(true);
            director.P.InputLocked = false;
        }
    }
}
