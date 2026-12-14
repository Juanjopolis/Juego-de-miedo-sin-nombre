using System;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Objeto usable genérico: el texto se pone en el Inspector y lo que hace lo decide
    /// el director de la noche (por ejemplo "Atender la puerta", "Servir agua").
    /// Si nadie le asignó una acción, no aparece como usable.
    /// </summary>
    public class InteractableHook : Interactable
    {
        [Tooltip("Lo que aparece abajo del puntito: \"E: ...\"")]
        public string prompt = "Usar";

        /// <summary>Lo que pasa al apretar E. Lo asigna el director.</summary>
        public Action<PlayerController> OnUse;
        /// <summary>Si se puede usar ahora mismo.</summary>
        public Func<bool> Available;

        public override string Prompt => prompt;

        public override bool CanInteract(PlayerController player) => OnUse != null && (Available == null || Available());

        public override void Interact(PlayerController player) => OnUse?.Invoke(player);

        /// <summary>Atajo: activa el objeto con un texto y una acción.</summary>
        public void Set(string text, Action<PlayerController> action, Func<bool> available = null)
        {
            prompt = text;
            OnUse = action;
            Available = available;
        }

        public void Clear()
        {
            OnUse = null;
            Available = null;
        }
    }
}
