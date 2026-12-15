using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>La PC de Luis: con la luz de la pieza prendida se ve el código en la pantalla; cuando la apaga para dormir, se suspende.</summary>
    public class MonitorPC : MonoBehaviour
    {
        public LightSwitch roomSwitch;
        public GameObject screen;

        void Update()
        {
            bool on = roomSwitch != null && roomSwitch.isOn && LightSwitch.PowerOn;
            if (screen.activeSelf != on) screen.SetActive(on);
        }
    }
}
