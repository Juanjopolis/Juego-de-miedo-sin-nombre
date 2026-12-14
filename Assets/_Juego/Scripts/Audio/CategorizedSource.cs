using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Le pone a un AudioSource el volumen de su canal, y lo actualiza si cambian las opciones.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class CategorizedSource : MonoBehaviour
    {
        public SoundCategory category = SoundCategory.Efectos;
        [Range(0f, 2f)] public float baseVolume = 1f;
        AudioSource src;

        void Awake() => src = GetComponent<AudioSource>();

        public void Apply()
        {
            if (src == null) src = GetComponent<AudioSource>();
            src.volume = Mathf.Clamp01(baseVolume * GameAudio.Volume(category));
        }

        void Update() => Apply();

        /// <summary>Cambia el volumen de a poco (por ejemplo, la lluvia que afloja).</summary>
        public void FadeTo(float target, float seconds)
        {
            StopAllCoroutines();
            StartCoroutine(Fade(target, seconds));
        }

        System.Collections.IEnumerator Fade(float target, float seconds)
        {
            float start = baseVolume;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                baseVolume = Mathf.Lerp(start, target, t / seconds);
                yield return null;
            }
            baseVolume = target;
        }
    }
}
