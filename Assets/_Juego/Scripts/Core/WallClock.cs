using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Reloj de pared: las agujas marcan la hora de la noche de verdad.</summary>
    public class WallClock : MonoBehaviour
    {
        public Transform hourHand, minuteHand, secondHand;
        [Tooltip("Hacia dónde apuntaban las agujas en el modelo, en grados desde las 12.")]
        public float hourStart, minuteStart, secondStart;

        [Tooltip("Centro de la esfera, si no es el centro del objeto.")]
        public Vector3 center;

        Quaternion hRot, mRot, sRot;
        Vector3 hPos, mPos, sPos;

        void Awake()
        {
            Save(hourHand, out hPos, out hRot);
            Save(minuteHand, out mPos, out mRot);
            if (secondHand != null) Save(secondHand, out sPos, out sRot);
        }

        void Save(Transform t, out Vector3 pos, out Quaternion rot)
        {
            pos = transform.InverseTransformPoint(t.position);
            rot = Quaternion.Inverse(transform.rotation) * t.rotation;
        }

        void Update()
        {
            var c = NightClock.Instance;
            if (c == null) return;
            float min = c.TotalMinutes;
            Put(hourHand, hPos, hRot, min * 0.5f - hourStart);
            Put(minuteHand, mPos, mRot, min * 6f - minuteStart);
            if (secondHand != null) Put(secondHand, sPos, sRot, Mathf.Floor(Time.time) * 6f - secondStart);
        }

        void Put(Transform t, Vector3 pos, Quaternion rot, float degrees)
        {
            var q = Quaternion.Euler(0, 0, degrees);
            t.SetPositionAndRotation(transform.TransformPoint(center + q * (pos - center)), transform.rotation * q * rot);
        }
    }
}
