using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Canilla: gira la llave, cae el chorro y suena. La puede usar Luis o la historia (Run).</summary>
    public class Faucet : Interactable
    {
        public Transform[] knobs;
        public Transform stream;
        [Tooltip("Si Luis la puede abrir con E.")]
        public bool usable = true;
        [Tooltip("Se cierra sola a los tantos segundos (0 = nunca).")]
        public float closeAfter = 7f;

        public bool Running { get; private set; }
        float open, offAt;
        Vector3 streamScale;

        void Awake()
        {
            streamScale = stream.localScale;
            stream.gameObject.SetActive(false);
        }

        public override string Prompt => Running ? "Cerrar la canilla" : "Abrir la canilla";
        public override bool CanInteract(PlayerController player) => usable;
        public override void Interact(PlayerController player) => Run(!Running);

        public void Run(bool on)
        {
            if (on == Running) return;
            Running = on;
            offAt = Time.time + closeAfter;
            GameAudio.PlayAt(SynthSounds.Get("picaporte"), transform.position, SoundCategory.Efectos, 0.12f, 1f, 1.5f);
            if (on) GameAudio.Loop(stream.parent.gameObject, SynthSounds.Get("canilla"), SoundCategory.Efectos, 0.35f, 1f, 1.2f);
            else GameAudio.StopLoop(stream.parent.gameObject);
        }

        void Update()
        {
            if (Running && usable && closeAfter > 0f && Time.time > offAt) Run(false);
            float to = Running ? 1f : 0f;
            if (Mathf.Approximately(open, to) && !Running) return;
            open = Mathf.MoveTowards(open, to, Time.deltaTime / 0.35f);
            foreach (var k in knobs) k.localRotation = Quaternion.Euler(0f, open * 110f, 0f);
            bool wet = open > 0.35f;
            if (stream.gameObject.activeSelf != wet) stream.gameObject.SetActive(wet);
            // El chorro tiembla apenas
            float w = open * (1f + 0.12f * Mathf.Sin(Time.time * 47f) + 0.08f * Mathf.Sin(Time.time * 83f));
            stream.localScale = new Vector3(streamScale.x * w, streamScale.y, streamScale.z * w);
        }
    }
}
