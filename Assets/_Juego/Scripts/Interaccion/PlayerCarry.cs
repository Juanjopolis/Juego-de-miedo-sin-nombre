using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>La mano de Luis: qué tiene agarrado.</summary>
    public class PlayerCarry : MonoBehaviour
    {
        public Transform hand;
        public CarryItem Held { get; private set; }

        public void PickUp(CarryItem item)
        {
            if (Held != null) return;
            Held = item;
            item.AttachToHand(hand);
            GameAudio.PlayAt(SynthSounds.Get("paso"), transform.position, SoundCategory.Efectos, 0.15f, 1f, 1.8f);
        }

        public CarryItem Drop()
        {
            var item = Held;
            Held = null;
            return item;
        }

        /// <summary>Saca el objeto de la mano sin dejarlo en ningún lugar (por ejemplo, al cargar partida).</summary>
        public void ForceClear()
        {
            Held = null;
        }
    }
}
