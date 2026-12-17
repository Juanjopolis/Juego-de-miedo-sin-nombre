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
        [Tooltip("Cómo queda mientras la sopla el viento: un poco corrida, para no meterse en los muebles ni en la hoja abierta. Tamaño cero = igual que siempre.")]
        public Vector3 windLocalPos, windLocalScale;
        /// <summary>La historia la necesita como está: no se puede tocar.</summary>
        public bool Scripted { get; set; }
        [Tooltip("Para dónde la infla el viento cuando entra por la ventana: siempre hacia la pieza, nunca contra la pared.")]
        public Vector3 roomSide = Vector3.forward;
        float ripple, wind;
        Mesh blown;
        Vector3[] rest, moved;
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
            GameAudio.PlayAt(SynthSounds.Get("cortina"), transform.position, SoundCategory.Efectos, 0.35f);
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
            var scale = Vector3.Lerp(openLocalScale, closedLocalScale, k);
            if (wind > 0f && windLocalScale != Vector3.zero)
            {
                float w = Mathf.SmoothStep(0f, 1f, wind);
                cloth.localPosition = Vector3.Lerp(cloth.localPosition, windLocalPos, w);
                scale = Vector3.Lerp(scale, windLocalScale, w);
            }
            // Al correrla, los pliegues se inflan y se acomodan
            float puff = 1f + ripple * 0.55f * Mathf.Sin(Time.time * 13f);
            if (scale.x < scale.z) scale.x *= puff; else scale.z *= puff;
            cloth.localScale = scale;
        }

        void Update()
        {
            if (Moving)
            {
                amount = Mathf.MoveTowards(amount, isClosed ? 1f : 0f, Time.deltaTime / 0.8f);
                ripple = 1f;
                Pose(Mathf.SmoothStep(0f, 1f, amount));
            }
            else if (ripple > 0f)
            {
                ripple = Mathf.Max(0f, ripple - Time.deltaTime / 1.3f);
                Pose(amount);
            }
            if (!flapping && wind <= 0f) return;
            wind = Mathf.MoveTowards(wind, flapping ? 1f : 0f, Time.deltaTime / (flapping ? 1.2f : 0.9f));
            Pose(amount);
            Blow(wind);
        }

        /// <summary>El viento la infla hacia adentro: arriba está agarrada del barral y abajo vuela, con ráfagas y ondas.</summary>
        void Blow(float power)
        {
            if (blown == null)
            {
                blown = cloth.GetComponent<MeshFilter>().mesh;
                rest = blown.vertices;
                moved = new Vector3[rest.Length];
            }
            float t = Time.time;
            float gust = 0.55f + 0.3f * Mathf.Sin(t * 0.9f) + 0.35f * (Mathf.PerlinNoise(t * 0.8f, 7f) - 0.3f) + 0.12f * Mathf.Sin(t * 2.7f);
            gust = Mathf.Max(0.12f, gust);
            Vector3 scale = cloth.localScale;
            bool alongX = scale.x > scale.z;
            for (int i = 0; i < rest.Length; i++)
            {
                Vector3 v = rest[i];
                float h = 0.5f - v.y, u = alongX ? v.x : v.z;
                float wave = 0.10f * Mathf.Sin(u * 8f - t * 5.2f + h * 4f) + 0.06f * Mathf.Sin(u * 15f + t * 7.1f - h * 7f);
                float push = power * h * Mathf.Sqrt(h) * Mathf.Max(0f, gust * 0.75f + wave * (0.5f + gust)); // en metros, nunca para atrás
                Vector3 d = roomSide * push + Vector3.up * (push * push * 0.42f);
                moved[i] = v + new Vector3(d.x / scale.x, d.y / scale.y, d.z / scale.z);
            }
            blown.vertices = moved;
            blown.RecalculateNormals();
            blown.RecalculateBounds();
        }
    }
}
