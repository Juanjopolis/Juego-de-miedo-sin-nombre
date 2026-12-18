using System;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Viste a un objeto de los que se llevan en la mano (la toalla, la ropa) con tela de verdad: cuelga de la mano,
    /// vuela hasta el espejo o la silla, queda doblada encima, o cae hecha un bollo al piso.
    /// </summary>
    [RequireComponent(typeof(CarryItem))]
    [DefaultExecutionOrder(70)]
    public class TelaEnMano : MonoBehaviour
    {
        public enum Kind { Toalla, Ropa }
        public Kind kind;
        public Material cloth, denim;

        [Header("Toalla: el borde de arriba del espejo (Z hacia la pieza)")]
        public Transform mirrorTop;
        [Header("Ropa: el respaldo y el asiento de la silla")]
        public Transform chair;
        public Vector3 backCenter, backSize, seatCenter, seatSize;
        [Header("Cama (donde empieza la toalla)")]
        public Transform bed;

        enum Where { None, Floor, Hand, Spot, Bed }

        CarryItem item;
        PlayerCarry carry;
        Trapo a, b;
        Where where = Where.None;
        Vector3 placedPos;
        float since;
        Vector3[] fromA, fromB, toA, toB;
        Vector3 lastHand;
        bool thrown;

        void Awake()
        {
            item = GetComponent<CarryItem>();
            foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
            if (kind == Kind.Toalla) a = Trapo.Create("Tela_Toalla", Trapo.Shape.Toalla, 0.72f, 1.3f, 18, 30, cloth);
            else
            {
                a = Trapo.Create("Tela_Remera", Trapo.Shape.Remera, 0.94f, 0.66f, 27, 20, cloth);
                b = Trapo.Create("Tela_Pantalon", Trapo.Shape.Pantalon, 0.44f, 0.96f, 14, 26, denim);
            }
        }

        void OnEnable() { Show(true); }
        void OnDisable() { Show(false); }
        void Show(bool on)
        {
            if (a != null) a.gameObject.SetActive(on);
            if (b != null) b.gameObject.SetActive(on);
        }

        static readonly float[] noise = MakeNoise();
        static float[] MakeNoise() { var r = new System.Random(5); var n = new float[997]; for (int i = 0; i < n.Length; i++) n[i] = (float)r.NextDouble() * 2f - 1f; return n; }

        void LateUpdate()
        {
            if (carry == null) carry = FindAnyObjectByType<PlayerCarry>();
            if (carry == null) return;
            bool instant = Moves.Instant || where == Where.None;
            Where now = carry.Held == item ? Where.Hand : item.PlacedAt != null ? Where.Spot
                : kind == Kind.Toalla && bed != null && Mathf.Abs(transform.position.y - (bed.position.y + 0.655f)) < 0.03f && Vector3.Distance(transform.position, bed.position) < 1.4f ? Where.Bed : Where.Floor;
            bool moved = (now == Where.Floor || now == Where.Bed) && where == now && (item.RestPosition - placedPos).sqrMagnitude > 0.0004f;
            if (now != where || moved)
            {
                // Si la deja lejos de donde la tenía, no está a la vista: directo a su lugar
                if (!instant && now == Where.Floor && (item.RestPosition - a.At(a.Cols / 2, 2)).magnitude > 2.2f) instant = true;
                Enter(now, instant);
            }
            since += Time.deltaTime;
            if (where == Where.Hand) Hold();
            else if (where == Where.Spot && thrown) Throw();
        }

        void Enter(Where w, bool instant)
        {
            where = w;
            since = 0f;
            thrown = false;
            placedPos = item.RestPosition;
            a.Scale = 1f; if (b != null) b.Scale = 1f;
            bool shadows = w != Where.Hand;
            foreach (var t in new[] { a, b })
                if (t != null)
                {
                    t.Renderer.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                    t.Release();
                    t.wallNormal = Vector3.zero;
                    t.boxes = new Trapo.Box[0];
                    t.floorY = -999f;
                }
            switch (w)
            {
                case Where.Hand:
                    fromA = Snapshot(a); if (b != null) fromB = Snapshot(b);
                    lastHand = HandPoint();
                    break;
                case Where.Floor:
                    Ground(placedPos);
                    if (instant) { Crumple(a, placedPos, 0.5f, 1); if (b != null) Crumple(b, placedPos + new Vector3(0.1f, 0, 0.12f), 0.55f, 301); a.Settle(0.9f); if (b != null) b.Settle(0.9f); }
                    break;
                case Where.Bed:
                    a.boxes = new[] { BoxOf(bed, new Vector3(0, 0.31f, 0), new Vector3(0.97f, 0.62f, 2.0f)) };
                    a.floorY = bed.position.y;
                    a.Lay((u, v) => bed.TransformPoint(new Vector3((v - 0.5f) * 1.28f, 0.64f + 0.012f * Mathf.Sin(u * 9f + v * 4f), 0.66f + (u - 0.5f) * 0.7f)));
                    a.Settle(0.8f);
                    break;
                case Where.Spot:
                    if (kind == Kind.Toalla)
                    {
                        a.wallPoint = mirrorTop.position; a.wallNormal = mirrorTop.forward;
                        a.floorY = mirrorTop.position.y - 1.9f;
                        toA = Layout(a, OnMirror);
                    }
                    else
                    {
                        var boxes = new[] { BoxOf(chair, backCenter, backSize), BoxOf(chair, seatCenter, seatSize) };
                        a.boxes = b.boxes = boxes;
                        a.floorY = b.floorY = chair.position.y;
                        toA = Layout(a, ShirtOnChair); toB = Layout(b, JeansOnChair);
                    }
                    fromA = Snapshot(a); if (b != null) fromB = Snapshot(b);
                    thrown = true;
                    if (instant) { since = 99f; a.Lay((u, v) => toA[Index(a, u, v)]); if (b != null) b.Lay((u, v) => toB[Index(b, u, v)]); Throw(); a.Settle(0.8f); if (b != null) b.Settle(0.8f); }
                    else GameAudio.PlayAt(SynthSounds.Get(kind == Kind.Toalla ? "toalla" : "tela"), mirrorTop != null ? mirrorTop.position : chair.position, SoundCategory.Efectos, 0.7f, 1.5f);
                    break;
            }
            a.Wake(); if (b != null) b.Wake();
        }

        static int Index(Trapo t, float u, float v) => Mathf.RoundToInt(v * (t.Rows - 1)) * t.Cols + Mathf.RoundToInt(u * (t.Cols - 1));
        static Trapo.Box BoxOf(Transform t, Vector3 c, Vector3 size) => new Trapo.Box { center = t.TransformPoint(c), rot = t.rotation, half = size * 0.5f };
        static Vector3[] Snapshot(Trapo t) { var p = new Vector3[t.Cols * t.Rows]; for (int y = 0; y < t.Rows; y++) for (int x = 0; x < t.Cols; x++) p[y * t.Cols + x] = t.At(x, y); return p; }
        static Vector3[] Layout(Trapo t, Func<float, float, Vector3> f) { var p = new Vector3[t.Cols * t.Rows]; for (int y = 0; y < t.Rows; y++) for (int x = 0; x < t.Cols; x++) p[y * t.Cols + x] = f(x / (float)(t.Cols - 1), y / (float)(t.Rows - 1)); return p; }

        void Ground(Vector3 p)
        {
            float y = p.y;
            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 2f, ~0, QueryTriggerInteraction.Ignore)) y = hit.point.y;
            a.floorY = y; if (b != null) b.floorY = y;
            if (bed != null) a.boxes = new[] { BoxOf(bed, new Vector3(0, 0.31f, 0), new Vector3(0.97f, 0.62f, 2.0f)) };
        }

        static void Crumple(Trapo t, Vector3 p, float squeeze, int seed)
        {
            t.Lay((u, v) =>
            {
                int i = Index(t, u, v);
                float n = noise[(i + seed) % noise.Length], m = noise[(i * 7 + seed) % noise.Length];
                float wx = Mathf.PerlinNoise(u * 4f + seed, v * 5f) - 0.5f, wz = Mathf.PerlinNoise(u * 5f, v * 4f + seed) - 0.5f;
                return p + new Vector3((u - 0.5f) * t.width * squeeze + wx * 0.16f + n * 0.004f, 0.05f + 0.22f * Mathf.PerlinNoise(u * 6f + seed, v * 6f), (v - 0.5f) * t.height * squeeze + wz * 0.16f + m * 0.004f);
            });
        }

        // ---------- En la mano ----------

        Vector3 HandPoint() => carry.hand.TransformPoint(kind == Kind.Toalla ? new Vector3(-0.27f, -0.13f, 0.5f) : new Vector3(-0.24f, -0.17f, 0.48f));

        void Hold()
        {
            Vector3 h = HandPoint();
            if ((h - lastHand).magnitude > 1.2f) { a.Shift(h - lastHand); if (b != null) b.Shift(h - lastHand); }
            lastHand = h;
            var cam = carry.hand;
            a.Scale = cam.lossyScale.x; if (b != null) b.Scale = cam.lossyScale.x;
            float k = Mathf.SmoothStep(0f, 1f, since / 0.45f);
            void Grip(Trapo t, Vector3[] from, int cx, int cy, int rx, int ry, Vector3 off)
            {
                for (int y = cy - ry; y <= cy + ry; y++)
                    for (int x = cx - rx; x <= cx + rx; x++)
                    {
                        // Apretada en el puño: los puntos quedan juntos, en zigzag
                        float s = (x - cx) * 0.011f, z = ((x & 1) == 0 ? 0.012f : -0.012f);
                        Vector3 to = h + (cam.right * (s + off.x) + cam.up * (off.y - (y - cy) * 0.014f) + cam.forward * (z + off.z)) * cam.lossyScale.x;
                        t.Pin(x, y, k < 1f ? Vector3.Lerp(from[y * t.Cols + x], to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.06f) : to);
                    }
            }
            if (kind == Kind.Toalla) Grip(a, fromA, a.Cols / 2, 1, 4, 1, Vector3.zero);
            else
            {
                Grip(a, fromA, a.Cols / 2, 5, 3, 1, Vector3.zero);
                Grip(b, fromB, b.Cols / 2, 1, 4, 1, new Vector3(0.03f, 0.005f, -0.03f));
            }
        }

        // ---------- A su lugar ----------

        Vector3 OnMirror(float u, float v)
        {
            // Arriba pasa por encima del marco y cuelga por adelante
            float d = v * a.height;
            const float over = 0.085f, lip = 0.03f;
            float fwd = d < over ? Mathf.Lerp(-0.03f, 0.016f, d / over) : 0.016f + 0.012f * Mathf.Sin(u * 14f) * Mathf.Clamp01((d - over) * 3f);
            float up = d < over ? 0.012f : lip * 0.3f - (d - over);
            return mirrorTop.position + mirrorTop.right * ((u - 0.5f) * a.width * 0.97f) + mirrorTop.forward * fwd + Vector3.up * up;
        }

        const int ShirtFold = 8;
        Vector3 ShirtOnChair(float u, float v)
        {
            float d = v * a.height - ShirtFold * a.height / (a.Rows - 1);
            float top = backCenter.y + backSize.y / 2f + 0.015f, side = backSize.z / 2f + 0.018f;
            float off = Mathf.Abs(d);
            return chair.TransformPoint(new Vector3((u - 0.5f) * a.width * 0.93f, top - Mathf.Max(0f, off - side), backCenter.z + Mathf.Clamp(-d, -side, side)));
        }

        Vector3 JeansOnChair(float u, float v)
        {
            float top = seatCenter.y + seatSize.y / 2f + 0.03f, front = seatCenter.z + seatSize.z / 2f + 0.02f;
            float z = seatCenter.z - seatSize.z * 0.28f + v * b.height;
            float past = Mathf.Max(0f, z - front);
            return chair.TransformPoint(new Vector3((u - 0.5f) * b.width * 0.95f + 0.02f, top - past + 0.01f * Mathf.Sin(v * 11f), z - past + Mathf.Min(past, 0.03f)));
        }

        void Throw()
        {
            bool done = since > 1.2f;
            if (kind == Kind.Toalla)
            {
                // La sube con las dos manos, la apoya arriba del espejo y la deja caer: toda la tela acompaña,
                // lo de abajo un poquito más tarde, y al final se suelta para que cuelgue sola
                const float lift = 0.75f;
                if (since > lift + 0.45f)
                {
                    a.Release();
                    for (int y = 0; y < 3; y++) for (int x = 0; x < a.Cols; x++) a.Pin(x, y, toA[y * a.Cols + x]);
                    thrown = false;
                    return;
                }
                for (int y = 0; y < a.Rows; y++)
                {
                    float lag = y / (float)(a.Rows - 1) * 0.45f;
                    float k = Mathf.SmoothStep(0f, 1f, (since - lag) / lift);
                    for (int x = 0; x < a.Cols; x++)
                    {
                        int i = y * a.Cols + x;
                        a.Pin(x, y, Vector3.Lerp(fromA[i], toA[i], k) + (Vector3.up * 0.1f + mirrorTop.forward * 0.1f) * Mathf.Sin(k * Mathf.PI));
                    }
                }
                return;
            }
            Fly(a, fromA, toA, 0f, y => y == ShirtFold);
            Fly(b, fromB, toB, 0.12f, y => false);
            if (done) thrown = false;
        }

        void Fly(Trapo t, Vector3[] from, Vector3[] to, float delay, Func<int, bool> keep)
        {
            float k = Mathf.SmoothStep(0f, 1f, (since - delay) / 0.55f);
            bool landed = since - delay > 0.55f;
            if (landed) { if (since < 50f || delay >= 0f) t.Release(); }
            for (int y = 0; y < t.Rows; y++)
                for (int x = 0; x < t.Cols; x++)
                {
                    int i = y * t.Cols + x;
                    if (landed) { if (keep(y) && Mathf.Abs(x * 2f / (t.Cols - 1) - 1f) < 0.45f) t.Pin(x, y, to[i]); }
                    else t.Pin(x, y, Vector3.Lerp(from[i], to[i], k) + Vector3.up * (0.2f * Mathf.Sin(k * Mathf.PI)));
                }
        }
    }
}
