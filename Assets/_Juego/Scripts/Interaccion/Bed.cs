using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// La cama: E para acostarse. Acostado la cámara mira hacia la puerta y se puede girar la cabeza.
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
            string reason = player.CanLieDownCheck?.Invoke();
            if (!string.IsNullOrEmpty(reason))
            {
                Subtitles.Think(reason);
                return;
            }
            var carry = player.GetComponent<PlayerCarry>();
            if (carry != null && carry.Held != null)
            {
                Subtitles.Think("Primero dejo esto en algún lado.");
                return;
            }
            player.LieDown(this);
        }
    }
}
