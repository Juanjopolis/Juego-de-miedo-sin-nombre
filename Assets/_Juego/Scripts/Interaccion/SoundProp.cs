using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Cosas de la casa que se pueden tocar porque sí: el botón del inodoro, la guitarra, la radio.</summary>
    public class SoundProp : Interactable
    {
        public string prompt = "Usar";
        public string clip = "click";
        public float volume = 0.5f;
        [Tooltip("Segundos hasta que se puede volver a usar.")]
        public float wait = 3f;
        [Tooltip("Lo que piensa Luis (una vez cada tanto).")]
        public string comment;
        public bool needsPower;

        [Header("Lo que se mueve")]
        public Transform part;
        public Vector3 push;
        [Tooltip("Si es mayor que 0, la parte vibra tantos segundos en vez de hundirse.")]
        public float vibrate;

        float usedAt = -99f, commentAt = -999f;
        Vector3 home;

        void Awake() { if (part != null) home = part.localPosition; }

        public override string Prompt => prompt;
        public override bool CanInteract(PlayerController player) => Time.time > usedAt + wait;

        public override void Interact(PlayerController player)
        {
            usedAt = Time.time;
            bool works = !needsPower || LightSwitch.PowerOn;
            GameAudio.PlayAt(SynthSounds.Get(works ? clip : "click"), transform.position, SoundCategory.Efectos, works ? volume : 0.3f, 1f);
            if (!works) { Subtitles.Comment("Nada. No hay luz."); return; }
            if (string.IsNullOrEmpty(comment) || Time.time < commentAt + 60f) return;
            commentAt = Time.time;
            Subtitles.Comment(comment);
        }

        void Update()
        {
            if (part == null) return;
            float t = Time.time - usedAt;
            float end = vibrate > 0f ? vibrate : 0.5f;
            if (t > end + 0.2f) return;
            float k = vibrate > 0f ? Mathf.Sin(t * 260f) * Mathf.Clamp01(1f - t / end) : Mathf.Clamp01(Mathf.Min(t / 0.07f, (end - t) / 0.2f));
            part.localPosition = home + push * k;
        }
    }
}
