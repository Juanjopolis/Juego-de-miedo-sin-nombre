using System.Collections;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Personaje en bloques grises (Mariana, Gordito, el guardia...). Camina en línea recta
    /// entre puntos, mira hacia algo y "habla" con un murmullo 3D mientras salen los subtítulos.
    /// </summary>
    public class Npc : MonoBehaviour
    {
        public string displayName = "Mariana";
        public string voiceClip = "voz_mujer";
        public float walkSpeed = 1.2f;

        AudioSource voice;

        void Awake()
        {
            var v = new GameObject("Voz");
            v.transform.SetParent(transform, false);
            v.transform.localPosition = Vector3.up * 1.5f;
            voice = v.AddComponent<AudioSource>();
            voice.spatialBlend = 1f;
            voice.minDistance = 1.5f;
            voice.maxDistance = 20f;
            voice.dopplerLevel = 0f;
            var cat = v.AddComponent<CategorizedSource>();
            cat.category = SoundCategory.Voces;
            cat.baseVolume = 0.8f;
        }

        public void Show(bool visible) => gameObject.SetActive(visible);

        public void Place(Vector3 position, float yaw)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            transform.localScale = Vector3.one;
        }

        /// <summary>Acostada (para mamá durmiendo).</summary>
        public void PlaceLying(Vector3 position, float yaw)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(-90, yaw, 0));
        }

        public IEnumerator WalkTo(Vector3 target, float speed = -1f)
        {
            float s = speed > 0 ? speed : walkSpeed;
            target.y = transform.position.y;
            while ((transform.position - target).sqrMagnitude > 0.0025f)
            {
                Vector3 dir = target - transform.position;
                if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)), Time.deltaTime * 8f);
                transform.position = Vector3.MoveTowards(transform.position, target, s * Time.deltaTime);
                yield return null;
            }
        }

        public void Face(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0;
            if (d.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(d);
        }

        /// <summary>Habla: subtítulo + murmullo desde su boca. Devuelve la duración.</summary>
        public float Say(string line, float duration = -1f)
        {
            float d = string.IsNullOrEmpty(displayName) ? 0f : Subtitles.Say(displayName, line, duration);
            if (!string.IsNullOrEmpty(voiceClip) && gameObject.activeInHierarchy)
            {
                voice.clip = SynthSounds.Get(voiceClip);
                voice.time = Random.Range(0f, Mathf.Max(0f, voice.clip.length - d - 0.1f));
                voice.Play();
                StartCoroutine(StopVoiceAfter(d - 0.3f));
            }
            return d;
        }

        IEnumerator StopVoiceAfter(float s)
        {
            yield return new WaitForSeconds(s);
            voice.Stop();
        }
    }
}
