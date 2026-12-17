using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>El cielo: noche con luna, nubes de tormenta, y el fogonazo de los rayos en las nubes.</summary>
    public class Sky : MonoBehaviour
    {
        public Material night, storm;
        [Tooltip("Cortinas de lluvia del lado de afuera de cada ventana.")]
        public ParticleSystem[] rain;

        static readonly int Exposure = Shader.PropertyToID("_Exposure");
        Material current;
        float flash;

        public void SetStorm(bool on)
        {
            if (current != null) Destroy(current);
            current = new Material(on ? storm : night); // una copia: el brillo cambia con cada rayo
            RenderSettings.skybox = current;
            foreach (var r in rain) { if (on) { if (!r.isPlaying) r.Play(); } else r.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        }

        public void CalmRain()
        {
            foreach (var r in rain) { var e = r.emission; e.rateOverTimeMultiplier = 60f; }
        }

        /// <summary>Un rayo ilumina las nubes y se va apagando.</summary>
        public void Flash() => flash = 1f;

        void Update()
        {
            if (flash <= 0f || current == null) return;
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3.5f);
            current.SetFloat(Exposure, 1f + flash * 7f);
        }

        void OnDestroy() { if (current != null) Destroy(current); }
    }
}
