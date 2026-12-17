using System.Collections;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Alguien golpea la puerta como para tirarla abajo: la hoja salta en el marco con cada golpe,
    /// cae polvo, y la casa entera tiembla según qué tan cerca esté Luis.
    /// </summary>
    public class GolpesPuerta : MonoBehaviour
    {
        // Cuándo pega cada golpe adentro de cada grabación (golpes_puerta_1, _2 y _3)
        static readonly float[][] Times =
        {
            new[] { 0f, 0.55f, 1.05f, 1.5f },
            new[] { 0f, 0.36f, 0.72f, 1.08f, 1.5f, 1.95f },
            new[] { 0f, 0.8f, 1.1f, 1.4f, 1.7f, 2.0f, 2.6f },
        };

        public Door door;
        ParticleSystem dust;
        int series;

        public static GolpesPuerta On(Door d)
        {
            if (!d.TryGetComponent<GolpesPuerta>(out var g)) { g = d.gameObject.AddComponent<GolpesPuerta>(); g.door = d; }
            return g;
        }

        /// <summary>Una tanda de golpes. Devuelve cuánto dura.</summary>
        public float Bang(float volume = 1f)
        {
            int v = series++ % Times.Length;
            var clip = SynthSounds.Get("golpes_puerta", v);
            // Se escucha en toda la casa: cerca viene de la puerta, lejos retumba igual
            var src = GameAudio.PlayAt(clip, transform.position + transform.right * -0.5f + Vector3.up * 1.2f, SoundCategory.Sustos, volume, 11f);
            if (src != null) { src.maxDistance = 60f; src.spatialBlend = 0.75f; }
            StartCoroutine(Shake(Times[v]));
            return Times[v][^1];
        }

        IEnumerator Shake(float[] times)
        {
            var player = FindAnyObjectByType<PlayerController>();
            float start = Time.time;
            foreach (float at in times)
            {
                while (Time.time < start + at) yield return null;
                door.Jolt(1f);
                float near = player == null ? 0f : Mathf.Clamp01(1.15f - Vector3.Distance(player.transform.position, transform.position) / 11f);
                if (player != null) player.AddShake(Mathf.Lerp(0.012f, 0.07f, near));
                if (near > 0.45f) Sobresalto.Golpe(0.3f * near, 0.35f);
                Dust();
            }
        }

        void Dust()
        {
            if (dust == null)
            {
                var go = new GameObject("Polvo_Puerta");
                go.transform.SetParent(transform.parent, false);
                go.transform.position = transform.position + transform.right * -0.5f + Vector3.up * 2.08f + transform.forward * -0.1f;
                dust = go.AddComponent<ParticleSystem>();
                dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = dust.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.9f);
                main.startSpeed = 0.15f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.022f);
                main.startColor = new Color(0.75f, 0.7f, 0.62f, 0.5f);
                main.gravityModifier = 0.22f;
                main.playOnAwake = false;
                var em = dust.emission; em.rateOverTime = 0f;
                var shape = dust.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(1f, 0.03f, 0.06f);
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.material = new Material(Shader.Find("Sprites/Default"));
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            dust.Emit(14);
        }
    }
}
