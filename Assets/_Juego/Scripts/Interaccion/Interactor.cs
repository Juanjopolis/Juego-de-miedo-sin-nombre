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

        void Update()
        {
            current = FindTarget();
            var keyboard = Keyboard.current;

            string prompt = null;
            if (current != null) prompt = current.Prompt;
            else if (player.IsLying) prompt = "Levantarse";

            if (promptText != null) promptText.text = prompt != null ? "E: " + prompt : "";
            if (crosshair != null)
            {
                bool usable = current != null;
                crosshair.rectTransform.sizeDelta = Vector2.one * (usable ? 9f : 4f);
                crosshair.color = new Color(1f, 1f, 1f, usable ? 0.9f : 0.45f);
            }

            if (keyboard == null || player.InputLocked || Cursor.lockState != CursorLockMode.Locked) return;
            if (!keyboard.eKey.wasPressedThisFrame) return;

            if (current != null) current.Interact(player);
            else if (player.IsLying) player.GetUp();
        }

        Interactable FindTarget()
        {
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance, ~0, QueryTriggerInteraction.Collide)) return null;
            var target = hit.collider.GetComponentInParent<Interactable>();
            if (target == null || !target.CanInteract(player)) return null;
            return target;
        }
    }
}
