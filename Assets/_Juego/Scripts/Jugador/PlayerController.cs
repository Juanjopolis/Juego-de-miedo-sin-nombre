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
        public float mouseSensitivity = 0.08f;
        public float maxPitch = 85f;

        [Header("Altura (chico de 14 años)")]
        public float standingEyeHeight = 1.55f;
        public float crouchEyeHeight = 1.0f;

        [Header("Balanceo al caminar")]
        public float bobFrequency = 1.8f;
        public float bobAmplitude = 0.025f;

        public bool IsLying { get; private set; }
        public bool InputLocked { get; set; }

        CharacterController controller;
        float pitch;
        float verticalVelocity;
        float currentEyeHeight;
        float bobTimer;

        // Estado acostado
        Bed currentBed;
        Vector3 savedPosition;
        Quaternion savedRotation;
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
            LockCursor(true);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            // Esc suelta el mouse; clic lo vuelve a capturar.
            if (keyboard.escapeKey.wasPressedThisFrame) LockCursor(false);
            if (Cursor.lockState != CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame) LockCursor(true);

            if (InputLocked || Cursor.lockState != CursorLockMode.Locked) return;

            Vector2 look = mouse.delta.ReadValue() * mouseSensitivity;

            if (IsLying)
            {
                UpdateLying(look);
                return;
            }

            // Mirar
            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -maxPitch, maxPitch);

            // Agacharse
            bool crouching = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            float targetEye = crouching ? crouchEyeHeight : standingEyeHeight;
            currentEyeHeight = Mathf.Lerp(currentEyeHeight, targetEye, Time.deltaTime * 8f);

            // Caminar
            Vector2 move = Vector2.zero;
            if (keyboard.wKey.isPressed) move.y += 1f;
            if (keyboard.sKey.isPressed) move.y -= 1f;
            if (keyboard.dKey.isPressed) move.x += 1f;
            if (keyboard.aKey.isPressed) move.x -= 1f;
            move = Vector2.ClampMagnitude(move, 1f);

            float speed = crouching ? crouchSpeed : (keyboard.leftShiftKey.isPressed ? fastSpeed : walkSpeed);
            Vector3 horizontal = (transform.right * move.x + transform.forward * move.y) * speed;

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -1f;
            verticalVelocity += gravity * Time.deltaTime;

            controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);

            // Balanceo suave de la cabeza
            float bob = 0f;
            if (move.sqrMagnitude > 0.01f && controller.isGrounded)
            {
                bobTimer += Time.deltaTime * bobFrequency * (speed / walkSpeed) * Mathf.PI * 2f;
                bob = Mathf.Sin(bobTimer) * bobAmplitude;
            }
            else
            {
                bobTimer = 0f;
            }

            playerCamera.transform.localPosition = new Vector3(0f, currentEyeHeight + bob, 0f);
            playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void UpdateLying(Vector2 look)
        {
            // Acostado: se puede girar la cabeza, pero con límites.
            lyingYaw = Mathf.Clamp(lyingYaw + look.x, -80f, 80f);
            lyingPitch = Mathf.Clamp(lyingPitch - look.y, -80f, 30f);
            Transform head = currentBed.headPoint;
            playerCamera.transform.SetPositionAndRotation(
                head.position,
                head.rotation * Quaternion.Euler(lyingPitch, lyingYaw, 0f));
        }

        public void LieDown(Bed bed)
        {
            if (IsLying) return;
            currentBed = bed;
            IsLying = true;
            savedPosition = transform.position;
            savedRotation = transform.rotation;
            controller.enabled = false;
            lyingYaw = 0f;
            lyingPitch = -60f; // arranca mirando al techo, un poco hacia la puerta
        }

        public void GetUp()
        {
            if (!IsLying) return;
            IsLying = false;
            Transform standPoint = currentBed.standPoint != null ? currentBed.standPoint : null;
            if (standPoint != null)
            {
                transform.SetPositionAndRotation(standPoint.position, Quaternion.Euler(0f, standPoint.eulerAngles.y, 0f));
            }
            else
            {
                transform.SetPositionAndRotation(savedPosition, savedRotation);
            }
            controller.enabled = true;
            pitch = 0f;
            playerCamera.transform.localPosition = new Vector3(0f, standingEyeHeight, 0f);
            playerCamera.transform.localRotation = Quaternion.identity;
            currentBed = null;
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
