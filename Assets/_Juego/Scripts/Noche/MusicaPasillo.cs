using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// La música del pasillo: cinco capas que se van sumando (un drone, violonchelos, violines que raspan, voces, el golpe final).
    /// Sube de a poquito mientras Luis duda, y con ella la vista se tuerce, el pasillo se estira y el corazón se acelera.
    /// Cuando elige, se corta de golpe.
    /// </summary>
    public class MusicaPasillo : MonoBehaviour
    {
        const int Layers = 5;
        public PlayerController player;
        /// <summary>Hasta dónde puede subir (0 a 1) y cuánto por segundo.</summary>
        public float goal = 0.2f, perSecond = 0.02f;
        public float Level { get; private set; }

        readonly CategorizedSource[] layers = new CategorizedSource[Layers];
        CategorizedSource heart;
        AudioSource heartSrc;
        float nextWhisper = 9f;

        public static MusicaPasillo Begin(PlayerController p)
        {
            var m = new GameObject("Musica_Pasillo").AddComponent<MusicaPasillo>();
            m.player = p;
            return m;
        }

        void Awake()
        {
            for (int i = 0; i < Layers; i++)
            {
                var go = new GameObject("Capa_" + (i + 1));
                go.transform.SetParent(transform, false);
                layers[i] = GameAudio.Loop(go, SynthSounds.Get("pasillo", i), SoundCategory.Musica, 0f, 0f);
            }
            var h = new GameObject("Latido");
            h.transform.SetParent(transform, false);
            heart = GameAudio.Loop(h, SynthSounds.Get("latido_loop"), SoundCategory.Sustos, 0f, 0f);
            heartSrc = h.GetComponent<AudioSource>();
        }

        void Update()
        {
            Level = Mathf.MoveTowards(Level, goal, perSecond * Time.deltaTime * (goal < Level ? 4f : 1f));
            for (int i = 0; i < Layers; i++)
            {
                float v = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Level * Layers * 1.1f - i + 0.25f));
                layers[i].baseVolume = v * Mathf.Lerp(0.75f, 1.15f, Level);
                layers[i].Apply();
            }
            heart.baseVolume = Mathf.Lerp(0f, 0.95f, (Level - 0.15f) * 1.3f);
            heart.Apply();
            heartSrc.pitch = Mathf.Lerp(0.85f, 1.65f, Level);

            Sobresalto.SetAngustia(Mathf.Clamp01(Level * 1.05f), 0.6f);
            // El pasillo se estira: el fondo se va para atrás
            player.Fov = 70f + Level * (13f + 4f * Mathf.Sin(Time.time * 0.8f));
            player.AddShake(Level * Level * 0.012f);

            nextWhisper -= Time.deltaTime * (0.4f + Level * 1.6f);
            if (nextWhisper <= 0f && Level > 0.25f)
            {
                nextWhisper = Random.Range(7f, 12f);
                var cam = player.playerCamera.transform;
                Vector3 side = cam.right * (Random.value < 0.5f ? -0.7f : 0.7f) - cam.forward * 0.6f;
                string clip = Random.value < 0.55f ? "susurros" : Random.value < 0.5f ? "chistido" : "respira_ella";
                GameAudio.PlayAt(SynthSounds.Get(clip), cam.position + side, SoundCategory.Sustos, Mathf.Lerp(0.35f, 0.9f, Level), 0.8f);
            }
        }

        /// <summary>Silencio de golpe.</summary>
        public void Cut()
        {
            Sobresalto.SetAngustia(0f, 0.35f);
            player.Fov = 70f;
            Destroy(gameObject);
        }
    }
}
