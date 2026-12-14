using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Puerta que se abre y cierra de a poco con E.
    /// Puede estar "trabada" con una excusa de Luis en vez de una pared invisible ("Ni en pedo bajo").
    /// </summary>
    public class Door : Interactable
    {
        [Tooltip("Ángulo cuando está abierta del todo (negativo = abre para el otro lado).")]
        public float openAngle = 95f;
        [Tooltip("Ángulo inicial (0 = cerrada).")]
        public float startAngle = 0f;
        public float speed = 120f;

        [Header("Trabada")]
        public bool locked;
        [Tooltip("Lo que piensa Luis si está trabada.")]
        public string lockedThought = "No. Mejor no.";
        [Tooltip("Las puertas de calle o de baño se ven como 'Abrir' pero el director decide qué pasa.")]
        public InteractableHook overrideHook;

        float currentAngle;
        float targetAngle;
        Quaternion closedRotation;
        bool initialized;

        public bool IsOpen => Mathf.Abs(targetAngle) > 1f;
        public bool IsFullyClosed => Mathf.Abs(currentAngle) < 1f && Mathf.Abs(targetAngle) < 1f;

        void Awake() => Init();

        void Init()
        {
            if (initialized) return;
            initialized = true;
            closedRotation = transform.localRotation;
            currentAngle = targetAngle = startAngle;
            Apply();
        }

        public override string Prompt => IsOpen ? "Cerrar puerta" : "Abrir puerta";

        public override void Interact(PlayerController player)
        {
            if (locked && !IsOpen)
            {
                Subtitles.Think(lockedThought);
                return;
            }
            SetOpen(!IsOpen);
        }

        public void SetOpen(bool open, bool sound = true)
        {
            Init();
            targetAngle = open ? openAngle : 0f;
            if (sound) GameAudio.PlayAt(SynthSounds.Get(open ? "puerta_abrir" : "puerta_cerrar"), transform.position + Vector3.up, SoundCategory.Efectos, 0.4f);
        }

        /// <summary>Pone la puerta en un ángulo de golpe (al cargar partida).</summary>
        public void SetAngleInstant(float angle)
        {
            Init();
            currentAngle = targetAngle = angle;
            Apply();
        }

        void Update()
        {
            if (Mathf.Approximately(currentAngle, targetAngle)) return;
            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, speed * Time.deltaTime);
            Apply();
        }

        void Apply() => transform.localRotation = closedRotation * Quaternion.Euler(0f, currentAngle, 0f);
    }
}
