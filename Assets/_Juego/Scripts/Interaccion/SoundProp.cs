using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Cosas de la casa que se pueden tocar porque sí: el botón del inodoro, la guitarra, la foto del abuelo.
    /// Puede sonar, moverse (hundirse, vibrar o hamacarse) y hacer que Luis diga algo distinto cada vez.
    /// </summary>
    public class SoundProp : Interactable
    {
        public string prompt = "Usar";
        [Tooltip("Vacío = no suena.")]
        public string clip = "click";
        public float volume = 0.5f;
        [Tooltip("Segundos hasta que se puede volver a usar.")]
        public float wait = 3f;
        [Tooltip("Lo que piensa Luis (una vez cada tanto).")]
        public string comment;
        [Tooltip("Varias líneas: va diciendo una por vez, en orden.")]
        [TextArea] public string[] lines = new string[0];
        public bool needsPower;
        [Tooltip("Lo que dice cuando está cortada la luz (si no, \"Nada. No hay luz.\" o la línea de siempre).")]
        public string noPowerLine;

        [Header("Lo que se mueve")]
        public Transform part;
        public Vector3 push;
        [Tooltip("Si es mayor que 0, la parte vibra tantos segundos en vez de hundirse.")]
        public float vibrate;
        [Tooltip("Si no es cero, la parte se hamaca estos grados y se va frenando.")]
        public Vector3 swing;
        public float swingSeconds = 5f, swingSpeed = 3f;

        float usedAt = -99f, commentAt = -999f;
        int line;
        Vector3 home;
        Quaternion homeRot;

        void Awake() { if (part != null) { home = part.localPosition; homeRot = part.localRotation; } }

        public override string Prompt => prompt;
        public override bool CanInteract(PlayerController player) => Time.time > usedAt + wait;

        public override void Interact(PlayerController player)
        {
            usedAt = Time.time;
            bool power = LightSwitch.PowerOn;
            bool works = !needsPower || power;
            string sound = works ? clip : "click";
            if (!string.IsNullOrEmpty(sound)) GameAudio.PlayAt(SynthSounds.Get(sound), transform.position, SoundCategory.Efectos, works ? volume : 0.3f, 1f);
            if (!power && !string.IsNullOrEmpty(noPowerLine)) { Subtitles.Comment(noPowerLine); return; }
            if (!works) { Subtitles.Comment("Nada. No hay luz."); return; }
            if (lines.Length > 0) { Subtitles.Comment(lines[line++ % lines.Length]); return; }
            if (string.IsNullOrEmpty(comment) || Time.time < commentAt + 60f) return;
            commentAt = Time.time;
            Subtitles.Comment(comment);
        }

        void Update()
        {
            if (part == null) return;
            float t = Time.time - usedAt;
            if (swing != Vector3.zero)
            {
                if (t > swingSeconds + 0.2f) return;
                float s = Mathf.Sin(t * swingSpeed) * Mathf.Pow(Mathf.Clamp01(1f - t / swingSeconds), 1.5f);
                part.localRotation = homeRot * Quaternion.Euler(swing * s);
                return;
            }
            float end = vibrate > 0f ? vibrate : 0.5f;
            if (t > end + 0.2f) return;
            float k = vibrate > 0f ? Mathf.Sin(t * 260f) * Mathf.Clamp01(1f - t / end) : Mathf.Clamp01(Mathf.Min(t / 0.07f, (end - t) / 0.2f));
            part.localPosition = home + push * k;
        }
    }
}
