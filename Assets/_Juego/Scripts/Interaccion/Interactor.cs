using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Tira un rayo desde la cámara y detecta qué estás mirando (hasta 2 m).
    /// Muestra "E: ..." y cambia el puntito del centro cuando hay algo usable.
    /// </summary>
    public class Interactor : MonoBehaviour
    {
        public PlayerController player;
        public Camera playerCamera;
        public float maxDistance = 2f;

        [Header("UI")]
        public Image crosshair;
        public Text promptText;

        Interactable current;
        /// <summary>Lo que está mirando ahora (para el robot de prueba).</summary>
        public static Interactable Current { get; private set; }

        void Update()
        {
            if (PauseMenu.IsPaused) return;
            current = player.InputLocked ? null : FindTarget();
            Current = current;

            string prompt = null;
            if (current != null) prompt = current.Prompt;
            else if (player.IsLying && player.CanGetUp && !player.InputLocked) prompt = "Levantarse";

            if (promptText != null) promptText.text = !string.IsNullOrEmpty(prompt) ? "E: " + prompt : "";
            if (crosshair != null)
            {
                bool usable = current != null;
                crosshair.enabled = !player.InputLocked;
                crosshair.rectTransform.sizeDelta = Vector2.one * (usable ? 9f : 4f);
                crosshair.color = new Color(1f, 1f, 1f, usable ? 0.9f : 0.45f);
            }

            if (player.InputLocked || !Inp.CursorOk) return;
            if (!Inp.Down(Key.E)) return;

            if (current != null) current.Interact(player);
            else if (player.IsLying && player.CanGetUp) player.GetUp();
        }

        Interactable FindTarget()
        {
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            var hits = Physics.RaycastAll(ray, maxDistance, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(player.transform)) continue;
                var target = hit.collider.GetComponentInParent<Interactable>();
                if (target != null && target.enabled && target.CanInteract(player)) return target;
                // Un trigger sin nada usable no tapa lo que está atrás; una pared sí.
                if (!hit.collider.isTrigger) return null;
            }
            return null;
        }
    }
}
