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

        [Tooltip("Tiempo mínimo entre un E y el siguiente: un doble click sin querer cuenta como uno.")]
        public float cooldown = 0.45f;

        Interactable current;
        float readyAt, burstEnd;
        /// <summary>Lo que está mirando ahora (para el robot de prueba).</summary>
        public static Interactable Current { get; private set; }

        void Update()
        {
            if (PauseMenu.IsPaused) return;
            // Con la pantalla en negro no se puede usar nada (si no, se toca algo sin verlo)
            bool blind = ScreenFader.Instance.Alpha > 0.4f;
            current = player.InputLocked || blind ? null : FindTarget();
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

            if (player.InputLocked || blind || !Inp.CursorOk) return;
            if (!Inp.Down(Key.E)) return;
            if (Time.time < readyAt)
            {
                // Una ráfaga de E (los nervios) cuenta como un solo toque, hasta un segundo y pico
                readyAt = Mathf.Min(Time.time + cooldown, burstEnd);
                return;
            }

            if (current != null) current.Interact(player);
            else if (player.IsLying && player.CanGetUp) player.GetUp();
            else return;
            readyAt = Time.time + cooldown;
            burstEnd = Time.time + 1.2f;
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
                // (una puerta en movimiento no tiene choque, pero también tapa)
                if (!hit.collider.isTrigger || hit.collider.GetComponentInParent<Door>() != null) return Inside();
            }
            return Inside();
        }

        /// <summary>Lo que envuelve la cabeza de Luis cuando está muy pegado (el rayo no ve las zonas si sale desde adentro).</summary>
        Interactable Inside()
        {
            Vector3 eye = playerCamera.transform.position;
            foreach (var c in Physics.OverlapSphere(eye, 0.02f, ~0, QueryTriggerInteraction.Collide))
            {
                if (!c.isTrigger) continue;
                var target = c.GetComponentInParent<Interactable>();
                if (target == null || target is Door || !target.enabled || !target.CanInteract(player)) continue;
                Vector3 to = c.bounds.center - eye;
                if (Vector3.Angle(playerCamera.transform.forward, to) < 70f) return target;
            }
            return null;
        }
    }
}
