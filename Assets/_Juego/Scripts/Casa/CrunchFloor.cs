using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Los vidrios en el piso crujen cuando Luis los pisa.</summary>
    public class CrunchFloor : MonoBehaviour
    {
        public float radius = 0.5f;
        CharacterController body;
        Vector3 last;
        float walked;

        void Update()
        {
            if (body == null) body = FindAnyObjectByType<CharacterController>();
            if (body == null) return;
            Vector3 p = body.transform.position, d = p - transform.position;
            d.y = 0f;
            if (d.magnitude < radius && Mathf.Abs(p.y - transform.position.y) < 1f) walked += Mathf.Min(0.2f, Vector3.Distance(p, last));
            last = p;
            if (walked < 0.4f) return;
            walked = 0f;
            GameAudio.PlayAt(SynthSounds.Get("vidrio_pisar"), p, SoundCategory.Efectos, 0.6f, 1f);
        }
    }
}
