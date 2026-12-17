using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Lo que le pasa a la vista de Luis cuando se asusta. Dos cosas distintas:
    /// - Golpe: un latigazo corto (la imagen se estira, se separan los colores, la cabeza da un tirón y tiembla).
    /// - Angustia: algo que crece de a poco (se cierran los bordes, la imagen se tuerce y respira, se va el color).
    /// </summary>
    [DefaultExecutionOrder(80)]
    public class Sobresalto : MonoBehaviour
    {
        static Sobresalto instance;
        static Sobresalto Get()
        {
            if (instance == null) instance = new GameObject("Sobresalto").AddComponent<Sobresalto>();
            return instance;
        }

        Volume volume;
        ChromaticAberration colors;
        LensDistortion lens;
        Vignette edges;
        FilmGrain grain;
        ColorAdjustments color;

        float hit, hitSpeed = 1f, jerk;
        float dread, dreadGoal, dreadSpeed = 0.5f;

        /// <summary>Inclinación de la cabeza, en grados (la suma la cámara de Luis).</summary>
        public static float Roll => instance == null ? 0f : instance.roll;
        /// <summary>Cuánto se abre o se cierra el campo de visión, en grados.</summary>
        public static float Zoom => instance == null ? 0f : instance.zoom;
        public static float Angustia => instance == null ? 0f : instance.dread;
        float roll, zoom;

        /// <summary>Un susto. fuerza 0 a 1.</summary>
        public static void Golpe(float fuerza, float segundos = 0.9f)
        {
            var s = Get();
            s.hit = Mathf.Max(s.hit, fuerza);
            s.hitSpeed = 1f / Mathf.Max(0.1f, segundos);
            s.jerk = Random.value < 0.5f ? -1f : 1f;
            var p = FindAnyObjectByType<PlayerController>();
            if (p != null) p.AddShake(fuerza * 0.11f);
        }

        /// <summary>La angustia tiende a este nivel (0 a 1), a tanto por segundo.</summary>
        public static void SetAngustia(float nivel, float porSegundo = 0.5f)
        {
            if (instance == null && nivel <= 0f) return;
            var s = Get();
            s.dreadGoal = nivel;
            s.dreadSpeed = porSegundo;
        }

        /// <summary>Todo normal de golpe (al cargar o saltar de momento).</summary>
        public static void Calmar()
        {
            if (instance == null) return;
            instance.hit = instance.dread = instance.dreadGoal = 0f;
            instance.LateUpdate();
        }

        void Awake()
        {
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 30;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            colors = p.Add<ChromaticAberration>(); colors.intensity.Override(0f);
            lens = p.Add<LensDistortion>(); lens.intensity.Override(0f); lens.scale.Override(1f);
            edges = p.Add<Vignette>(); edges.intensity.Override(0.32f); edges.smoothness.Override(0.5f);
            grain = p.Add<FilmGrain>(); grain.intensity.Override(0.25f);
            color = p.Add<ColorAdjustments>(); color.saturation.Override(-25f); color.contrast.Override(12f);
            volume.sharedProfile = p;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            hit = Mathf.MoveTowards(hit, 0f, dt * hitSpeed);
            dread = Mathf.MoveTowards(dread, dreadGoal, dt * dreadSpeed);
            float k = hit * hit, t = Time.time;
            // La respiración de la angustia: lenta al principio, entrecortada al final
            float breath = Mathf.Sin(t * Mathf.Lerp(1.6f, 4.2f, dread) + Mathf.Sin(t * 0.7f) * 2f);
            float shiver = dread > 0.6f ? (Mathf.PerlinNoise(t * 9f, 3f) - 0.5f) * (dread - 0.6f) : 0f;

            volume.weight = hit > 0.001f || dread > 0.001f ? 1f : 0f;
            colors.intensity.value = Mathf.Clamp01(0.08f + k * 1.1f + dread * dread * 0.75f + shiver);
            lens.intensity.value = Mathf.Clamp(-0.55f * k + dread * (0.16f + 0.1f * breath) + shiver * 0.4f, -0.9f, 0.9f);
            lens.scale.value = 1f + 0.12f * k + dread * 0.04f;
            edges.intensity.value = Mathf.Clamp01(0.32f + 0.2f * k + dread * (0.2f + 0.04f * breath));
            grain.intensity.value = Mathf.Clamp01(0.25f + 0.5f * k + dread * 0.5f);
            color.saturation.value = Mathf.Lerp(-25f, -70f, Mathf.Max(k, dread));
            color.contrast.value = 12f + 14f * Mathf.Max(k, dread);

            roll = jerk * k * 7f * Mathf.Cos((1f - hit) * 14f) + dread * (Mathf.Sin(t * 0.55f) * 5.5f + breath * 0.8f);
            zoom = -10f * k + dread * 3f * breath;
        }
    }
}
