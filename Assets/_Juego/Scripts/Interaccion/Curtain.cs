using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Cortina que se abre y se cierra con E (uno de los rituales).
    /// Cerrada igual deja una rendija al costado, por donde se ve la rama.
    /// </summary>
    public class Curtain : Interactable
    {
        [Tooltip("La tela.")]
        public Transform cloth;
        public Vector3 openLocalPos;
        public Vector3 openLocalScale;
        public Vector3 closedLocalPos;
        public Vector3 closedLocalScale;
        public bool isClosed;
        public bool flapping; // la de mamá con la tormenta
        /// <summary>La historia la necesita como está: no se puede tocar.</summary>
        public bool Scripted { get; set; }
        float amount = -1f; // 0 abierta, 1 cerrada

        public event System.Action Changed;

        void Start() => Apply();

        public override string Prompt => isClosed ? "Abrir la cortina" : "Cerrar la cortina";

        bool Moving => amount >= 0f && !Mathf.Approximately(amount, isClosed ? 1f : 0f);

        public override bool CanInteract(PlayerController player) => !Scripted && !Moving;

        public override void Interact(PlayerController player)
        {
            if (Scripted || Moving) return;
            SetClosed(!isClosed);
            GameAudio.PlayAt(SynthSounds.Get("pis"), transform.position, SoundCategory.Efectos, 0.15f, 1f, 2.2f);
        }

        public void SetClosed(bool closed)
        {
            isClosed = closed;
            if (amount < 0f || ScreenFader.Instance.Alpha > 0.9f) Apply(); // al cargar, de golpe
            Changed?.Invoke();
        }

        void Apply()
        {
            amount = isClosed ? 1f : 0f;
            Pose(amount);
        }

        void Pose(float k)
        {
            cloth.localPosition = Vector3.Lerp(openLocalPos, closedLocalPos, k);
            cloth.localScale = Vector3.Lerp(openLocalScale, closedLocalScale, k);
        }

        void Update()
        {
            if (Moving)
            {
                amount = Mathf.MoveTowards(amount, isClosed ? 1f : 0f, Time.deltaTime / 0.7f);
                Pose(Mathf.SmoothStep(0f, 1f, amount));
            }
            if (!flapping)
            {
                // Cuando deja de volar, vuelve a colgar derecha
                if (cloth.localRotation != Quaternion.identity)
                    cloth.localRotation = Quaternion.Slerp(cloth.localRotation, Quaternion.identity, Time.deltaTime * 6f);
                return;
            }
            float t = Time.time;
            cloth.localRotation = Quaternion.Euler(Mathf.Sin(t * 3.1f) * 25f + Mathf.Sin(t * 7.3f) * 10f, 0, Mathf.Sin(t * 2.3f) * 8f);
        }
    }
}
