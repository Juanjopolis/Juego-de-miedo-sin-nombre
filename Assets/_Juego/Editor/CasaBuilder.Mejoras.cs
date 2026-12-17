using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static JuegoDeMiedo.EditorTools.Escultura;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>La comida, los vidrios rotos, la gatera, el pis, los veladores de enchufe y la biblioteca.</summary>
    public static partial class CasaBuilder
    {
        // ---------- Fideos con tuco ----------

        /// <summary>Un plato de fideos con tuco. Va como hijo del plato, así se levanta con él. "much" = cuánto queda (0 a 1).</summary>
        static void Noodles(Transform plate, int seed, float much)
        {
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            float radius = Mathf.Lerp(0.058f, 0.092f, much), top = Mathf.Lerp(0.014f, 0.046f, much);
            float H(float r) => 0.0095f + top * Mathf.Pow(Mathf.Clamp01(1f - r * r / (radius * radius)), 0.8f);
            var parts = new List<Mesh>();
            int n = Mathf.RoundToInt(Mathf.Lerp(40, 105, much));
            for (int i = 0; i < n; i++)
            {
                // Cada fideo da una vuelta floja alrededor de un centro cualquiera
                float ca = R(0, 6.28f), cr = radius * 0.45f * Mathf.Sqrt(R(0, 1)), cx = Mathf.Cos(ca) * cr, cz = Mathf.Sin(ca) * cr;
                float a = R(0, 6.28f), turn = R(0.35f, 0.75f) * (rnd.Next(2) == 0 ? -1 : 1), r = R(0.3f, 0.62f) * radius, lift = R(-0.004f, 0.003f);
                var p = new Vector3[8];
                for (int k = 0; k < p.Length; k++)
                {
                    float x = cx + Mathf.Cos(a) * r, z = cz + Mathf.Sin(a) * r;
                    p[k] = new Vector3(x, Mathf.Max(0.0095f, H(new Vector2(x, z).magnitude) + lift + R(-0.0015f, 0.0015f)), z);
                    a += turn; r *= R(0.9f, 1.1f);
                }
                parts.Add(Formas.Tube(0.0017f, p));
            }
            Shape("Fideos", plate, Vector3.zero, Formas.Join("Fideos_" + seed, parts.ToArray()), MakeMat("Fideos", new Color(0.78f, 0.56f, 0.24f), 0.55f));
            var sauce = MakeMat("Salsa", new Color(0.42f, 0.055f, 0.015f), 0.72f);
            Shape("Tuco", plate, new Vector3(0.004f, H(0.02f) - 0.002f, 0), Formas.Heap(1f), sauce, new Vector3(0, seed * 50, 0)).transform.localScale = new Vector3(radius * 1.35f, 0.02f, radius * 1.25f);
            var meat = MakeMat("Carne_Picada", new Color(0.2f, 0.075f, 0.035f), 0.4f);
            for (int i = 0; i < 26; i++)
            {
                float a = R(0, 6.28f), r = radius * 0.6f * Mathf.Sqrt(R(0, 1));
                Shape("Carne", plate, new Vector3(Mathf.Cos(a) * r, H(r) + 0.003f, Mathf.Sin(a) * r), Formas.Rounded(new Vector3(R(0.004f, 0.009f), R(0.004f, 0.007f), R(0.004f, 0.009f)), 0.0018f, 1f, 2), meat, new Vector3(R(0, 90), R(0, 360), R(0, 90)));
            }
            var cheese = new List<Mesh>();
            for (int i = 0; i < 34; i++)
            {
                float a = R(0, 6.28f), r = radius * 0.65f * Mathf.Sqrt(R(0, 1)), da = R(0, 6.28f), y = H(r) + 0.0075f;
                Vector3 c = new(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), d = new Vector3(Mathf.Cos(da), R(-0.2f, 0.2f), Mathf.Sin(da)) * R(0.002f, 0.005f);
                cheese.Add(Formas.Tube(0.0006f, c - d, c + Vector3.up * 0.0006f, c + d));
            }
            Shape("Queso", plate, Vector3.zero, Formas.Join("Queso_" + seed, cheese.ToArray()), MakeMat("Queso_Rallado", new Color(0.9f, 0.82f, 0.58f), 0.3f));
            // Manchitas de salsa en el borde
            for (int i = 0; i < 5; i++)
            {
                float a = R(0, 6.28f), r = R(0.082f, 0.1f);
                Sphere("Mancha", plate, new Vector3(Mathf.Cos(a) * r, 0.0155f, Mathf.Sin(a) * r), new Vector3(R(0.006f, 0.016f), 0.0018f, R(0.005f, 0.01f)), sauce);
            }
        }

        /// <summary>Un tenedor o un cuchillo, con el mango hacia -Z.</summary>
        static void Cutlery(Transform g, Vector3 pos, bool fork)
        {
            var t = Group(fork ? "Tenedor" : "Cuchillo", g);
            t.position = pos;
            Shape("Mango", t, new Vector3(0, 0, -0.045f), Formas.Rounded(new Vector3(0.011f, 0.003f, 0.09f), 0.0014f), chrome);
            if (fork)
            {
                Shape("Cuello", t, new Vector3(0, 0.0005f, 0.018f), Formas.Rounded(new Vector3(0.005f, 0.0026f, 0.045f), 0.0012f), chrome);
                Shape("Cabeza", t, new Vector3(0, 0.001f, 0.045f), Formas.Rounded(new Vector3(0.022f, 0.0022f, 0.018f), 0.001f), chrome);
                for (int i = 0; i < 4; i++) Shape("Diente", t, new Vector3(-0.0093f + i * 0.0062f, 0.001f, 0.07f), Formas.Rounded(new Vector3(0.0026f, 0.002f, 0.04f), 0.0009f), chrome);
            }
            else Shape("Hoja", t, new Vector3(0.0015f, 0.0005f, 0.052f), Formas.Rounded(new Vector3(0.016f, 0.0014f, 0.108f), 0.0006f), chrome);
        }

        static void SauceSmear(Transform plate)
        {
            var sauce = MakeMat("Salsa", new Color(0.42f, 0.055f, 0.015f), 0.72f);
            foreach (var (x, z, w, d) in new[] { (0.01f, 0.01f, 0.07f, 0.04f), (-0.03f, -0.02f, 0.035f, 0.05f), (0.045f, -0.03f, 0.02f, 0.02f) })
                Sphere("Mancha", plate, new Vector3(x, 0.0065f, z), new Vector3(w, 0.002f, d), sauce);
        }

        // ---------- Vidrios rotos ----------

        static Material ShardMat()
        {
            var mat = Mats.Make("Vidrio_Astillas", new Color(0.8f, 0.95f, 0.95f, 0.3f), 0.97f);
            mat.SetColor("_EmissionColor", new Color(0.05f, 0.065f, 0.065f)); mat.EnableKeyword("_EMISSION"); // el filo agarra algo de luz
            mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f); mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.One); mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Pedazo curvo de la pared de un vaso, con el borde de arriba partido en picos.</summary>
        static Mesh GlassWall(System.Random rnd, float a0, float a1, float low, float high, bool bottom)
        {
            const float r0 = 0.0285f, r1 = 0.034f, th = 0.0018f, full = 0.11f;
            int n = Mathf.Max(3, Mathf.RoundToInt((a1 - a0) * 4.5f));
            var v = new List<Vector3>(); var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int k = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
            var h = new float[n + 1];
            for (int i = 0; i <= n; i++) h[i] = Mathf.Lerp(low, high, (float)rnd.NextDouble()) * (i % 2 == 0 ? 1f : 0.55f);
            if (a1 - a0 > 6.2f) h[n] = h[0];
            Vector3 P(int i, float y, float inset) { float a = Mathf.Lerp(a0, a1, (float)i / n), r = Mathf.Lerp(r0, r1, y / full) - inset; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            for (int i = 0; i < n; i++)
            {
                Quad(P(i, 0, 0), P(i, h[i], 0), P(i + 1, h[i + 1], 0), P(i + 1, 0, 0));
                Quad(P(i + 1, 0, th), P(i + 1, h[i + 1], th), P(i, h[i], th), P(i, 0, th));
                Quad(P(i, h[i], 0), P(i, h[i], th), P(i + 1, h[i + 1], th), P(i + 1, h[i + 1], 0));
                if (bottom) foreach (float y in new[] { 0.0005f, 0.009f }) Quad(new Vector3(0, y, 0), P(i, y, 0), P(i + 1, y, 0), new Vector3(0, y, 0));
            }
            var mesh = new Mesh { name = "Vaso_Roto" };
            mesh.SetVertices(v); mesh.SetUVs(0, new List<Vector2>(new Vector2[v.Count])); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        static void BrokenGlass(CasaRefs r, Transform g)
        {
            var at = new Vector3(2.55f, 0f, 1.05f);
            var shards = Group("Vidrios_Rotos", g);
            shards.position = at;
            var rnd = new System.Random(4);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var mat = ShardMat();
            // El culo del vaso quedó casi entero, volcado; y tres pedazos curvos grandes
            Shape("Culo", shards, new Vector3(0.05f, 0.026f, 0.03f), GlassWall(rnd, 0, Mathf.PI * 2, 0.02f, 0.062f, true), mat, new Vector3(0, 40, 78));
            foreach (var (x, z, a, y0, y1, yaw) in new[] { (-0.1f, 0.08f, 1.7f, 0.04f, 0.085f, 20f), (0.17f, -0.07f, 1.3f, 0.03f, 0.07f, 130f), (0.02f, -0.17f, 1.0f, 0.03f, 0.06f, 250f) })
            {
                var c = Shape("Pedazo", shards, Vector3.zero, GlassWall(rnd, -a / 2, a / 2, y0, y1, false), mat);
                c.transform.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, 90);  // apoyado sobre la panza
                c.transform.localPosition = new Vector3(x, 0, z);
                c.transform.position += Vector3.up * (0.002f - c.GetComponent<Renderer>().bounds.min.y);
            }
            // Astillas: polígonos desparejos, muchas chiquitas y pocas grandes
            for (int i = 0; i < 64; i++)
            {
                float size = Mathf.Lerp(0.006f, 0.04f, Mathf.Pow(R(0, 1), 2.2f)), an = R(0, 6.28f), dist = Mathf.Pow(R(0, 1), 0.75f) * 0.48f;
                int corners = rnd.Next(3, 6);
                var outline = new List<Vector2>();
                for (int k = 0; k < corners; k++)
                {
                    float a = (k + R(-0.28f, 0.28f)) * 6.283f / corners, rr = size * R(0.45f, 1.15f);
                    outline.Add(new Vector2(Mathf.Cos(a) * rr * 1.5f, Mathf.Sin(a) * rr));
                }
                var s = Shape("Astilla", shards, new Vector3(Mathf.Cos(an) * dist, 0.0014f, Mathf.Sin(an) * dist), Formas.Extrude(outline, Vector2.zero, 0.0019f, 1f), mat);
                s.transform.localRotation = Quaternion.Euler(0, R(0, 360), 0) * Quaternion.Euler(90f + R(-7f, 7f), 0, 0);
            }
            // El agua que tenía adentro
            Shape("Agua_Vaso", shards, new Vector3(0.06f, 0.0012f, 0.02f), PuddleMesh("Charco_Vaso", 0.17f, 3), m.Puddle);
            foreach (var rr in shards.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var t in shards.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            shards.gameObject.AddComponent<CrunchFloor>();
            shards.gameObject.SetActive(false);
            r.glassShards = shards.gameObject;
            r.glassBreakPoint = Point("Vaso_Rompe", at + Vector3.up * 0.2f, 0, g);
        }

        /// <summary>Charquito de forma despareja, con el borde apenas más bajo.</summary>
        static Mesh PuddleMesh(string name, float radius, int seed)
        {
            const int n = 72;
            var v = new List<Vector3> { new Vector3(0, 0.0022f, 0) }; var t = new List<int>(); var uv = new List<Vector2> { Vector2.zero };
            foreach (var (k, y) in new[] { (0.9f, 0.0022f), (1f, 0.0001f) })
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2 / n;
                    float r = radius * (0.82f + 0.13f * Mathf.Sin(a * 2 + seed) + 0.09f * Mathf.Sin(a * 3 + seed * 2.3f) + 0.05f * Mathf.Sin(a * 7 + seed * 1.7f)) * k;
                    var p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                    v.Add(p); uv.Add(new Vector2(p.x, p.z));
                }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                t.AddRange(new[] { 0, 1 + j, 1 + i, 1 + i, 1 + j, 1 + n + j, 1 + i, 1 + n + j, 1 + n + i });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }

        // ---------- El Gordito: el pis, abajo de la cama, la gatera ----------

        static void CatStuffUpstairs(CasaRefs r, Transform g)
        {
            var pee = Shape("Pis_Gordito", g, new Vector3(1.04f, UP + 0.007f, 2.45f), PuddleMesh("Charco_Pis", 0.36f, 5), m.Pee);
            pee.isStatic = false;
            pee.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            pee.SetActive(false);
            r.peePuddle = pee;

            var loose = CuerpoLuis.LooseSock();
            var dirty = Mats.Make("Medias_Sucias", new Color(0.52f, 0.44f, 0.16f), 0.55f);
            var socks = Group("Medias_Tiradas", g);
            foreach (var (x, z, yaw, roll) in new[] { (1.92f, 2.72f, 30f, 4f), (2.12f, 2.5f, -65f, -5f) })
            {
                var s = Shape("Media", socks, new Vector3(x, UP + 0.016f, z), loose, dirty, new Vector3(0, yaw, roll));
                s.isStatic = false;
                s.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            socks.gameObject.SetActive(false);
            r.socksOnFloor = socks.gameObject;

            r.underBed = Prop(g, "Abajo_De_La_Cama", new Vector3(1.6f, UP + 0.12f, 1.35f), new Vector3(0.14f, 0.24f, 0.9f), "Mirar abajo de la cama", 4f, "Pelusa y una media vieja.");
        }

        static void CatFlapAndBowls(CasaRefs r, Transform g)
        {
            const float z = 1.36f, w = 0.3f, h = 0.4f, y0 = 0.02f;
            var things = Group("Cosas_Del_Gordito", g);
            var flap = Group("Gatera", things);
            flap.position = new Vector3(0f, 0f, z);
            Box("Hueco", flap, new Vector3(0.0185f, y0 + h / 2, 0), new Vector3(0.003f, h, w), m.Shadow, false);
            foreach (float s in new[] { -1f, 1f }) Shape("Marco", flap, new Vector3(0.018f, y0 + h / 2, s * (w / 2 + 0.018f)), Formas.Rounded(new Vector3(0.036f, h + 0.07f, 0.038f), 0.008f), bone);
            Shape("Marco", flap, new Vector3(0.018f, y0 + h + 0.018f, 0), Formas.Rounded(new Vector3(0.036f, 0.038f, w + 0.07f), 0.008f), bone);
            Shape("Umbral", flap, new Vector3(0.018f, 0.012f, 0), Formas.Rounded(new Vector3(0.036f, 0.024f, w + 0.07f), 0.006f), bone);
            var hinge = Group("Tapita", flap);
            hinge.localPosition = new Vector3(0.027f, y0 + h - 0.004f, 0);
            Shape("Hoja", hinge, new Vector3(0, -h / 2 + 0.008f, 0), Formas.Rounded(new Vector3(0.006f, h - 0.02f, w - 0.016f), 0.0025f), MakeMat("Gatera_Hoja", new Color(0.42f, 0.4f, 0.36f), 0.6f));
            Shape("Eje", hinge, Vector3.zero, Formas.Tube(0.004f, new(0, 0, -w / 2), new(0, 0, 0), new(0, 0, w / 2)), chrome);
            var cf = flap.gameObject.AddComponent<CatFlap>();
            cf.flap = hinge;
            r.catFlap = cf;
            Prop(flap, "Gatera", new Vector3(0.1f, 0.22f, z), new Vector3(0.2f, 0.44f, 0.36f), "Mirar la gatera", 2f,
                "La gatera del Gordito. Entra y sale cuando quiere.", "La puso el abuelo. Mamá nunca la quiso.", "¿Cabrá algo más grande que un gato por acá?");
            // Platito con alimento y agua
            foreach (var (bz, name) in new[] { (0.98f, "Plato_Alimento"), (0.78f, "Plato_Agua") })
            {
                var dish = Shape(name, things, new Vector3(0.14f, 0f, bz), Cup(new(0.001f, 0.006f), new(0.055f, 0.007f), new(0.066f, 0.034f), new(0.07f, 0.036f), new(0.074f, 0.034f), new(0.08f, 0.001f), new(0.001f, 0f)), m.Orange);
                if (name == "Plato_Agua") { Cyl("Agua", dish.transform, new Vector3(0, 0.024f, 0), 0.122f, 0.003f, m.Puddle); continue; }
                var rnd = new System.Random(8);
                var bits = new List<Mesh>();
                for (int i = 0; i < 70; i++)
                {
                    float a = (float)rnd.NextDouble() * 6.28f, q = Mathf.Sqrt((float)rnd.NextDouble()) * 0.05f;
                    bits.Add(Formas.Moved(Formas.Rounded(new Vector3(0.011f, 0.007f, 0.009f), 0.003f, 1f, 2), new Vector3(Mathf.Cos(a) * q, 0.012f + (0.05f - q) * 0.35f + (float)rnd.NextDouble() * 0.006f, Mathf.Sin(a) * q)));
                }
                Shape("Alimento", dish.transform, Vector3.zero, Formas.Join("Alimento", bits.ToArray()), MakeMat("Alimento_Gato", new Color(0.3f, 0.17f, 0.08f), 0.15f));
            }
            Prop(things, "Plato_Gato", new Vector3(0.16f, 0.08f, 0.88f), new Vector3(0.24f, 0.18f, 0.44f), "Mirar el plato del Gordito", 2f,
                "Está lleno. No comió nada.", "Qué raro. El Gordito siempre se come todo.");
            foreach (var t in things.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            r.catThings = things.gameObject;
        }

        // ---------- Veladores de enchufe ----------

        static void NightLights(Transform g)
        {
            void One(string name, Vector3 pos, float yaw, float power, float range)
            {
                var t = Placed(name, g, pos, yaw);
                Shape("Base", t, new Vector3(0, 0, 0.012f), Formas.Rounded(new Vector3(0.05f, 0.075f, 0.022f), 0.006f), bone);
                var mat = Mats.Make("Velador_Enchufe", new Color(0.75f, 0.6f, 0.42f), 0.4f);
                mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.2f) * 1.4f);
                var shade = Shape("Pantallita", t, new Vector3(0, 0.02f, 0.03f), Formas.Rounded(new Vector3(0.058f, 0.07f, 0.03f), 0.012f), mat);
                shade.isStatic = false;
                var rr = shade.GetComponent<Renderer>();
                rr.shadowCastingMode = ShadowCastingMode.Off;
                var l = PointLight("Luz_Velador_Enchufe", t.TransformPoint(new Vector3(0, 0.06f, 0.14f)), new Color(1f, 0.58f, 0.26f), power, range, true, t);
                var nl = t.gameObject.AddComponent<NightLight>();
                nl.lamp = l; nl.shade = rr;
            }
            One("Velador_Pasillo", new Vector3(8.3f, UP + 0.3f, 4f + T / 2 + 0.017f), 0f, 0.5f, 4.5f);
            One("Velador_Pasillo_Oeste", new Vector3(5.35f, UP + 0.3f, 5.398f), 180f, 0.45f, 4.5f);
            One("Velador_Pie_Escalera", new Vector3(7.2f + T + 0.002f, 0.32f, 8.55f), 90f, 0.5f, 4.5f);
        }

        // ---------- Biblioteca ----------

        /// <summary>Acomoda algo adentro de un cubículo de la biblioteca: lo achica si no entra y lo apoya en el estante.</summary>
        static void Tuck(GameObject go, float x, float y, float z, float maxX, float maxY, float maxZ)
        {
            Bounds B()
            {
                Bounds? b = null;
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { if (b == null) b = r.bounds; else { var q = b.Value; q.Encapsulate(r.bounds); b = q; } }
                return b.Value;
            }
            var s = B().size;
            float k = Mathf.Min(1f, maxX / s.x, maxY / s.y, maxZ / s.z);
            go.transform.localScale *= k;
            var c = B();
            go.transform.position += new Vector3(x - c.center.x, y - c.min.y, z - c.center.z);
            Debug.Log("[Batch] Estante: " + go.name + " x" + k.ToString("F2") + " " + B().size.ToString("F2"));
        }
    }
}
