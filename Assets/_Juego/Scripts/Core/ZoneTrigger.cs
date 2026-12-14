using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Zona invisible que avisa cuando Luis entra o sale (la pieza, la cocina, el pasillo...).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ZoneTrigger : MonoBehaviour
    {
        public string zoneName = "zona";
        public bool PlayerInside { get; private set; }
        public event System.Action Entered;
        public event System.Action Exited;

        void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<PlayerController>() == null) return;
            PlayerInside = true;
            Entered?.Invoke();
        }

        void OnTriggerExit(Collider other)
        {
            if (other.GetComponent<PlayerController>() == null) return;
            PlayerInside = false;
            Exited?.Invoke();
        }

        /// <summary>Al teletransportar a Luis, los triggers no se enteran: esto lo recalcula.</summary>
        public void Recheck(Vector3 playerPos)
        {
            var b = GetComponent<BoxCollider>();
            PlayerInside = b.bounds.Contains(playerPos + Vector3.up * 0.5f);
        }
    }
}
