using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// El celular de Luis (versión prototipo): Tab lo saca o lo guarda, F prende la linterna.
    /// Es un objeto 3D en la mano con la pantalla funcionando: hora, fecha y batería.
    /// </summary>
    public class PhoneController : MonoBehaviour
    {
        [Header("Partes del celular")]
        [Tooltip("El objeto del celular (hijo de la cámara).")]
        public Transform phone;
        public Light flashlight;
        [Tooltip("Luz muy débil de la pantalla, que ilumina apenas la cara y lo que está cerca.")]
        public Light screenGlow;

        [Header("Pantalla")]
        public Text timeText;
        public Text dateText;
        public Text batteryText;
        public Text flashlightText;

        [Header("Posiciones (relativas a la cámara)")]
        public Vector3 raisedPosition = new Vector3(0.11f, -0.09f, 0.3f);
        public Vector3 raisedEuler = new Vector3(-8f, -6f, 0f);
        public Vector3 loweredPosition = new Vector3(0.16f, -0.45f, 0.25f);
        public Vector3 loweredEuler = new Vector3(40f, -6f, 0f);
        public float moveSpeed = 7f;

        [Header("Batería")]
        [Range(0, 100)] public float battery = 64f;
        [Tooltip("Porcentaje que baja por minuto real con la pantalla prendida.")]
        public float drainPerMinute = 0.5f;
        [Tooltip("Cuántas veces más rápido baja con la linterna.")]
        public float flashlightDrainMultiplier = 3f;

        public string dateLabel = "domingo, 14 de diciembre";

        public bool IsRaised { get; private set; }
        public bool FlashlightOn => flashlight != null && flashlight.enabled;

        float blend; // 0 guardado, 1 en la mano

        void Start()
        {
            IsRaised = false;
            blend = 0f;
            if (flashlight != null) flashlight.enabled = false;
            ApplyPose();
            phone.gameObject.SetActive(false);
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && Cursor.lockState == CursorLockMode.Locked)
            {
                if (keyboard.tabKey.wasPressedThisFrame) SetRaised(!IsRaised);
                if (keyboard.fKey.wasPressedThisFrame)
                {
                    if (!IsRaised) SetRaised(true);
                    flashlight.enabled = !flashlight.enabled;
                }
            }

            // Animación de sacar / guardar
            float target = IsRaised ? 1f : 0f;
            blend = Mathf.MoveTowards(blend, target, Time.deltaTime * moveSpeed * 0.5f);
            ApplyPose();
            if (!IsRaised && blend <= 0f && phone.gameObject.activeSelf) phone.gameObject.SetActive(false);

            UpdateBattery();
            UpdateScreen();
        }

        void SetRaised(bool raised)
        {
            IsRaised = raised;
            if (raised) phone.gameObject.SetActive(true);
            else if (flashlight != null) flashlight.enabled = false; // al guardarlo se apaga la linterna
        }

        void ApplyPose()
        {
            float t = Mathf.SmoothStep(0f, 1f, blend);
            phone.localPosition = Vector3.Lerp(loweredPosition, raisedPosition, t);
            phone.localRotation = Quaternion.Slerp(Quaternion.Euler(loweredEuler), Quaternion.Euler(raisedEuler), t);
        }

        void UpdateBattery()
        {
            if (!IsRaised) return;
            float rate = drainPerMinute * (FlashlightOn ? flashlightDrainMultiplier : 1f);
            battery = Mathf.Max(0f, battery - rate * Time.deltaTime / 60f);
            if (battery <= 0f && flashlight != null) flashlight.enabled = false;
        }

        void UpdateScreen()
        {
            if (!phone.gameObject.activeSelf) return;
            if (timeText != null) timeText.text = NightClock.Instance != null ? NightClock.Instance.Formatted : "--:--";
            if (dateText != null) dateText.text = dateLabel;
            if (batteryText != null)
            {
                int pct = Mathf.CeilToInt(battery);
                batteryText.text = pct + "%";
                batteryText.color = pct <= 15 ? new Color(1f, 0.35f, 0.3f) : Color.white;
            }
            if (flashlightText != null) flashlightText.text = FlashlightOn ? "Linterna: prendida" : "F: linterna";
            if (screenGlow != null) screenGlow.enabled = battery > 0f;
        }
    }
}
