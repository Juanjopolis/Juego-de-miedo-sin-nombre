using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Ambiente de noche hecho por código (grillos + un poco de viento), para no depender
    /// de archivos de sonido en el prototipo. Cuando tengamos grabaciones reales, se reemplaza
    /// por un AudioClip normal en el mismo AudioSource.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class NightAmbience : MonoBehaviour
    {
        [Tooltip("Duración del loop generado, en segundos.")]
        public float loopSeconds = 12f;
        [Range(0f, 1f)] public float cricketVolume = 0.12f;
        [Range(0f, 1f)] public float windVolume = 0.10f;
        public int seed = 1407;

        void Start()
        {
            var source = GetComponent<AudioSource>();
            source.clip = Generate();
            source.loop = true;
            source.Play();
        }

        AudioClip Generate()
        {
            int rate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            int length = Mathf.CeilToInt(loopSeconds * rate);
            var data = new float[length];
            var rng = new System.Random(seed);

            // Grillos: cada uno con su tono y su ritmo. Tres "cri" seguidos y una pausa.
            float[] freqs = { 4400f, 4750f, 5150f };
            float[] gains = { 1f, 0.6f, 0.4f };
            for (int c = 0; c < freqs.Length; c++)
            {
                double t = rng.NextDouble() * 0.5;
                while (t < loopSeconds - 0.3)
                {
                    int pulses = 2 + rng.Next(3);
                    for (int p = 0; p < pulses; p++)
                    {
                        AddChirp(data, rate, t + p * 0.045, 0.028, freqs[c], gains[c] * cricketVolume);
                    }
                    t += 0.35 + rng.NextDouble() * 0.6;
                }
            }

            // Viento: ruido marrón suave, con ráfagas lentas. Se funde en los bordes para que el loop no "salte".
            double brown = 0;
            for (int i = 0; i < length; i++)
            {
                brown += (rng.NextDouble() * 2 - 1) * 0.02;
                brown *= 0.997;
                float time = (float)i / rate;
                float gust = 0.55f + 0.45f * Mathf.Sin(time * Mathf.PI * 2f / loopSeconds * 2f) * Mathf.Sin(time * 0.9f + 1.3f);
                data[i] += (float)brown * windVolume * 3f * gust;
            }
            int fade = rate / 2;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                // Crossfade del principio con el final
                float head = data[i];
                float tail = data[length - fade + i];
                data[length - fade + i] = tail * (1f - k) + head * k;
            }

            var clip = AudioClip.Create("AmbienteNoche_Procedural", length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void AddChirp(float[] data, int rate, double start, double duration, float freq, float gain)
        {
            int s0 = (int)(start * rate);
            int n = (int)(duration * rate);
            for (int i = 0; i < n && s0 + i < data.Length; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Sin(Mathf.PI * i / n); // sube y baja
                env *= env;
                // Un poco de modulación rápida, como el raspado del ala
                float am = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 180f * t);
                data[s0 + i] += Mathf.Sin(2f * Mathf.PI * freq * t) * env * am * gain;
            }
        }
    }
}
