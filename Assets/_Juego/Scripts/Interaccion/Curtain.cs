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

        public event System.Action Changed;

        void Start() => Apply();

        public override string Prompt => isClosed ? "Abrir la cortina" : "Cerrar la cortina";

        public override void Interact(PlayerController player)
        {
            SetClosed(!isClosed);
            GameAudio.PlayAt(SynthSounds.Get("pis"), transform.position, SoundCategory.Efectos, 0.15f, 1f, 2.2f);
        }

        public void SetClosed(bool closed)
        {
            isClosed = closed;
            Apply();
            Changed?.Invoke();
        }

        void Apply()
        {
            cloth.localPosition = isClosed ? closedLocalPos : openLocalPos;
            cloth.localScale = isClosed ? closedLocalScale : openLocalScale;
        }

        void Update()
        {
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
