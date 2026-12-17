using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Tela de verdad: una grilla de puntos unidos con hilos que cuelga, se balancea, cae y se dobla sobre las cosas.
    /// La usan la toalla, la remera y el pantalón. Algunos puntos quedan "agarrados" (por la mano, por el borde del espejo)
    /// y el resto sigue solo. Se duerme cuando deja de moverse.
    /// </summary>
    public class Trapo : MonoBehaviour
    {
        /// <summary>Forma de la prenda adentro de la grilla.</summary>
        public enum Shape { Toalla, Remera, Pantalon }

        public Shape shape;
        public int cols = 18, rows = 26;
        public float width = 0.6f, height = 1.1f;
        public Material material;
        [Tooltip("Separación con lo que toca (el grosor de la tela).")]
        public float thickness = 0.012f;

        /// <summary>Cajas contra las que choca (posición, giro y tamaño del objeto).</summary>
        public struct Box { public Vector3 center; public Quaternion rot; public Vector3 half; }
        public Box[] boxes = new Box[0];
        public float floorY = -999f;
        /// <summary>Un plano que no puede cruzar (el espejo): punto y hacia dónde puede estar.</summary>
        public Vector3 wallPoint, wallNormal;
        /// <summary>Achica la tela en la misma proporción que la mano cuando está pegada a una pared.</summary>
        public float Scale { get; set; } = 1f;

        Vector3[] pos, old;
        Vector3[] pin;
        float[] pinned;         // 1 = agarrado
        bool[] solid;           // ¿hay tela en este punto?
        float restX, restY;
        Mesh mesh;
        Vector3[] verts;
        Vector3[] normals;
        MeshRenderer rend;
        float still, carry;
        bool awake;
        const float Step = 1f / 90f;

        public int Cols => cols;
        public int Rows => rows;
        public MeshRenderer Renderer => rend;
        public Vector3 At(int x, int y) => pos[y * cols + x];
        public bool Has(int x, int y) => solid[y * cols + x];

        public static Trapo Create(string name, Shape shape, float width, float height, int cols, int rows, Material mat)
        {
            var go = new GameObject(name);
            var t = go.AddComponent<Trapo>();
            t.shape = shape; t.width = width; t.height = height; t.cols = cols; t.rows = rows; t.material = mat;
            t.Build();
            return t;
        }

        static bool Inside(Shape s, float u, float v) // u de -1 a 1, v de 0 (arriba) a 1 (abajo)
        {
            float a = Mathf.Abs(u);
            switch (s)
            {
                case Shape.Remera:
                    if (a < 0.16f && v < 0.07f) return false;               // cuello
                    if (a <= 0.56f) return true;                            // cuerpo
                    return v < 0.4f - (1f - a) * 0.12f && v > (a - 0.5f) * 0.22f; // mangas
                case Shape.Pantalon:
                    if (a < 0.1f && v > 0.34f) return false;                 // entre las piernas
                    return a <= Mathf.Lerp(0.78f, 0.97f, Mathf.Clamp01(v * 2.5f)) - Mathf.Max(0f, v - 0.4f) * 0.2f;
                default: return true;
            }
        }

        public void Build()
        {
            if (pos != null) return;
            int n = cols * rows;
            pos = new Vector3[n]; old = new Vector3[n]; pin = new Vector3[n]; pinned = new float[n]; solid = new bool[n];
            restX = width / (cols - 1); restY = height / (rows - 1);
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                    solid[y * cols + x] = Inside(shape, x * 2f / (cols - 1) - 1f, y / (float)(rows - 1));

            mesh = new Mesh { name = "Trapo_" + shape };
            mesh.MarkDynamic();
            verts = new Vector3[n * 2]; normals = new Vector3[n * 2];
            var uv = new Vector2[n * 2];
            for (int i = 0; i < n; i++) uv[i] = uv[i + n] = new Vector2((i % cols) * restX, (i / cols) * restY) * 2.2f;
            var tri = new System.Collections.Generic.List<int>();
            for (int y = 0; y < rows - 1; y++)
                for (int x = 0; x < cols - 1; x++)
                {
                    int a = y * cols + x, b = a + 1, c = a + cols, d = c + 1;
                    void T(int i, int j, int k)
                    {
                        if (!solid[i] || !solid[j] || !solid[k]) return;
                        tri.Add(i); tri.Add(k); tri.Add(j);
                        tri.Add(i + n); tri.Add(j + n); tri.Add(k + n);
                    }
                    T(a, b, c); T(b, d, c);
                }
            mesh.vertices = verts; mesh.uv = uv; mesh.triangles = tri.ToArray();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            rend = gameObject.AddComponent<MeshRenderer>();
            rend.sharedMaterial = material;
            rend.renderingLayerMask = 2u; // cambia todo el tiempo: que no cuente para la luz que rebota
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;
        }

        // ---------- Ponerla en algún lado ----------

        /// <summary>Coloca todos los puntos de una (u a lo ancho de 0 a 1, v a lo largo de 0 a 1).</summary>
        public void Lay(System.Func<float, float, Vector3> f)
        {
            Build();
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    int i = y * cols + x;
                    pos[i] = old[i] = f(x / (float)(cols - 1), y / (float)(rows - 1));
                }
            Wake();
            Draw();
        }

        public void Release() { for (int i = 0; i < pinned.Length; i++) pinned[i] = 0f; Wake(); }

        public void Pin(int x, int y, Vector3 world)
        {
            int i = y * cols + x;
            if (!awake && (pin[i] - world).sqrMagnitude > 1e-8f) Wake();
            pinned[i] = 1f; pin[i] = world;
        }

        public void Wake() { still = 0f; awake = true; }

        /// <summary>Corre la simulación de una, sin que se vea (al cargar partida).</summary>
        public void Settle(float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) Simulate(Step);
            Draw();
        }

        /// <summary>La tela viaja con Luis si él cambia de lugar de golpe.</summary>
        public void Shift(Vector3 by) { for (int i = 0; i < pos.Length; i++) { pos[i] += by; old[i] += by; pin[i] += by; } }

        void LateUpdate()
        {
            if (pos == null || !awake || PauseMenu.IsPaused) return;
            carry += Mathf.Min(Time.deltaTime, 0.05f);
            int steps = 0;
            while (carry >= Step && steps++ < 5) { Simulate(Step); carry -= Step; }
            if (steps == 0) return;
            Draw();
        }

        void Simulate(float dt)
        {
            float rx = restX * Scale, ry = restY * Scale, diag = Mathf.Sqrt(rx * rx + ry * ry);
            Vector3 g = Vector3.down * (9.8f * dt * dt);
            float maxMove = 0f, limit = 0.028f;
            int n = pos.Length;
            for (int i = 0; i < n; i++)
            {
                if (pinned[i] > 0f) { old[i] = pos[i]; pos[i] = pin[i]; continue; }
                Vector3 v = Vector3.ClampMagnitude((pos[i] - old[i]) * 0.985f, limit);
                old[i] = pos[i];
                pos[i] += v + g;
            }
            for (int it = 0; it < 7; it++)
            {
                for (int y = 0; y < rows; y++)
                    for (int x = 0; x < cols; x++)
                    {
                        int i = y * cols + x;
                        if (x + 1 < cols) Link(i, i + 1, rx, 1f);
                        if (y + 1 < rows) Link(i, i + cols, ry, 1f);
                        if (x + 1 < cols && y + 1 < rows) { Link(i, i + cols + 1, diag, 0.45f); Link(i + 1, i + cols, diag, 0.45f); }
                        // Cada dos puntos: la tela no se dobla como papel
                        if (x + 2 < cols) Link(i, i + 2, rx * 2f, 0.12f);
                        if (y + 2 < rows) Link(i, i + cols * 2, ry * 2f, 0.08f);
                    }
                if ((it & 1) == 0) Collide();
            }
            Collide();
            for (int i = 0; i < n; i++) if (solid[i]) maxMove = Mathf.Max(maxMove, (pos[i] - old[i]).sqrMagnitude);
            still = maxMove < 0.0006f * 0.0006f ? still + dt : 0f;
            if (still > 0.6f) awake = false;
        }

        void Link(int a, int b, float rest, float stiff)
        {
            Vector3 d = pos[b] - pos[a];
            float len = d.magnitude;
            if (len < 1e-6f) return;
            if (stiff < 1f && stiff < 0.2f && len > rest) return; // los de doblez sólo empujan para afuera
            float pa = pinned[a], pb = pinned[b];
            if (pa + pb > 1.5f) return;
            Vector3 c = d * ((len - rest) / len * stiff);
            if (pa > 0f) pos[b] -= c;
            else if (pb > 0f) pos[a] += c;
            else { pos[a] += c * 0.5f; pos[b] -= c * 0.5f; }
        }

        void Collide()
        {
            bool wall = wallNormal.sqrMagnitude > 0.5f;
            for (int i = 0; i < pos.Length; i++)
            {
                if (pinned[i] > 0f) continue;
                Vector3 p = pos[i];
                bool touched = false;
                if (p.y < floorY + thickness) { p.y = floorY + thickness; touched = true; }
                if (wall)
                {
                    float d = Vector3.Dot(p - wallPoint, wallNormal);
                    if (d < thickness) { p += wallNormal * (thickness - d); touched = true; }
                }
                for (int b = 0; b < boxes.Length; b++)
                {
                    Vector3 l = Quaternion.Inverse(boxes[b].rot) * (p - boxes[b].center);
                    Vector3 h = boxes[b].half + Vector3.one * thickness;
                    float dx = h.x - Mathf.Abs(l.x), dy = h.y - Mathf.Abs(l.y), dz = h.z - Mathf.Abs(l.z);
                    if (dx <= 0f || dy <= 0f || dz <= 0f) continue;
                    if (l.y > 0f && dy < dx + 0.015f && dy < dz + 0.015f) l.y = h.y; // por arriba antes que por el costado
                    else if (dx < dz) l.x = Mathf.Sign(l.x) * h.x;
                    else l.z = Mathf.Sign(l.z) * h.z;
                    p = boxes[b].rot * l + boxes[b].center;
                    touched = true;
                }
                if (touched) old[i] = Vector3.Lerp(old[i], p, 0.55f); // roce: no patina
                pos[i] = p;
            }
        }

        void Draw()
        {
            int n = pos.Length;
            Vector3 origin = pos[(rows / 2) * cols + cols / 2];
            transform.position = origin;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    int i = y * cols + x;
                    Vector3 dx = pos[y * cols + Mathf.Min(x + 1, cols - 1)] - pos[y * cols + Mathf.Max(x - 1, 0)];
                    Vector3 dy = pos[Mathf.Min(y + 1, rows - 1) * cols + x] - pos[Mathf.Max(y - 1, 0) * cols + x];
                    Vector3 nn = Vector3.Cross(dx, -dy).normalized;
                    // Dos caras con un mínimo de grosor
                    verts[i] = pos[i] - origin + nn * 0.002f; verts[i + n] = pos[i] - origin - nn * 0.002f;
                    normals[i] = nn; normals[i + n] = -nn;
                }
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
