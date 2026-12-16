using UnityEngine;
using UnityEngine.Rendering;
using static JuegoDeMiedo.EditorTools.Escultura;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// Lo que se ve por la rendija de la cortina desde la cama: primero media cabeza y ocho deditos contra el vidrio;
    /// después del pestañeo, una rama con ramitas y un manojo de hojas en esos mismos lugares.
    /// </summary>
    public static class FiguraVentana
    {
        static readonly Vector3 LyingEye = new(1.05f, 3.85f, 0.28f);
        static readonly Vector3 Eyes = new(-0.2f, 4.066f, 2.377f); // entre los dos ojos
        // Dónde apoya cada dedo en el vidrio (z) y a qué altura
        static readonly float[] FingerZ = { 1.925f, 1.968f, 2.012f, 2.05f, 2.2f, 2.238f, 2.281f, 2.322f };
        static readonly float[] FingerY = { 4.028f, 4.052f, 4.058f, 4.036f, 4.04f, 4.062f, 4.054f, 4.024f };
        const float GlassX = -0.05f;

        static Vector3 M(Vector3 p) { p.x = Mathf.Abs(p.x); return p; }

        static float Head(Vector3 p)
        {
            // 0 = entre los ojos, mira hacia +Z
            var q = M(p);
            float d = Ellipsoid(p, new Vector3(0, 0.045f, -0.085f), new Vector3(0.076f, 0.1f, 0.096f));
            d = Union(d, Ellipsoid(p, new Vector3(0, -0.04f, -0.055f), new Vector3(0.055f, 0.085f, 0.06f)), 0.04f);
            d = Union(d, Capsule(q, new Vector3(0.012f, 0.021f, -0.002f), new Vector3(0.05f, 0.022f, -0.022f), 0.008f, 0.006f), 0.014f);
            d = Cut(d, Ellipsoid(q, new Vector3(0.031f, 0f, 0.008f), new Vector3(0.0215f, 0.0165f, 0.026f)), 0.011f);
            d = Union(d, Capsule(p, new Vector3(0, 0.005f, -0.004f), new Vector3(0, -0.04f, 0.004f), 0.005f, 0.006f), 0.014f);
            return d;
        }

        static float Hair(Vector3 p)
        {
            float an = Mathf.Atan2(p.x, p.z + 0.085f);
            float d = Ellipsoid(p, new Vector3(0, 0.048f, -0.088f), new Vector3(0.081f, 0.103f, 0.101f)) + 0.003f * Mathf.Sin(an * 40f + p.y * 25f);
            // Mechones mojados que caen sobre la frente
            float line = 0.052f + 0.022f * Mathf.Sin(p.x * 130f + 1f) + 0.012f * Mathf.Sin(p.x * 310f);
            return Cut(d, Mathf.Max(p.y - line, -0.06f - p.z), 0.004f);
        }

        static float Balls(Vector3 p) => (M(p) - new Vector3(0.031f, 0f, -0.0105f)).magnitude - 0.0165f;
        static float Pupils(Vector3 p) => Ellipsoid(M(p), new Vector3(0.0305f, 0.0005f, 0.0052f), new Vector3(0.0034f, 0.0034f, 0.002f));

        static float Fingers(Vector3 w)
        {
            float d = 1f;
            for (int i = 0; i < 8; i++)
            {
                float z = FingerZ[i], y = FingerY[i], lean = (i % 4 - 1.5f) * 0.006f * (i < 4 ? 1f : 1f);
                Vector3 tip = new(GlassX - 0.0065f, y, z), mid = new(GlassX - 0.02f, y - 0.03f, z - lean * 0.6f), low = new(GlassX - 0.024f, y - 0.075f, z - lean * 1.6f), root = new(GlassX - 0.05f, 3.9f, z - lean * 2.6f);
                float f = Union(Capsule(w, tip, mid, 0.0062f, 0.0068f), Capsule(w, mid, low, 0.0068f, 0.0074f), 0.003f);
                f = Union(f, Capsule(w, low, root, 0.0074f, 0.0085f), 0.003f);
                f = Union(f, Ellipsoid(w, mid, new Vector3(0.0075f, 0.0075f, 0.0078f)), 0.002f);
                // La yema aplastada contra el vidrio
                f = Union(f, Ellipsoid(w, tip + new Vector3(0.004f, -0.003f, 0), new Vector3(0.0025f, 0.0095f, 0.0072f)), 0.003f);
                d = Union(d, f, 0.002f);
            }
            return d;
        }

        static GameObject Part(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Figure(Transform parent)
        {
            var root = new GameObject("Asomado_Ventana").transform;
            root.SetParent(parent, false);
            root.position = Eyes;
            var skin = CasaBuilder.MakeMat("Piel_Asomado", new Color(0.5f, 0.5f, 0.47f), 0.45f);
            var hair = CasaBuilder.MakeMat("Pelo_Asomado", new Color(0.012f, 0.011f, 0.011f), 0.7f);
            var ball = CasaBuilder.MakeMat("Ojo_Asomado", new Color(0.8f, 0.79f, 0.72f), 0.85f);
            ball.EnableKeyword("_EMISSION");
            ball.SetColor("_EmissionColor", new Color(0.05f, 0.05f, 0.045f));
            var pupil = CasaBuilder.MakeMat("Pupila_Asomado", new Color(0.004f, 0.004f, 0.004f), 0.9f);
            var head = new GameObject("Cabeza").transform;
            head.SetParent(root, false);
            Vector3 to = LyingEye - Eyes;
            head.rotation = Quaternion.LookRotation(to) * Quaternion.Euler(6f, 0, 9f); // mira fijo a la cama, con la cabeza ladeada
            Part("Cara", head, Save("Asomado_Cara", new Vector3(-0.1f, -0.14f, -0.2f), new Vector3(0.1f, 0.17f, 0.05f), 0.0028f, Head), skin);
            Part("Pelo", head, Save("Asomado_Pelo", new Vector3(-0.1f, -0.08f, -0.21f), new Vector3(0.1f, 0.175f, 0.04f), 0.0025f, Hair), hair);
            Part("Ojos", head, Save("Asomado_Ojos", new Vector3(-0.055f, -0.025f, -0.035f), new Vector3(0.055f, 0.025f, 0.015f), 0.0018f, Balls), ball);
            Part("Pupilas", head, Save("Asomado_Pupilas", new Vector3(-0.04f, -0.008f, 0f), new Vector3(0.04f, 0.008f, 0.01f), 0.0008f, Pupils), pupil);
            var hands = Part("Deditos", root, Save("Asomado_Deditos", new Vector3(-0.12f, 3.89f, 1.89f), new Vector3(-0.04f, 4.08f, 2.36f), 0.0018f, Fingers), skin);
            hands.transform.position = Vector3.zero;
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        public static GameObject Branch(Transform parent, Material bark, Material leaves)
        {
            var root = new GameObject("Rama_En_La_Ventana").transform;
            root.SetParent(parent, false);
            root.position = Eyes;
            // Seca y clara, para que con la luna se vea bien que es una rama
            bark = CasaBuilder.MakeMat("Rama_Seca", new Color(0.5f, 0.42f, 0.34f), 0.15f);
            leaves = CasaBuilder.MakeMat("Hojas_Secas", new Color(0.44f, 0.36f, 0.17f), 0.2f);
            void Twig(Vector3 a, Vector3 b, Vector3 c, float ra, float rb)
            {
                var g = Part("Ramita", root, Formas.Branch(a, b, c, ra, rb), bark);
                g.transform.position = Vector3.zero;
            }
            // La rama que llega del árbol y, donde estaban los dedos, ocho ramitas finas
            Twig(new Vector3(-0.5f, 4.23f, 2.1f), new Vector3(-0.25f, 4.05f, 2.15f), new Vector3(-0.1f, 3.93f, 2.42f), 0.028f, 0.012f);
            for (int i = 0; i < 8; i++)
            {
                float z = FingerZ[i], side = (i % 3 - 1) * 0.02f;
                Twig(new Vector3(-0.17f, 3.93f, z + side * 2f), new Vector3(-0.1f, 3.96f, z + side), new Vector3(GlassX - 0.004f, FingerY[i] + 0.012f * (i % 2), z), 0.007f, 0.0025f);
            }
            // Y donde estaba la cabeza, un manojo de hojas secas
            var rnd = new System.Random(11);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var leaf = new Mesh { name = "Hoja" };
            leaf.vertices = new[] { new Vector3(0, 0, 0), new Vector3(0.016f, 0.004f, 0.03f), new Vector3(0, -0.003f, 0.075f), new Vector3(-0.016f, 0.004f, 0.03f) };
            leaf.uv = new[] { new Vector2(0.5f, 0), new Vector2(1, 0.4f), new Vector2(0.5f, 1), new Vector2(0, 0.4f) };
            leaf.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            leaf.RecalculateNormals();
            leaves.SetFloat("_Cull", 0f);
            for (int i = 0; i < 46; i++)
            {
                var dir = new Vector3(R(-1, 1), R(-0.7f, 1), R(-1, 1)).normalized;
                var g = Part("Hoja", root, leaf, leaves);
                g.transform.position = Eyes + new Vector3(0, 0.035f, 0) + dir * R(0.015f, 0.075f);
                g.transform.rotation = Quaternion.LookRotation(dir + new Vector3(0, -0.5f, 0)) * Quaternion.Euler(0, 0, R(0, 360));
                g.transform.localScale = Vector3.one * R(0.75f, 1.2f);
            }
            Twig(new Vector3(-0.42f, 4.2f, 2.2f), new Vector3(-0.3f, 4.2f, 2.3f), Eyes, 0.012f, 0.005f);
            // La luna le da de lleno: se tiene que ver bien que era una rama
            var moon = new GameObject("Luz_De_Luna_En_La_Rama").AddComponent<Light>();
            moon.transform.SetParent(root, false);
            moon.transform.position = new Vector3(-0.12f, 4.3f, 2.12f);
            moon.type = LightType.Point;
            moon.color = new Color(0.6f, 0.7f, 1f);
            moon.intensity = 0.85f;
            moon.range = 0.9f;
            moon.shadows = LightShadows.None;
            return root.gameObject;
        }
    }
}
