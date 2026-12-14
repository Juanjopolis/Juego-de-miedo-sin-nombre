using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Lugar donde se deja un objeto: el espejo (toalla), la silla (ropa), la gotera (bowl).</summary>
    public class CarrySpot : Interactable
    {
        public string acceptsItemId = "toalla";
        [Tooltip("Texto al dejar el objeto, ej. \"Tapar el espejo\"")]
        public string placePrompt = "Dejar acá";
        [Tooltip("Dónde queda el objeto.")]
        public Transform anchor;

        public CarryItem Placed { get; set; }
        public bool IsFilled => Placed != null;
        public event System.Action Changed;

        public override string Prompt => placePrompt;

        public override bool CanInteract(PlayerController player)
        {
            if (Placed != null) return false;
            var carry = player.GetComponent<PlayerCarry>();
            return carry != null && carry.Held != null && carry.Held.itemId == acceptsItemId;
        }

        public override void Interact(PlayerController player)
        {
            var carry = player.GetComponent<PlayerCarry>();
            var item = carry.Drop();
            Put(item);
        }

        public void Put(CarryItem item)
        {
            if (item == null) return;
            item.PlaceAt(anchor != null ? anchor : transform);
            item.PlacedAt = this;
            Placed = item;
            GameAudio.PlayAt(SynthSounds.Get("paso"), transform.position, SoundCategory.Efectos, 0.2f, 1f, 1.6f);
            NotifyChanged();
        }

        public void NotifyChanged() => Changed?.Invoke();
    }
}
