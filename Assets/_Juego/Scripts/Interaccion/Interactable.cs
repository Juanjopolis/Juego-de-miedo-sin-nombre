using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Base para todo lo que se puede usar con E (lamparita, cama, puerta...).
    /// Cada objeto dice qué hace, por ejemplo "Prender lamparita".
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        /// <summary>Texto que aparece abajo del puntito, por ejemplo "Prender lamparita".</summary>
        public abstract string Prompt { get; }

        /// <summary>Si es false, no se puede usar ahora (no aparece el cartel).</summary>
        public virtual bool CanInteract(PlayerController player) => true;

        public abstract void Interact(PlayerController player);
    }
}
