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
            if (Held == item) return;
            if (Held != null) DropOnFloor(); // tenía otra cosa: la deja en el piso y agarra esta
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

        /// <summary>Deja en el piso, adelante de Luis, lo que tenga en la mano.</summary>
        public void DropOnFloor()
        {
            var item = Drop();
            if (item == null) return;
            Vector3 feet = transform.position, fwd = transform.forward;
            float d = 0.5f;
            if (Physics.Raycast(feet + Vector3.up * 0.5f, fwd, out var wall, 0.75f, ~0, QueryTriggerInteraction.Ignore)) d = Mathf.Max(0f, wall.distance - 0.25f);
            Vector3 p = feet + fwd * d;
            if (Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var floor, 2f, ~0, QueryTriggerInteraction.Ignore)) p.y = floor.point.y;
            item.PlaceAt(p + Vector3.up * item.floorLift, Quaternion.Euler(0, transform.eulerAngles.y, 0) * Quaternion.Euler(item.floorEuler));
            GameAudio.PlayAt(SynthSounds.Get("paso"), p, SoundCategory.Efectos, 0.2f, 1f, 1.6f);
        }

        /// <summary>Saca el objeto de la mano sin dejarlo en ningún lugar (por ejemplo, al cargar partida).</summary>
        public void ForceClear()
        {
            Held = null;
        }
    }
}
