using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Todo el sonido pasa por acá, así el volumen de cada canal (Opciones) se aplica en todos lados.
    /// </summary>
    public static class GameAudio
    {
        public static float Volume(SoundCategory category)
        {
            float cat = category switch
            {
                SoundCategory.Ambiente => GameSettings.AmbienceVolume,
                SoundCategory.Voces => GameSettings.VoiceVolume,
                SoundCategory.Musica => GameSettings.MusicVolume,
                _ => GameSettings.EffectsVolume, // Efectos y Sustos comparten el control de "Efectos"
            };
            float duck = category == SoundCategory.Sustos || category == SoundCategory.Voces ? 1f : Ducking;
            return GameSettings.MasterVolume * cat * duck;
        }

        static float duckDepth = 1f, duckStart = -99f, duckHold, duckRelease = 1f;

        /// <summary>Baja de golpe todo menos los sustos y las voces: el silencio de antes hace que el susto pegue más.</summary>
        public static void Duck(float depth, float hold, float release)
        {
            duckDepth = depth; duckStart = Time.time; duckHold = hold; duckRelease = Mathf.Max(0.01f, release);
        }

        static float Ducking
        {
            get
            {
                float t = Time.time - duckStart;
                if (t < 0f || t > duckHold + duckRelease) return 1f;
                if (t < 0.12f) return Mathf.Lerp(1f, duckDepth, t / 0.12f);
                return t < duckHold ? duckDepth : Mathf.Lerp(duckDepth, 1f, (t - duckHold) / duckRelease);
            }
        }

        /// <summary>Sonido en un punto del mundo (3D).</summary>
        public static AudioSource PlayAt(AudioClip clip, Vector3 position, SoundCategory category, float volume = 1f, float minDistance = 1.5f, float pitch = 1f)
        {
            if (clip == null) return null;
            var go = new GameObject("Sonido_" + clip.name);
            go.transform.position = position;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.spatialBlend = 1f;
            src.minDistance = minDistance;
            src.maxDistance = 30f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.pitch = pitch;
            src.dopplerLevel = 0f;
            var cat = go.AddComponent<CategorizedSource>();
            cat.category = category;
            cat.baseVolume = volume;
            cat.Apply();
            src.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
            return src;
        }

        /// <summary>Sonido "en tu cabeza" (2D), por ejemplo los sustos fuertes.</summary>
        public static AudioSource Play2D(AudioClip clip, SoundCategory category, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return null;
            var go = new GameObject("Sonido2D_" + clip.name);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.spatialBlend = 0f;
            src.pitch = pitch;
            src.ignoreListenerPause = false;
            var cat = go.AddComponent<CategorizedSource>();
            cat.category = category;
            cat.baseVolume = volume;
            cat.Apply();
            src.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
            return src;
        }

        /// <summary>Crea (o reutiliza) un loop pegado a un objeto, por ejemplo la lluvia o la heladera.</summary>
        public static CategorizedSource Loop(GameObject host, AudioClip clip, SoundCategory category, float volume, float spatialBlend = 1f, float minDistance = 2f)
        {
            var src = host.GetComponent<AudioSource>();
            if (src == null) src = host.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.spatialBlend = spatialBlend;
            src.minDistance = minDistance;
            src.maxDistance = 30f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.dopplerLevel = 0f;
            var cat = host.GetComponent<CategorizedSource>();
            if (cat == null) cat = host.AddComponent<CategorizedSource>();
            cat.category = category;
            cat.baseVolume = volume;
            cat.Apply();
            if (!src.isPlaying) src.Play();
            return cat;
        }

        public static void StopLoop(GameObject host)
        {
            if (host == null) return;
            var src = host.GetComponent<AudioSource>();
            if (src != null) src.Stop();
        }
    }
}
