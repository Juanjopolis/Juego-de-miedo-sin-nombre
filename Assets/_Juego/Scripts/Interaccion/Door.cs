using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Puerta que se abre y cierra de a poco con E. Arranca entreabierta
    /// (importa para el susto de la figura que pasa por la puerta).
    /// </summary>
    public class Door : Interactable
    {
        [Tooltip("Ángulo cuando está abierta del todo.")]
        public float openAngle = 95f;
        [Tooltip("Ángulo inicial: entreabierta.")]
        public float startAngle = 25f;
        public float speed = 120f;

        float currentAngle;
        float targetAngle;
        Quaternion closedRotation;

        void Awake()
        {
            closedRotation = transform.localRotation;
            currentAngle = targetAngle = startAngle;
            transform.localRotation = closedRotation * Quaternion.Euler(0f, currentAngle, 0f);
        }

        bool IsMostlyOpen => Mathf.Abs(targetAngle) > 1f;

        public override string Prompt => IsMostlyOpen ? "Cerrar puerta" : "Abrir puerta";

        public override void Interact(PlayerController player)
        {
            targetAngle = IsMostlyOpen ? 0f : openAngle;
        }

        void Update()
        {
            if (Mathf.Approximately(currentAngle, targetAngle)) return;
            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, speed * Time.deltaTime);
            transform.localRotation = closedRotation * Quaternion.Euler(0f, currentAngle, 0f);
        }
    }
}
