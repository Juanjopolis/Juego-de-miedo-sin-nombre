using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Puerta que se abre y cierra de a poco con E.
    /// Puede estar "trabada" con una excusa de Luis en vez de una pared invisible ("Ni en pedo bajo").
    /// Mientras se mueve no empuja ni encierra a Luis, y no hace caso a un segundo E.
    /// </summary>
    public class Door : Interactable
    {
        [Tooltip("Ángulo cuando está abierta del todo (negativo = abre para el otro lado).")]
        public float openAngle = 95f;
        [Tooltip("Ángulo inicial (0 = cerrada).")]
        public float startAngle = 0f;
        public float speed = 130f;

        [Header("Trabada")]
        public bool locked;
        [Tooltip("Lo que piensa Luis si está trabada.")]
        public string lockedThought = "No. Mejor no.";
        [Tooltip("Si la historia le puso algo para hacer a esta puerta (atender, tocar), la puerta hace eso.")]
        public InteractableHook overrideHook;

        [Header("Detalles")]
        [Tooltip("Los picaportes: bajan al abrir.")]
        public Transform[] handles = new Transform[0];
        public string thing = "puerta";
        public string openSound = "puerta_abrir", closeSound = "puerta_cerrar";
        [Tooltip("Se prende mientras está abierta (la heladera).")]
        public Light insideLight;
        [Tooltip("Si Luis se aleja más que esto, se cierra sola (0 = no).")]
        public float closeWhenFar;

        /// <summary>La maneja la historia: Luis no la puede tocar.</summary>
        public bool Scripted { get; set; }

        const float PressTime = 0.14f, RattleTime = 0.5f;
        float pressedAt = -9f, rattledAt = -9f, shake;
        float currentAngle;
        float targetAngle;
        Quaternion closedRotation;
        bool initialized;
        Collider leaf;
        CharacterController body;

        public bool IsOpen => Mathf.Abs(targetAngle) > 1f;
        public bool IsFullyClosed => Mathf.Abs(currentAngle) < 1f && Mathf.Abs(targetAngle) < 1f;
        public bool IsMoving => !Mathf.Approximately(currentAngle, targetAngle);
        /// <summary>0 cerrada, 1 abierta del todo (hacia donde está yendo).</summary>
        public float OpenAmount => Mathf.Abs(targetAngle / openAngle);

        void Awake() => Init();

        void Init()
        {
            if (initialized) return;
            initialized = true;
            leaf = GetComponentInChildren<Collider>();
            closedRotation = transform.localRotation;
            currentAngle = targetAngle = startAngle;
            Apply();
        }

        bool HookReady(PlayerController player) => overrideHook != null && overrideHook.CanInteract(player);

        // Apenas entreabierta, lo primero que uno quiere es abrirla; si no, cerrarla
        bool WillClose => OpenAmount > 0.35f;

        public override string Prompt => overrideHook != null && overrideHook.OnUse != null ? overrideHook.Prompt : (WillClose ? "Cerrar " : "Abrir ") + thing;

        public override bool CanInteract(PlayerController player) => !Scripted && (HookReady(player) || !IsMoving);

        public override void Interact(PlayerController player)
        {
            if (Scripted) return;
            if (HookReady(player)) { overrideHook.Interact(player); return; }
            if (IsMoving) return;
            if (locked && !IsOpen)
            {
                Subtitles.Comment(lockedThought);
                rattledAt = Time.time;
                GameAudio.PlayAt(SynthSounds.Get("picaporte"), transform.position + Vector3.up, SoundCategory.Efectos, 0.4f);
                return;
            }
            SetOpen(!WillClose);
        }

        public void SetOpen(bool open, bool sound = true)
        {
            Init();
            float to = open ? openAngle : 0f;
            if (Mathf.Approximately(to, targetAngle)) return;
            if (open && IsFullyClosed) pressedAt = Time.time;
            targetAngle = to;
            if (sound) GameAudio.PlayAt(SynthSounds.Get(open ? openSound : closeSound), transform.position + Vector3.up, SoundCategory.Efectos, 0.4f);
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
            bool moving = IsMoving;
            MoveHandles();
            if (insideLight != null) insideLight.enabled = LightSwitch.PowerOn && Mathf.Abs(currentAngle) > 4f;
            if (closeWhenFar > 0f && IsOpen && !moving && Far()) SetOpen(false);
            // Primero baja el picaporte, después se mueve la hoja
            if (moving && Time.time >= pressedAt + (handles.Length > 0 ? PressTime : 0f))
            {
                // Frena al llegar, como una puerta de verdad
                float left = Mathf.Abs(targetAngle - currentAngle);
                float s = speed * Mathf.Clamp(left / 25f, 0.25f, 1f);
                currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, s * Time.deltaTime);
                Apply();
            }
            if (leaf == null) return;
            // Si Luis está en el camino de la hoja, la hoja lo deja pasar en vez de encerrarlo
            bool ghost = moving || (leaf.isTrigger && TouchesPlayer());
            if (leaf.isTrigger != ghost) leaf.isTrigger = ghost;
        }

        bool Far()
        {
            if (body == null) body = FindAnyObjectByType<CharacterController>();
            return body != null && (body.transform.position - transform.position).magnitude > closeWhenFar;
        }

        void MoveHandles()
        {
            if (handles.Length == 0) return;
            float t = Time.time - pressedAt, r = Time.time - rattledAt;
            float down = Mathf.Clamp01(Mathf.Min(t / 0.1f, (0.5f - t) / 0.18f));
            if (r < RattleTime) down = Mathf.Max(down, Mathf.Abs(Mathf.Sin(r / RattleTime * Mathf.PI * 2f)) * 0.8f);
            foreach (var h in handles) h.localRotation = Quaternion.Euler(0f, 0f, -38f * down);
            // Trabada: la hoja tiembla en el marco
            float s = r < RattleTime ? Mathf.Sin(r * 50f) * 0.45f * (1f - r / RattleTime) : 0f;
            if (s != shake) { shake = s; Apply(); }
        }

        bool TouchesPlayer()
        {
            if (body == null) body = FindAnyObjectByType<CharacterController>();
            if (body == null || !body.enabled) return false;
            Vector3 p = body.transform.position + Vector3.up * 1f;
            Vector3 c = leaf.ClosestPoint(p);
            c.y = p.y;
            return (c - p).magnitude < body.radius + body.skinWidth + 0.01f;
        }

        void Apply() => transform.localRotation = closedRotation * Quaternion.Euler(0f, currentAngle + shake, 0f);
    }
}
