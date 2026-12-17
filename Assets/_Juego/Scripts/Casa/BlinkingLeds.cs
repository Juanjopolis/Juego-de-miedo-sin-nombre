using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Lucecitas del router: titilan mientras hay luz en la casa.</summary>
    public class BlinkingLeds : MonoBehaviour
    {
        public Renderer[] leds;
        float next;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + Random.Range(0.05f, 0.25f);
            for (int i = 0; i < leds.Length; i++) leds[i].enabled = LightSwitch.PowerOn && (i < 2 || Random.value < 0.6f);
        }
    }
}
