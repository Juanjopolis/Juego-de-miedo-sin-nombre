using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// La cama: E para acostarse. Acostado la cámara mira el techo y se puede girar la cabeza.
    /// Para levantarse: E mirando a la nada.
    /// </summary>
    public class Bed : Interactable
    {
        [Tooltip("Dónde queda la cabeza de Luis acostado (mirando hacia los pies de la cama).")]
        public Transform headPoint;
        [Tooltip("Dónde queda parado al levantarse.")]
        public Transform standPoint;

        public override string Prompt => "Acostarse";

        public override bool CanInteract(PlayerController player) => !player.IsLying;

        public override void Interact(PlayerController player)
        {
            player.LieDown(this);
        }
    }
}
