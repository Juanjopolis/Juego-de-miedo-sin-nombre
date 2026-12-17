using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>La gatera de la cocina: la tapita cuelga de arriba y se hamaca cuando pasa el Gordito (o alguien la toca).</summary>
    public class CatFlap : MonoBehaviour
    {
        public Transform flap;
        float angle, speed;

        /// <summary>La empuja para afuera (positivo) o para adentro.</summary>
        public void Push(float force)
        {
            speed += force;
            GameAudio.PlayAt(SynthSounds.Get("picaporte"), transform.position, SoundCategory.Efectos, 0.35f, 1.2f, 1.25f);
        }

        void Update()
        {
            if (Mathf.Abs(speed) < 0.5f && Mathf.Abs(angle) < 0.2f) return;
            float dt = Mathf.Min(Time.deltaTime, 0.03f);
            speed += (-angle * 70f - speed * 1.6f) * dt;
            angle = Mathf.Clamp(angle + speed * dt, -75f, 75f);
            flap.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }
}
