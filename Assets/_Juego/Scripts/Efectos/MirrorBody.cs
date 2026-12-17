using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// El cuerpo de Luis que se ve en el espejo: copia dónde está parado, hacia dónde mira, cómo camina
    /// y si tiene algo en la mano. La cámara de Luis no lo dibuja.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class MirrorBody : MonoBehaviour
    {
        public PlayerController player;
        public Transform torso, head;
        public Transform[] arms = new Transform[2], forearms = new Transform[2], legs = new Transform[2], shins = new Transform[2];

        /// <summary>Acostado en la cama con el celular, para el "EN VIVO" (normalmente acostado no se dibuja).</summary>
        public bool InBed { get; set; }

        PhoneController phone;
        PlayerCarry carry;
        Vector3 last;
        float phase, walk, raise, hold, crouch;

        void LieDown()
        {
            var eye = player.CurrentBed.headPoint;
            Vector3 toFeet = eye.forward; toFeet.y = 0f; toFeet.Normalize();
            // La espalda en el colchón y las piernas abajo de la frazada
            var rot = Quaternion.LookRotation(Vector3.up, -toFeet) ;
            transform.SetPositionAndRotation(eye.position + toFeet * 1.5f + Vector3.down * 0.17f, rot);
            torso.localPosition = Vector3.zero;
            torso.localRotation = Quaternion.identity;
            head.localRotation = Quaternion.Euler(24f, 0, 0);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                legs[i].localPosition = new Vector3(s * 0.083f, 0.86f, 0);
                legs[i].localRotation = shins[i].localRotation = Quaternion.identity;
                arms[i].localRotation = Quaternion.Euler(-42f, -s * 14f, s * 10f);
                forearms[i].localRotation = Quaternion.Euler(-96f, -s * 14f, 0);
            }
        }

        void LateUpdate()
        {
            if (player == null) return;
            if (phone == null) { phone = player.GetComponent<PhoneController>(); carry = player.GetComponent<PlayerCarry>(); last = player.transform.position; }
            bool show = InBed && player.IsLying || !player.IsLying && !player.Seated;
            if (torso.gameObject.activeSelf != show)
                foreach (Transform c in transform) c.gameObject.SetActive(show);
            if (!show) return;
            if (player.IsLying) { LieDown(); return; }

            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 p = player.transform.position;
            float speed = new Vector2(p.x - last.x, p.z - last.z).magnitude / dt;
            last = p;
            if (speed > 6f) speed = 0f; // lo movió la historia de un lado a otro
            walk = Mathf.MoveTowards(walk, Mathf.Clamp01(speed / 1.2f), dt * 5f);
            phase += speed * dt * 4.6f;
            raise = Mathf.MoveTowards(raise, phone.IsRaised ? 1f : 0f, dt * 4f);
            hold = Mathf.MoveTowards(hold, carry.Held != null ? 1f : 0f, dt * 4f);

            var cam = player.playerCamera.transform;
            float eye = cam.position.y - p.y;
            crouch = Mathf.Clamp01(Mathf.InverseLerp(1.52f, 1.0f, eye));
            float yaw = player.transform.eulerAngles.y;
            // El cuerpo va un poco atrás de los ojos
            transform.SetPositionAndRotation(p - Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, 0.07f), Quaternion.Euler(0, yaw, 0));

            float swing = Mathf.Sin(phase) * walk;
            float pitch = Mathf.DeltaAngle(0, cam.eulerAngles.x);
            float breath = Mathf.Sin(Time.time * 1.5f);
            float drop = crouch * 0.45f;
            torso.localPosition = new Vector3(0, -drop + Mathf.Abs(Mathf.Cos(phase)) * 0.012f * walk, 0);
            torso.localRotation = Quaternion.Euler(crouch * 14f + walk * 2f, 0, swing * 1.5f);
            head.localRotation = Quaternion.Euler(Mathf.Clamp(pitch, -45f, 50f) * 0.75f - crouch * 12f, 0, 0);
            // Con las piernas dobladas al agacharse
            float bend = Mathf.Acos(Mathf.Clamp(1f - drop / 0.86f, 0.2f, 1f)) * Mathf.Rad2Deg;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                legs[i].localPosition = new Vector3(s * 0.083f, 0.86f - drop, 0);
                legs[i].localRotation = Quaternion.Euler(-bend + swing * s * 24f, 0, 0);
                shins[i].localRotation = Quaternion.Euler(bend * 2f + Mathf.Max(0f, -Mathf.Cos(phase) * s) * 32f * walk, 0, 0);
                float up = i == 0 ? raise : hold;
                var rest = Quaternion.Euler(-swing * s * 18f + 3f, 0, s * (6f + breath * 0.4f));
                var held = Quaternion.Euler(-34f + pitch * 0.3f, -s * 14f, s * 8f);
                arms[i].localRotation = Quaternion.Slerp(rest, held, up);
                forearms[i].localRotation = Quaternion.Slerp(Quaternion.Euler(-10f - walk * 8f, 0, 0), Quaternion.Euler(-92f, -s * 12f, 0), up);
            }
        }
    }
}
