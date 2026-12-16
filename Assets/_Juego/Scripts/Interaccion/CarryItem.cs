using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Un objeto que Luis puede agarrar y llevar en la mano (toalla, ropa, bowl). De a uno.
    /// </summary>
    public class CarryItem : Interactable
    {
        [Tooltip("Identificador: toalla, ropa, bowl...")]
        public string itemId = "toalla";
        public string displayName = "toalla";
        [Tooltip("Cómo se ve en la mano, relativo a la cámara.")]
        public Vector3 holdOffset = new Vector3(0.22f, -0.25f, 0.45f);
        public Vector3 holdEuler = new Vector3(10f, -20f, 0f);
        public Vector3 holdScale = Vector3.one;
        [Tooltip("Cómo queda tirado en el piso: giro y altura.")]
        public Vector3 floorEuler;
        public float floorLift = 0.05f;

        public CarrySpot PlacedAt { get; set; }
        public bool Locked { get; set; }

        Vector3 worldScale;

        void Awake() => worldScale = transform.localScale;

        public override string Prompt => "Agarrar " + displayName;

        public override bool CanInteract(PlayerController player)
        {
            var carry = player.GetComponent<PlayerCarry>();
            return !Locked && carry != null && carry.Held != this;
        }

        public override void Interact(PlayerController player)
        {
            player.GetComponent<PlayerCarry>().PickUp(this);
        }

        public void AttachToHand(Transform hand)
        {
            if (PlacedAt != null) { PlacedAt.Placed = null; PlacedAt.NotifyChanged(); PlacedAt = null; }
            transform.SetParent(hand, false);
            transform.localPosition = holdOffset;
            transform.localRotation = Quaternion.Euler(holdEuler);
            transform.localScale = Vector3.Scale(worldScale, holdScale);
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void PlaceAt(Transform anchor) => PlaceAt(anchor.position, anchor.rotation);

        public void PlaceAt(Vector3 position, Quaternion rotation)
        {
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = worldScale;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }
}
