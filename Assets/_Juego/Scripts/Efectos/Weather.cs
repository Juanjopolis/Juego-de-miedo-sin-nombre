using System.Collections;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Clima de la noche: grillos y viento al principio, tormenta con rayos a las 3:00,
    /// y la lluvia que afloja hasta casi silencio en la calma falsa.
    /// </summary>
    public class Weather : MonoBehaviour
    {
        public static Weather Instance { get; private set; }

        public Light moon;
        public Light lightning;
        [Tooltip("Lugares de donde sale la lluvia (ventanas).")]
        public Transform[] rainPoints;
        public GameObject crickets;
        public Sky sky;

        public bool Storm { get; private set; }
        public event System.Action Flash;

        CategorizedSource[] rainSources;
        float moonBase;
        float nextFlash;
        bool autoLightning;

        void Awake()
        {
            Instance = this;
            moonBase = moon != null ? moon.intensity : 1f;
            if (lightning != null) lightning.enabled = false;
        }

        void Start() => StartCoroutine(Ambience());

        public void SetStorm(bool on, bool instant = false)
        {
            Storm = on;
            autoLightning = on;
            nextFlash = Time.time + (instant ? 4f : 1.5f);
            if (rainSources == null)
            {
                rainSources = new CategorizedSource[rainPoints.Length];
                for (int i = 0; i < rainPoints.Length; i++)
                {
                    rainSources[i] = GameAudio.Loop(rainPoints[i].gameObject, SynthSounds.Get("lluvia"), SoundCategory.Ambiente, 0f, 0.9f, 3f);
                    rainPoints[i].GetComponent<AudioSource>().time = i * 1.7f % 8f;
                }
            }
            foreach (var r in rainSources)
            {
                if (instant) r.baseVolume = on ? 1f : 0f;
                else r.FadeTo(on ? 1f : 0f, 6f);
            }
            if (crickets != null)
            {
                var c = crickets.GetComponent<CategorizedSource>();
                if (c != null) { if (instant) c.baseVolume = on ? 0f : 1f; else c.FadeTo(on ? 0f : 1f, 4f); }
            }
            if (sky != null) sky.SetStorm(on);
            if (moon != null) moon.intensity = on ? moonBase * 0.35f : moonBase;
        }

        /// <summary>La lluvia va bajando hasta casi silencio (5:15).</summary>
        public void Calm(float seconds)
        {
            autoLightning = false;
            if (sky != null) sky.CalmRain();
            if (rainSources == null) return;
            foreach (var r in rainSources) r.FadeTo(0.12f, seconds);
        }

        void Update()
        {
            if (autoLightning && Time.time > nextFlash)
            {
                StartCoroutine(Strike(Random.value < 0.5f));
                nextFlash = Time.time + Random.Range(12f, 28f);
            }
        }

        /// <summary>Un rayo: luz muy fuerte 0,1-0,3 s (a veces doble) y el trueno 1-3 s después.</summary>
        public IEnumerator Strike(bool doubleFlash, float thunderDelay = -1f)
        {
            Flash?.Invoke();
            if (sky != null) sky.Flash();
            if (lightning != null)
            {
                lightning.enabled = true;
                yield return new WaitForSeconds(Random.Range(0.08f, 0.2f));
                lightning.enabled = false;
                if (doubleFlash)
                {
                    yield return new WaitForSeconds(0.08f);
                    lightning.enabled = true;
                    yield return new WaitForSeconds(0.12f);
                    lightning.enabled = false;
                }
            }
            float delay = thunderDelay >= 0 ? thunderDelay : Random.Range(1f, 3f);
            yield return new WaitForSeconds(delay);
            GameAudio.Play2D(SynthSounds.Get(Random.value < 0.5f ? "trueno" : "trueno2"), SoundCategory.Ambiente, 0.9f);
        }

        /// <summary>Sonidos de fondo al azar: perros, motos (antes de la tormenta).</summary>
        IEnumerator Ambience()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(35f, 80f));
                if (Storm) continue;
                Vector3 far = new Vector3(Random.Range(-25f, 25f), 1f, Random.Range(-20f, 30f));
                if (Random.value < 0.6f) GameAudio.PlayAt(SynthSounds.Get("perro"), far, SoundCategory.Ambiente, 0.35f, 6f);
                else GameAudio.PlayAt(SynthSounds.Get("moto"), far, SoundCategory.Ambiente, 0.4f, 8f);
            }
        }
    }
}
