using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Llave de luz de una habitación (luz de techo). Si se corta la luz de la casa (tormenta), no anda.
    /// </summary>
    public class LightSwitch : Interactable
    {
        public string roomName = "pieza";
        public Light[] lights;
        public Renderer[] bulbs;
        public bool isOn;
        [Tooltip("Si es false, Luis no la quiere prender (con un motivo).")]
        public bool usable = true;
        public string notUsableThought = "Mejor no. Si prendo la luz grande no me duermo más.";

        [Header("Lo que se mueve")]
        [Tooltip("La tecla: se hunde de un lado o del otro.")]
        public Transform rocker;
        [Tooltip("Lucecita naranja que ayuda a encontrarla a oscuras.")]
        public Renderer pilot;
        public float rockerAngle = 11f;
        float rock = 99f;

        public static bool PowerOn { get; private set; } = true;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        void Start() => Apply();

        void Update()
        {
            float to = isOn ? rockerAngle : -rockerAngle;
            if (rocker == null || rock == to) return;
            rock = rock > 90f ? to : Mathf.MoveTowards(rock, to, rockerAngle * 2f / 0.07f * Time.deltaTime);
            rocker.localRotation = Quaternion.Euler(rock, 0f, 0f);
        }

        public override string Prompt => (isOn && PowerOn ? "Apagar la luz de " : "Prender la luz de ") + roomName;

        public override void Interact(PlayerController player)
        {
            GameAudio.PlayAt(SynthSounds.Get("interruptor"), transform.position, SoundCategory.Efectos, 0.7f);
            if (!PowerOn) { Subtitles.Comment("No hay luz. Se cortó con la tormenta."); isOn = !isOn; Apply(); return; }
            if (!usable && !isOn) { Subtitles.Comment(notUsableThought); return; }
            isOn = !isOn;
            Apply();
        }

        public void SetOn(bool on)
        {
            isOn = on;
            Apply();
        }

        public void Apply()
        {
            bool lit = isOn && PowerOn;
            foreach (var l in lights) if (l != null) l.enabled = lit;
            if (pilot != null) pilot.enabled = PowerOn && !isOn;
            foreach (var b in bulbs)
            {
                if (b == null) continue;
                var block = new MaterialPropertyBlock();
                b.GetPropertyBlock(block);
                block.SetColor(EmissionColor, lit ? new Color(1f, 0.9f, 0.75f) * 1.5f : Color.black);
                b.SetPropertyBlock(block);
            }
        }

        public static void SetHousePower(bool on)
        {
            PowerOn = on;
            Apagon.Set(!on);
            foreach (var s in FindObjectsByType<LightSwitch>(FindObjectsInactive.Include)) s.Apply();
        }
    }
}
