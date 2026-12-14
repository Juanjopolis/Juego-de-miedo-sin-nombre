using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Sonido en loop pegado a un objeto (heladera, gotera, zumbido de la tele...).</summary>
    public class LoopSound : MonoBehaviour
    {
        public string clipName = "heladera";
        public SoundCategory category = SoundCategory.Ambiente;
        [Range(0, 2)] public float volume = 0.3f;
        [Range(0, 1)] public float spatialBlend = 1f;
        public float minDistance = 1.5f;

        void OnEnable()
        {
            GameAudio.Loop(gameObject, SynthSounds.Get(clipName), category, volume, spatialBlend, minDistance);
        }

        void OnDisable()
        {
            GameAudio.StopLoop(gameObject);
        }
    }
}
