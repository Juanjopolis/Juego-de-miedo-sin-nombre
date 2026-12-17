using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Ventilador de techo: gira mientras haya luz y, si se corta, se va frenando solo.</summary>
    public class Spinner : MonoBehaviour
    {
        public float degreesPerSecond = 70f;
        float speed;

        void OnEnable() => speed = LightSwitch.PowerOn ? degreesPerSecond : 0f;

        void Update()
        {
            speed = Mathf.MoveTowards(speed, LightSwitch.PowerOn ? degreesPerSecond : 0f, degreesPerSecond / 9f * Time.deltaTime);
            transform.Rotate(0f, speed * Time.deltaTime, 0f, Space.World);
        }
    }
}
