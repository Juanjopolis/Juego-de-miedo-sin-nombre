using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Luis en primera persona: caminar, mirar, agacharse y acostarse en la cama.
    /// WASD + mouse para moverse, Shift para ir un poco más rápido, Ctrl para agacharse.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Referencias")]
        public Camera playerCamera;

        [Header("Movimiento")]
        [Tooltip("Velocidad caminando normal (m/s). Luis camina despacio.")]
        public float walkSpeed = 1.6f;
        [Tooltip("Con Shift: un poco más rápido, nunca correr de verdad.")]
        public float fastSpeed = 2.4f;
        public float crouchSpeed = 0.9f;
        public float gravity = -9.81f;

        [Header("Mirar")]
        public float maxPitch = 85f;

        [Header("Altura (chico de 14 años)")]
        public float standingEyeHeight = 1.55f;
        public float crouchEyeHeight = 1.0f;

        [Header("Balanceo al caminar")]
        public float bobFrequency = 1.8f;
        public float bobAmplitude = 0.025f;

        public bool IsLying { get; private set; }
        /// <summary>Bloquea moverse y mirar (cinemáticas, diálogos forzados).</summary>
        public bool InputLocked { get; set; }
        /// <summary>Bloquea sólo caminar (se puede mirar).</summary>
        public bool MovementLocked { get; set; }
        /// <summary>Si es false, Luis no se puede levantar de la cama (momentos de calma).</summary>
        public bool CanGetUp { get; set; } = true;
        /// <summary>Si es false, Luis no se puede acostar (con un motivo que piensa en voz alta).</summary>
        public System.Func<string> CanLieDownCheck { get; set; }

        public event System.Action LayDown;
        public event System.Action GotUp;

        public Bed CurrentBed { get; private set; }

        CharacterController controller;
        float pitch;
        float verticalVelocity;
        float currentEyeHeight;
        float bobTimer;
        float stepTimer;
        float shakeAmount;

        float lyingYaw;
        float lyingPitch;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            currentEyeHeight = standingEyeHeight;
        }

        void Start()
        {
            PauseMenu.LockCursor(true);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (!Inp.Robot && (keyboard == null || mouse == null)) return;
            if (PauseMenu.IsPaused) return;

            Vector2 look = Vector2.zero;
            if (!Inp.Robot && !InputLocked && Cursor.lockState == CursorLockMode.Locked)
            {
                look = mouse.delta.ReadValue() * GameSettings.MouseSensitivity;
                if (GameSettings.InvertY) look.y = -look.y;
            }

            if (IsLying)
            {
                UpdateLying(look);
                return;
            }

            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -maxPitch, maxPitch);

            bool canMove = !InputLocked && !MovementLocked && Inp.CursorOk;
            bool crouching = canMove && (Inp.Held(Key.LeftCtrl) || Inp.Held(Key.RightCtrl));
            float targetEye = crouching ? crouchEyeHeight : standingEyeHeight;
            currentEyeHeight = Mathf.Lerp(currentEyeHeight, targetEye, Time.deltaTime * 8f);

            Vector2 move = Vector2.zero;
            if (canMove)
            {
                if (Inp.Robot) move = Inp.Move;
                if (Inp.Held(Key.W)) move.y += 1f;
                if (Inp.Held(Key.S)) move.y -= 1f;
                if (Inp.Held(Key.D)) move.x += 1f;
                if (Inp.Held(Key.A)) move.x -= 1f;
                move = Vector2.ClampMagnitude(move, 1f);
            }

            float speed = crouching ? crouchSpeed : (Inp.Held(Key.LeftShift) ? fastSpeed : walkSpeed);
            Vector3 horizontal = (transform.right * move.x + transform.forward * move.y) * speed;

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -1f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);

            float bob = 0f;
            bool walking = move.sqrMagnitude > 0.01f && controller.isGrounded;
            if (walking)
            {
                bobTimer += Time.deltaTime * bobFrequency * (speed / walkSpeed) * Mathf.PI * 2f;
                bob = Mathf.Sin(bobTimer) * bobAmplitude;
                stepTimer -= Time.deltaTime * (speed / walkSpeed);
                if (stepTimer <= 0f)
                {
                    stepTimer = 0.55f;
                    bool upstairs = transform.position.y > 1.5f;
                    GameAudio.PlayAt(SynthSounds.Get(upstairs ? "paso_madera" : "paso"), transform.position, SoundCategory.Efectos, crouching ? 0.15f : 0.3f, 1f, Random.Range(0.9f, 1.1f));
                }
            }
            else
            {
                bobTimer = 0f;
                stepTimer = 0.2f;
            }

            playerCamera.transform.localPosition = new Vector3(0f, currentEyeHeight + bob, 0f) + Shake();
            playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        Vector3 Shake()
        {
            if (shakeAmount <= 0.0001f) return Vector3.zero;
            shakeAmount = Mathf.MoveTowards(shakeAmount, 0f, Time.deltaTime * 0.15f);
            return Random.insideUnitSphere * shakeAmount;
        }

        /// <summary>Apunta la cámara a un punto de golpe (lo usa el robot de prueba).</summary>
        public void LookAtPoint(Vector3 worldPoint)
        {
            Vector3 dir = worldPoint - playerCamera.transform.position;
            if (IsLying)
            {
                Vector3 local = Quaternion.Inverse(CurrentBed.headPoint.rotation) * dir;
                lyingYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -85f, 85f);
                lyingPitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -80f, 35f);
                return;
            }
            Vector3 flat = new Vector3(dir.x, 0, dir.z);
            if (flat.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(flat);
            pitch = Mathf.Clamp(-Mathf.Atan2(dir.y, flat.magnitude) * Mathf.Rad2Deg, -maxPitch, maxPitch);
            playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public void AddShake(float amount) => shakeAmount = Mathf.Max(shakeAmount, amount);

        void UpdateLying(Vector2 look)
        {
            lyingYaw = Mathf.Clamp(lyingYaw + look.x, -85f, 85f);
            lyingPitch = Mathf.Clamp(lyingPitch - look.y, -80f, 35f);
            Transform head = CurrentBed.headPoint;
            playerCamera.transform.SetPositionAndRotation(
                head.position + Shake(),
                head.rotation * Quaternion.Euler(lyingPitch, lyingYaw, 0f));
        }

        public void LieDown(Bed bed, bool silent = false)
        {
            if (IsLying) return;
            CurrentBed = bed;
            IsLying = true;
            controller.enabled = false;
            // Dejamos el cuerpo al costado de la cama para que no moleste
            transform.position = bed.standPoint.position;
            lyingYaw = 0f;
            lyingPitch = -35f;
            if (!silent) GameAudio.PlayAt(SynthSounds.Get("crujido"), bed.transform.position, SoundCategory.Efectos, 0.25f, 1f, 1.4f);
            LayDown?.Invoke();
        }

        public void GetUp()
        {
            if (!IsLying) return;
            IsLying = false;
            Transform standPoint = CurrentBed.standPoint;
            transform.SetPositionAndRotation(standPoint.position, Quaternion.Euler(0f, standPoint.eulerAngles.y, 0f));
            controller.enabled = true;
            pitch = 0f;
            playerCamera.transform.localPosition = new Vector3(0f, standingEyeHeight, 0f);
            playerCamera.transform.localRotation = Quaternion.identity;
            CurrentBed = null;
            GotUp?.Invoke();
        }

        /// <summary>Mueve a Luis a otro lugar de golpe (al cargar partida, en cinemáticas).</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            if (IsLying) { IsLying = false; CurrentBed = null; }
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
            pitch = 0f;
            verticalVelocity = 0f;
            playerCamera.transform.localPosition = new Vector3(0f, standingEyeHeight, 0f);
            playerCamera.transform.localRotation = Quaternion.identity;
        }

        /// <summary>Gira la cabeza de Luis hacia algo (por ejemplo, mamá atrás suyo).</summary>
        public IEnumerator TurnToward(Vector3 worldPoint, float seconds)
        {
            if (IsLying) yield break;
            InputLocked = true;
            Vector3 dir = worldPoint - playerCamera.transform.position;
            Vector3 flat = new Vector3(dir.x, 0, dir.z);
            float targetYaw = Quaternion.LookRotation(flat.sqrMagnitude > 0.001f ? flat : transform.forward).eulerAngles.y;
            float targetPitch = -Mathf.Atan2(dir.y, flat.magnitude) * Mathf.Rad2Deg;
            float startYaw = transform.eulerAngles.y;
            float startPitch = pitch;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / seconds);
                transform.rotation = Quaternion.Euler(0, Mathf.LerpAngle(startYaw, targetYaw, k), 0);
                pitch = Mathf.Lerp(startPitch, targetPitch, k);
                playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                yield return null;
            }
            transform.rotation = Quaternion.Euler(0, targetYaw, 0);
            pitch = targetPitch;
            InputLocked = false;
        }

        /// <summary>Hacia dónde mira la cámara (para saber si algo está en pantalla).</summary>
        public bool IsLookingAt(Vector3 worldPoint, float maxAngle = 30f, float maxDistance = 30f, Transform target = null)
        {
            Vector3 to = worldPoint - playerCamera.transform.position;
            if (to.magnitude > maxDistance) return false;
            if (Vector3.Angle(playerCamera.transform.forward, to) > maxAngle) return false;
            // Que no haya una pared en el medio
            if (Physics.Raycast(playerCamera.transform.position, to.normalized, out var hit, to.magnitude - 0.05f, ~0, QueryTriggerInteraction.Ignore))
                return target != null && hit.transform.IsChildOf(target);
            return true;
        }

        public bool IsLookingAt(Transform target, float maxAngle = 30f, float maxDistance = 30f)
            => IsLookingAt(target.position, maxAngle, maxDistance, target);

        public bool IsInView(Vector3 worldPoint)
        {
            Vector3 vp = playerCamera.WorldToViewportPoint(worldPoint);
            return vp.z > 0 && vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.05f && vp.y < 0.95f;
        }
    }
}
