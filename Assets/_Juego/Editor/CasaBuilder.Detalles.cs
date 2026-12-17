using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static JuegoDeMiedo.EditorTools.Escultura;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// Lo que le da personalidad a cada ambiente: empapelados, pintura, boiserie, molduras, alfombras, posters,
    /// enchufes, el hogar de ladrillo, la radio, el lavarropas, el arbolito...
    /// Los dibujos propios (Texturas/Propias) los hace Herramientas/dibujos.ps1.
    /// </summary>
    public static partial class CasaBuilder
    {
        static Material paperDining, paperLiving, paperMom, paintKitchen, paintLuis, paintHallLow, paintHallHigh, panelWood, panelWhite, molding, brick, parquet, pine, brass, runner, gingham, gas;

        static Texture2D OwnTex(string name)
        {
            string p = Root + "/Texturas/Propias/" + name + ".png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(p);
            if (imp.anisoLevel != 8 || imp.maxTextureSize != 2048) { imp.anisoLevel = 8; imp.maxTextureSize = 2048; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        static void DetailMats()
        {
            Material Tex(string name, string asset, Color tint, float meters, int grain = 0, float normal = 1f, float smooth = 1f)
            {
                var mat = Mats.Make(name, Color.white, 0.5f);
                ModelosReales.Dress(mat, asset, tint, normal, smooth);
                m.Tiled[mat] = (meters, grain);
                return mat;
            }
            // Dibujo propio con el relieve y el brillo de un papel (o una tela) de verdad
            Material Own(string name, string tex, string relief, float meters, float smooth, float normal = 0.6f)
            {
                var mat = Tex(name, relief, Color.white, meters, 0, normal, smooth);
                mat.SetTexture("_BaseMap", OwnTex(tex));
                return mat;
            }
            paperDining = Own("Empapelado_Comedor", "Empapelado_Comedor", "Wallpaper001A", 2.12f, 1f);
            paperLiving = Own("Empapelado_Living", "Empapelado_Living", "Wallpaper001A", 2.12f, 0.9f);
            paperMom = Own("Empapelado_Mama", "Empapelado_Mama", "Wallpaper001A", 2.12f, 0.8f);
            paintKitchen = Tex("Pintura_Cocina", "PaintedPlaster017", new Color(0.86f, 0.9f, 0.74f), 2.5f, 0, 0.35f, 0.9f);
            paintLuis = Tex("Pintura_Luis", "PaintedPlaster017", new Color(0.62f, 0.71f, 0.79f), 2.5f, 0, 0.35f, 0.8f);
            paintHallLow = Tex("Pintura_Pasillo_Abajo", "PaintedPlaster017", new Color(0.4f, 0.5f, 0.42f), 2.5f, 0, 0.4f, 1.6f);
            paintHallHigh = Tex("Pintura_Pasillo_Arriba", "PaintedPlaster017", new Color(0.98f, 0.92f, 0.78f), 2.5f, 0, 0.35f, 0.8f);
            panelWood = Tex("Boiserie_Madera", "Wood051", new Color(0.95f, 0.8f, 0.68f), 1.1f, 1, 0.8f, 1f);
            panelWhite = Tex("Boiserie_Pintada", "Wood051", Color.white, 1.1f, 1, 0.5f, 1f);
            panelWhite.SetTexture("_BaseMap", null); panelWhite.SetColor("_BaseColor", new Color(0.66f, 0.63f, 0.55f));
            molding = Mats.Make("Moldura_Yeso", new Color(0.78f, 0.76f, 0.7f), 0.25f);
            brick = Tex("Ladrillo", "Bricks090", new Color(0.86f, 0.74f, 0.68f), 1.3f);
            parquet = Tex("Parquet_Espina", "herringbone_parquet", new Color(0.82f, 0.68f, 0.56f), 2f);
            pine = Tex("Tablas_Viejas", "Planks037A", Color.white, 1.4f, 1);
            brass = Mats.Make("Bronce", new Color(0.62f, 0.44f, 0.2f), 0.7f, 0.75f);
            runner = Own("Camino_Persa", "Camino_Persa", "Carpet015", 1f, 1f, 0.7f);
            runner.SetFloat("_Cull", 0f);
            gingham = Own("Mantel_Cuadros", "Mantel_Cuadros", "Fabric032", 0.9f, 1f, 0.5f);
            gingham.SetFloat("_Cull", 0f);
            gas = Mats.Make("Llama_Piloto", new Color(0.02f, 0.04f, 0.1f), 0.2f);
            gas.EnableKeyword("_EMISSION"); gas.SetColor("_EmissionColor", new Color(0.1f, 0.35f, 1f) * 1.6f);
        }

        // ---------- Revestimientos ----------

        /// <summary>Forra una pared por dentro. "face" es la cara de la pared, "dir" para qué lado está la habitación.</summary>
        static void Cover(Transform g, bool alongX, float face, float dir, float a, float b, float y0, float y1, Material mat, params Hole[] holes)
        {
            const float th = 0.002f;
            void Piece(float s0, float s1, float u0, float u1)
            {
                if (s1 - s0 < 0.005f || u1 - u0 < 0.005f) return;
                float c0 = Mathf.Min(face, face + dir * th), c1 = Mathf.Max(face, face + dir * th);
                var go = alongX ? Block("Revestimiento", g, new Vector3(s0, u0, c0), new Vector3(s1, u1, c1), mat, false) : Block("Revestimiento", g, new Vector3(c0, u0, s0), new Vector3(c1, u1, s1), mat, false);
                go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            }
            float cur = a;
            var list = new List<Hole>(holes);
            list.Sort((p, q) => p.a.CompareTo(q.a));
            foreach (var h in list)
            {
                Piece(cur, h.a, y0, y1);
                Piece(h.a, h.b, y0, Mathf.Min(y1, h.bottom));
                Piece(h.a, h.b, Mathf.Max(y0, h.top), y1);
                cur = h.b;
            }
            Piece(cur, b, y0, y1);
        }

        /// <summary>Tramos de pared libres de puertas (las ventanas no cortan: el zócalo alto pasa por abajo).</summary>
        static List<(float a, float b)> Spans(float a, float b, float margin, Hole[] holes, bool top = false)
        {
            var list = new List<Hole>(holes);
            list.Sort((p, q) => p.a.CompareTo(q.a));
            var r = new List<(float, float)>();
            float cur = a;
            foreach (var h in list)
            {
                if (top ? h.top < 99f : h.bottom > 0.5f) continue;
                if (h.a - margin > cur + 0.02f) r.Add((cur, h.a - margin));
                cur = h.b + margin;
            }
            if (b > cur + 0.02f) r.Add((cur, b));
            return r;
        }

        /// <summary>Moldura pegada a la pared: un perfil (sale, sube) estirado a lo largo.</summary>
        static void Profile(Transform g, string name, bool alongX, float face, float dir, float a, float b, float y, Material mat, params Vector2[] prof)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3 P(float s, Vector2 q) => alongX ? new Vector3(s, y + q.y, face + dir * q.x) : new Vector3(face + dir * q.x, y + q.y, s);
            for (int i = 0; i + 1 < prof.Length; i++)
            {
                Vector2 p = prof[i], q = prof[i + 1], e = (q - p).normalized;
                var nn = P(0, new Vector2(e.y, -e.x)) - P(0, Vector2.zero);
                int k = v.Count;
                v.Add(P(a, p)); v.Add(P(b, p)); v.Add(P(b, q)); v.Add(P(a, q));
                for (int j = 0; j < 4; j++) n.Add(nn);
                uv.Add(new Vector2(a, p.x + p.y)); uv.Add(new Vector2(b, p.x + p.y)); uv.Add(new Vector2(b, q.x + q.y)); uv.Add(new Vector2(a, q.x + q.y));
                bool flip = Vector3.Dot(Vector3.Cross(v[k + 1] - v[k], v[k + 2] - v[k]), nn) < 0;
                t.AddRange(flip ? new[] { k, k + 2, k + 1, k, k + 3, k + 2 } : new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            Shape(name, g, Vector3.zero, mesh, mat);
        }

        static void Crown(Transform g, bool alongX, float face, float dir, float a, float b, float ceiling)
            => Profile(g, "Cornisa_Techo", alongX, face, dir, a, b, ceiling, molding, new(0, -0.1f), new(0.012f, -0.1f), new(0.014f, -0.084f), new(0.022f, -0.078f), new(0.026f, -0.062f), new(0.036f, -0.043f), new(0.052f, -0.029f), new(0.066f, -0.024f), new(0.07f, -0.014f), new(0.082f, -0.012f), new(0.082f, 0f));

        /// <summary>Media pared de tableros (boiserie) con su cornisita.</summary>
        static void Panels(Transform g, bool alongX, float face, float dir, float a, float b, Material mat, params Hole[] holes)
        {
            const float h = 0.82f;
            foreach (var (s0, s1) in Spans(a, b, 0.07f, holes))
            {
                var list = new List<(Vector3, Vector3)>();
                void B(float u0, float u1, float y0, float y1, float d)
                {
                    float c = face + dir * d / 2;
                    list.Add(alongX ? (new Vector3((u0 + u1) / 2, (y0 + y1) / 2, c), new Vector3(u1 - u0, y1 - y0, d)) : (new Vector3(c, (y0 + y1) / 2, (u0 + u1) / 2), new Vector3(d, y1 - y0, u1 - u0)));
                }
                B(s0, s1, 0.02f, h, 0.006f);
                B(s0, s1, 0.08f, 0.17f, 0.0155f);
                B(s0, s1, h - 0.09f, h, 0.0155f);
                int n = Mathf.Max(1, Mathf.RoundToInt((s1 - s0) / 0.52f));
                for (int i = 0; i <= n; i++)
                {
                    float c = Mathf.Lerp(s0 + 0.035f, s1 - 0.035f, (float)i / n);
                    B(c - 0.035f, c + 0.035f, 0.17f, h - 0.09f, 0.015f);
                }
                for (int i = 0; i < n; i++) // tablero del medio, apenas levantado
                {
                    float c0 = Mathf.Lerp(s0 + 0.035f, s1 - 0.035f, (float)i / n) + 0.065f, c1 = Mathf.Lerp(s0 + 0.035f, s1 - 0.035f, (i + 1f) / n) - 0.065f;
                    if (c1 - c0 > 0.08f) B(c0, c1, 0.2f, h - 0.12f, 0.0105f);
                }
                Shape("Boiserie", g, Vector3.zero, BoxesMesh("Boiserie", 1.1f, 1, list), mat);
                Profile(g, "Boiserie_Borde", alongX, face, dir, s0, s1, h, mat, new(0.0155f, -0.004f), new(0.024f, 0.006f), new(0.03f, 0.012f), new(0.03f, 0.026f), new(0.024f, 0.032f), new(0, 0.034f));
            }
        }

        /// <summary>Enchufe argentino (dos patas en V y la tierra).</summary>
        static void Socket(Transform g, bool alongX, float face, float dir, float s, float y)
        {
            var t = Group("Enchufe", g);
            t.position = alongX ? new Vector3(s, y, face) : new Vector3(face, y, s);
            t.rotation = Quaternion.Euler(0, alongX ? (dir > 0 ? 0 : 180) : (dir > 0 ? 90 : 270), 0);
            Shape("Tapa", t, new Vector3(0, 0, 0.004f), Formas.Rounded(new Vector3(0.072f, 0.112f, 0.009f), 0.003f), bone);
            foreach (float oy in new[] { 0.021f, -0.021f })
            {
                Shape("Toma", t, new Vector3(0, oy, 0.0088f), Formas.Rounded(new Vector3(0.036f, 0.036f, 0.002f), 0.0008f), m.White);
                foreach (float sx in new[] { -1f, 1f }) Box("Pata", t, new Vector3(sx * 0.0075f, oy + 0.004f, 0.0098f), new Vector3(0.0022f, 0.009f, 0.0006f), m.Black, false).transform.localRotation = Quaternion.Euler(0, 0, sx * 30f);
                Box("Tierra", t, new Vector3(0, oy - 0.009f, 0.0098f), new Vector3(0.0022f, 0.009f, 0.0006f), m.Black, false);
            }
        }

        // ---------- Papeles y alfombras ----------

        static Material Paper(string tex, float smooth = 0.2f)
        {
            var mat = Mats.Make("Papel_" + tex, Color.white, smooth);
            mat.SetTexture("_BaseMap", OwnTex(tex));
            return mat;
        }

        /// <summary>Lámina pegada. Mira hacia +Z con yaw 0; "curl" despega un poco las puntas de abajo.</summary>
        static GameObject Print(Transform g, string tex, Vector3 pos, Vector3 euler, float w, float h, float curl = 0f)
        {
            const int N = 8;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    float a = (float)i / N, b = (float)j / N, cx = Mathf.Abs(a * 2 - 1), corner = Mathf.Pow(cx, 4) * Mathf.Pow(1 - b, 3);
                    v.Add(new Vector3((0.5f - a) * w, (b - 0.5f) * h, corner * curl + Mathf.Sin(a * 9f + b * 5f) * curl * 0.05f));
                    uv.Add(new Vector2(a, b));
                    if (i < N && j < N) { int k = j * (N + 1) + i; t.AddRange(new[] { k, k + N + 1, k + 1, k + 1, k + N + 1, k + N + 2 }); }
                }
            var mesh = new Mesh { name = "Lamina" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            if (mesh.normals[0].z < 0) { t.Reverse(); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); }
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            var go = Shape("Lamina_" + tex, g, Vector3.zero, mesh, Paper(tex));
            go.transform.position = pos; go.transform.rotation = Quaternion.Euler(euler);
            return go;
        }

        static void Framed(Transform g, string tex, Vector3 pos, float yaw, float w, float h, Material frame, float fw = 0.04f)
        {
            var f = Placed("Cuadro_" + tex, g, pos, yaw);
            Print(f, tex, pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, 0.006f), new Vector3(0, yaw, 0), w, h);
            foreach (float s in new[] { -1f, 1f })
            {
                Shape("Marco", f, new Vector3(s * (w + fw) / 2 * 0.98f, 0, 0.01f), Formas.Rounded(new Vector3(fw, h + fw * 1.9f, 0.022f), 0.006f, 1.1f), frame);
                Shape("Marco", f, new Vector3(0, s * (h + fw) / 2 * 0.98f, 0.01f), Formas.Rounded(new Vector3(w + fw * 1.9f, fw, 0.022f), 0.006f, 1.1f), frame);
            }
        }

        static void FlatRug(Transform g, string tex, float x0, float x1, float z0, float z1, float y)
        {
            var mat = Mats.Make("Tapiz_" + tex, Color.white, 0.1f);
            ModelosReales.Dress(mat, "Carpet015", Color.white, 0.8f, 0.7f);
            mat.SetTexture("_BaseMap", OwnTex(tex));
            // El relieve de la lana se repite chiquito sobre el dibujo entero
            mat.SetTexture("_DetailNormalMap", null);
            mat.SetTextureScale("_BaseMap", Vector2.one);
            Block("Alfombra_Canto", g, new Vector3(x0, y, z0), new Vector3(x1, y + 0.006f, z1), m.Backpack, false);
            var v = new[] { new Vector3(x0, y + 0.0065f, z0), new Vector3(x1, y + 0.0065f, z0), new Vector3(x1, y + 0.0065f, z1), new Vector3(x0, y + 0.0065f, z1) };
            var mesh = new Mesh { name = "Tapiz" };
            mesh.vertices = v;
            mesh.uv = x1 - x0 <= z1 - z0 ? new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) } : new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            Shape("Tapiz_" + tex, g, Vector3.zero, mesh, mat);
        }

        /// <summary>Camino (alfombra larga) que sigue una línea: sirve para el pasillo y para trepar los escalones.</summary>
        static void RunnerAlong(Transform g, string name, float width, Vector3 side, List<Vector3> path)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            float s = 0;
            for (int i = 0; i + 1 < path.Count; i++)
            {
                float len = (path[i + 1] - path[i]).magnitude, k = width * 1.6f;
                int n = v.Count;
                foreach (var (p, d) in new[] { (path[i], s), (path[i + 1], s + len) })
                    foreach (float e in new[] { -0.5f, 0.5f }) { v.Add(p + side * e * width); uv.Add(new Vector2(e + 0.5f, d / k)); }
                var nn = Vector3.Cross(v[n + 2] - v[n], v[n + 1] - v[n]);
                t.AddRange(nn.y + nn.z * 0.5f > 0 ? new[] { n, n + 2, n + 1, n + 1, n + 2, n + 3 } : new[] { n, n + 1, n + 2, n + 1, n + 3, n + 2 });
                s += len;
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            Shape(name, g, Vector3.zero, mesh, runner);
        }

        // ---------- Paredes, molduras y enchufes de toda la casa ----------

        static void BuildFinishes()
        {
            var g = Group("Terminaciones");
            const float w = T / 2, e = 5f - w, o = 5f + w;
            Hole H(float a, float b, float y0, float y1, float basey = 0) => new Hole(a, b, basey + y0, basey + y1);

            // Cocina: azulejo hasta 1,52 m y pintura verde agua arriba
            void Kitchen(bool ax, float f, float d, float a, float b, params Hole[] h)
            {
                Cover(g, ax, f, d, a, b, 0, 1.5f, tileSplash, h);
                Cover(g, ax, f, d, a, b, 1.5f, CH, paintKitchen, h);
                foreach (var (s0, s1) in Spans(a, b, 0.07f, h)) { if (!ax && f < 1f) { Guard(ax, f, d, s0, 1.94f); Guard(ax, f, d, 3.46f, s1); } else Guard(ax, f, d, s0, s1); }
                Crown(g, ax, f, d, a, b, CH);
            }
            void Guard(bool ax, float f, float d, float s0, float s1) => Profile(g, "Guarda", ax, f, d, s0, s1, 1.5f, granite, new(0.002f, -0.02f), new(0.01f, -0.016f), new(0.012f, 0f), new(0.01f, 0.016f), new(0.002f, 0.02f));
            Kitchen(true, 0, 1, 0, e);
            Kitchen(false, 0, 1, 0, e, H(2.0f, 3.4f, 1f, 2.1f));
            Kitchen(true, e, -1, 0, e, H(1f, 2.2f, 0, 2.1f));
            Kitchen(false, e, -1, 0, e, H(3.6f, 4.7f, 0, 2.1f));

            // Comedor: empapelado verde con boiserie pintada; living: rayas con boiserie de madera
            void Room(Material paper, Material panel, bool ax, float f, float d, float a, float b, params Hole[] h)
            {
                Cover(g, ax, f, d, a, b, 0.8f, CH, paper, h);
                Panels(g, ax, f, d, a, b, panel, h);
                Crown(g, ax, f, d, a, b, CH);
            }
            Room(paperDining, panelWhite, true, 0, 1, o, 10, H(6.8f, 8.4f, 0.9f, 2.1f));
            Room(paperDining, panelWhite, false, 10, -1, 0, e, H(1.5f, 3.3f, 0.9f, 2.1f));
            Room(paperDining, panelWhite, true, e, -1, o, 10, H(8f, 9.6f, 0, 2.2f));
            Room(paperDining, panelWhite, false, o, 1, 0, e, H(3.6f, 4.7f, 0, 2.1f));
            Block("Piso_Comedor", g, new Vector3(o, 0, 0), new Vector3(10, 0.004f, e), parquet, false);
            Block("Umbral", g, new Vector3(5 - w, 0, 3.6f), new Vector3(o, 0.006f, 4.7f), m.DarkWood, false);
            Block("Umbral", g, new Vector3(8f, 0, 5 - w), new Vector3(9.6f, 0.006f, o), m.DarkWood, false);
            Block("Umbral", g, new Vector3(1f, 0, 5 - w), new Vector3(2.2f, 0.006f, o), m.DarkWood, false);

            const float sw = 6 - T, se = 7.2f + T;
            Room(paperLiving, panelWood, true, o, 1, 0, sw, H(1f, 2.2f, 0, 2.1f));
            Room(paperLiving, panelWood, true, o, 1, se, 10, H(8f, 9.6f, 0, 2.2f));
            Room(paperLiving, panelWood, false, 0, 1, o, 11);
            Room(paperLiving, panelWood, true, 11, -1, 0, 10, H(2f, 3.6f, 0.9f, 2.1f), H(7f, 8f, 0, 2.1f));
            Room(paperLiving, panelWood, false, 10, -1, o, 11);
            Room(paperLiving, panelWood, false, sw, -1, o, 9);
            Room(paperLiving, panelWood, false, se, 1, o, 9);

            // Pasillo de arriba: pintura en dos tonos, como las casas de antes
            void Hall(bool ax, float f, float d, float a, float b, params Hole[] h)
            {
                Cover(g, ax, f, d, a, b, UP, UP + 1.18f, paintHallLow, h);
                Cover(g, ax, f, d, a, b, UP + 1.18f, UP + CH, paintHallHigh, h);
                foreach (var (s0, s1) in Spans(a, b, 0.07f, h.Length == 0 ? h : System.Array.ConvertAll(h, q => new Hole(q.a, q.b, q.bottom - UP, q.top))))
                    Profile(g, "Guarda_Pasillo", ax, f, d, s0, s1, UP + 1.18f, m.DarkWood, new(0.002f, -0.022f), new(0.012f, -0.018f), new(0.016f, 0f), new(0.012f, 0.018f), new(0.002f, 0.022f));
                foreach (var (s0, s1) in Spans(a, b, 0, h.Length == 1 ? new[] { new Hole(6f, 7.2f, 0, 100) } : new Hole[0], true)) Crown(g, ax, f, d, s0, s1, UP + CH);
            }
            Hall(true, 4 + w, 1, 0, 10, H(2.35f, 3.2f, 0, 2.05f, UP), H(4.2f, 5f, 0, 2.05f, UP), H(9f, 9.8f, 0, 2.05f, UP));
            Hall(true, 5.4f, -1, 0, 10, H(6f, 7.2f, 0, CH, UP));
            Hall(false, 0, 1, 4 + w, 5.4f);
            Hall(false, 10, -1, 4 + w, 5.4f);

            // Piezas
            void Plain(Material mat, bool ax, float f, float d, float a, float b, params Hole[] h) { Cover(g, ax, f, d, a, b, UP, UP + CH, mat, h); Crown(g, ax, f, d, a, b, UP + CH); }
            const float le = 3.6f - w, zn = 4f - w, mw = 5.6f + w, su = 8.2f - w, sn = 1.8f + w;
            Plain(paintLuis, true, 0, 1, 0, le);
            Plain(paintLuis, false, 0, 1, 0, zn, H(1.8f, 3f, 0.9f, 2.1f, UP));
            Plain(paintLuis, false, le, -1, 0, zn);
            Plain(paintLuis, true, zn, -1, 0, le, H(2.35f, 3.2f, 0, 2.05f, UP));
            Plain(paperMom, false, mw, 1, 0, zn);
            Plain(paperMom, true, 0, 1, mw, su, H(6.6f, 8f, 0.9f, 2.1f, UP));
            Plain(paperMom, false, su, -1, 0, sn);
            Plain(paperMom, true, sn, 1, su, 10, H(8.4f, 9.2f, 0, 2.05f, UP));
            Plain(paperMom, false, 10, -1, sn, zn);
            Plain(paperMom, true, zn, -1, mw, 10, H(9f, 9.8f, 0, 2.05f, UP));

            // Florones de yeso en el techo de abajo
            foreach (var (x, z, r) in new[] { (7.5f, 2.5f, 0.34f), (4f, 9.5f, 0.36f) })
                Shape("Floron", g, new Vector3(x, CH, z), Formas.Lathe(new(0.001f, -0.03f), new(r * 0.2f, -0.032f), new(r * 0.3f, -0.02f), new(r * 0.55f, -0.024f), new(r * 0.62f, -0.012f), new(r * 0.85f, -0.018f), new(r * 0.95f, -0.01f), new(r, 0f)), molding);

            foreach (var (ax, f, d, s, y) in new[] { (true, o, 1f, 0.45f, 0.3f), (false, 0f, 1f, 9.35f, 0.3f), (false, 10f, -1f, 9.1f, 0.3f), (true, 11f, -1f, 4.2f, 0.3f), (true, e, -1f, 7.6f, 0.3f), (false, o, 1f, 3.2f, 0.3f), (true, 0f, 1f, 2.1f, 1.2f), (true, 0f, 1f, 4.4f, 1.2f), (false, e, -1f, 2.9f, 1.12f),
                (true, 0f, 1f, 2.1f, UP + 0.3f), (false, le, -1f, 2.2f, UP + 0.3f), (false, mw, 1f, 0.85f, UP + 0.3f), (true, zn, -1f, 7.0f, UP + 0.3f), (true, 4 + w, 1f, 8.3f, UP + 0.3f) })
                Socket(g, ax, f + d * (ax || f != 0 || y < 1 ? 0.0155f * (y < 1 ? 1 : 0.2f) : 0.002f), d, s, y);
        }

        // ---------- Cocina ----------

        static void DetailKitchen(Transform g)
        {
            // Campana sobre la cocina, con su caño
            Shape("Campana", g, new Vector3(1.72f, 1.62f, 0.25f), Formas.Rounded(new Vector3(0.54f, 0.1f, 0.48f), 0.012f), bone);
            Shape("Campana_Cuerpo", g, new Vector3(1.72f, 1.76f, 0.17f), Formas.Rounded(new Vector3(0.42f, 0.2f, 0.32f), 0.02f), bone);
            Shape("Campana_Cano", g, new Vector3(1.72f, 0, 0.16f), Formas.Lathe(new(0.075f, 1.82f), new(0.075f, 2.2f), new(0.079f, 2.205f), new(0.079f, 2.22f), new(0.075f, 2.225f), new(0.075f, 2.7f)), chrome);
            foreach (float bx in new[] { -0.06f, 0f, 0.06f }) Shape("Campana_Boton", g, new Vector3(1.72f + bx, 1.62f, 0.492f), Formas.Rounded(new Vector3(0.026f, 0.018f, 0.008f), 0.003f), m.Black);

            // Calefón, con el piloto prendido
            var heater = Placed("Calefon", g, new Vector3(1.12f, 1.36f, 0.002f), 0);
            Shape("Cuerpo", heater, new Vector3(0, 0.31f, 0.11f), Formas.Rounded(new Vector3(0.34f, 0.62f, 0.22f), 0.03f, 1f, 5), bone);
            Shape("Ventanita", heater, new Vector3(0, 0.13f, 0.2205f), Formas.Rounded(new Vector3(0.07f, 0.035f, 0.004f), 0.0015f), m.Black);
            Shape("Piloto", heater, new Vector3(0.008f, 0.125f, 0.2232f), Formas.Rounded(new Vector3(0.012f, 0.014f, 0.0016f), 0.0007f), gas);
            foreach (float kx in new[] { -0.07f, 0.07f }) Shape("Perilla", heater, new Vector3(kx, 0.055f, 0.22f), Cup(new(0.001f, 0.022f), new(0.017f, 0.02f), new(0.022f, 0.004f), new(0.022f, 0f), new(0.001f, 0f)), m.Black, new Vector3(90, 0, 0));
            Shape("Tiraje", heater, new Vector3(0, 0, 0.11f), Formas.Lathe(new(0.052f, 0.6f), new(0.052f, 0.78f), new(0.056f, 0.785f), new(0.056f, 0.8f), new(0.052f, 0.805f), new(0.052f, 1.34f)), chrome);
            foreach (var (px, mat) in new[] { (-0.09f, chrome), (0f, brass), (0.09f, chrome) })
                Shape("Cano", heater, new Vector3(px, 0, 0.05f), Formas.Tube(0.008f, new(0, 0.02f, 0), new(0, -0.05f, 0), new(0, -0.14f, -0.01f), new(0, -0.2f, -0.045f)), mat);

            // Lavarropas debajo del estante de los bowls
            var wash = Placed("Lavarropas", g, new Vector3(4.63f, 0, 1.75f), 270);
            Shape("Cuerpo", wash, new Vector3(0, 0.425f, 0), Formas.Rounded(new Vector3(0.6f, 0.83f, 0.56f), 0.018f, 1f, 4), bone);
            Shape("Panel", wash, new Vector3(0, 0.765f, 0.282f), Formas.Rounded(new Vector3(0.56f, 0.1f, 0.012f), 0.004f), m.White);
            Shape("Cajon_Jabon", wash, new Vector3(-0.19f, 0.765f, 0.289f), Formas.Rounded(new Vector3(0.15f, 0.075f, 0.008f), 0.003f), bone);
            Shape("Perilla", wash, new Vector3(0.18f, 0.765f, 0.287f), Cup(new(0.001f, 0.026f), new(0.026f, 0.024f), new(0.031f, 0.004f), new(0.031f, 0f), new(0.001f, 0f)), chrome, new Vector3(90, 0, 0));
            for (int i = 0; i < 3; i++) Shape("Boton", wash, new Vector3(0.02f + i * 0.035f, 0.765f, 0.29f), Formas.Rounded(new Vector3(0.02f, 0.014f, 0.006f), 0.002f), i == 0 ? m.Led : m.Plastic);
            Shape("Aro", wash, new Vector3(0, 0.4f, 0.28f), Formas.Lathe(new(0.15f, 0.004f), new(0.155f, 0.026f), new(0.175f, 0.034f), new(0.195f, 0.024f), new(0.2f, 0f)), chrome, new Vector3(90, 0, 0));
            Shape("Vidrio_Puerta", wash, new Vector3(0, 0.4f, 0.28f), Formas.Lathe(new(0.001f, 0.03f), new(0.08f, 0.026f), new(0.13f, 0.014f), new(0.156f, 0.004f)), m.Tv, new Vector3(90, 0, 0));
            Solid(wash, new Vector3(0, 0.425f, 0), new Vector3(0.6f, 0.85f, 0.58f));
            ModelosReales.Place("multi_cleaner_bottle", "1k", wash, new Vector3(0.2f, 0.842f, -0.1f), 160, Vector3.one * 0.9f);
            Shape("Jabon_Polvo", wash, new Vector3(-0.16f, 0.94f, -0.1f), Formas.Rounded(new Vector3(0.15f, 0.2f, 0.07f), 0.004f), m.Curtain, new Vector3(0, 10, 0));

            // Escoba y palita en el rincón
            var broom = ModelosReales.Place("wooden_broom", "1k", g, new Vector3(4.84f, 0.12f, 1.05f), 0, Vector3.one * 0.95f);
            broom.transform.localRotation = Quaternion.Euler(0, 90, 3.5f);
            ModelosReales.Place("dustpan", "1k", g, new Vector3(4.72f, 0, 0.86f), 250, Vector3.one);

            // Aparador con la radio, vinos y la jarra
            ModelosReales.Place("painted_wooden_cabinet", "1k", g, new Vector3(3.75f, 0, 4.66f), 180, new Vector3(0.92f, 0.76f, 0.82f));
            Solid(g, new Vector3(3.75f, 0.45f, 4.66f), new Vector3(1.1f, 0.9f, 0.52f));
            float top = 0.896f;
            ModelosReales.Place("boombox", "1k", g, new Vector3(3.95f, top, 4.72f), 188, Vector3.one * 0.72f);
            ModelosReales.Place("jug_01", "1k", g, new Vector3(3.42f, top, 4.66f), 130, Vector3.one);
            var radio = Group("Radio", g);
            radio.position = new Vector3(3.95f, top + 0.17f, 4.72f);
            var rc = radio.gameObject.AddComponent<BoxCollider>();
            rc.isTrigger = true; rc.size = new Vector3(0.52f, 0.34f, 0.2f);
            var dial = radio.gameObject.AddComponent<SoundProp>();
            dial.prompt = "Prender la radio"; dial.clip = "estatica"; dial.volume = 0.3f; dial.wait = 5f; dial.needsPower = true;
            dial.comment = "Pura estática. A esta hora no hay nada.";
            Bottles(g, new Vector3(3.6f, top, 4.82f), "bordeaux");
            Bottles(g, new Vector3(3.28f, top, 4.82f), "alsace");

            // Alacenita colgada con latas, yerba y especias
            var shelf = ModelosReales.Place("painted_wooden_shelves", "1k", g, new Vector3(2.8f, 1.12f, 4.936f), 180, new Vector3(0.95f, 0.85f, 0.6f));
            Solid(g, new Vector3(2.8f, 1.6f, 4.83f), new Vector3(0.5f, 0.96f, 0.22f));
            var ys = ModelosReales.Shelves(shelf, new Vector3(2.8f, 0, 4.86f));
            Debug.Log("[Batch] Alacenita: " + string.Join(" ", ys.ConvertAll(y => y.ToString("F2"))));
            for (int i = 0; i < ys.Count && i < 4; i++)
            {
                if (ys[i] > 2f) continue;
                var food = ModelosReales.Place("long_life_food", "1k", g, new Vector3(2.8f, ys[i], 4.87f), 180, Vector3.one * 0.78f);
                ModelosReales.Remove(food, n => i % 2 == 0 ? n.Contains("milk") || n.Contains("beans") : n.Contains("milk") || n.Contains("sardines"));
            }

            // Mesa con mantel: el termo, el mate y las medialunas
            Shape("Mantel", g, new Vector3(0.36f, 0, 2.7f), Formas.Blanket(0.345f, -0.56f, 0.56f, 0.758f, 0.2f, 0.45f), gingham);
            ModelosReales.Place("modified_thermos", "1k", g, new Vector3(0.22f, 0.764f, 3.08f), 35, Vector3.one);
            Mate(g, new Vector3(0.43f, 0.764f, 3.06f));
            Shape("Plato_Facturas", g, new Vector3(0.36f, 0.764f, 2.36f), PlateMesh(), loza).transform.localScale = Vector3.one * 0.85f;
            foreach (var (cx, cz, yaw, up) in new[] { (0.33f, 2.33f, 20f, 0.012f), (0.4f, 2.39f, 75f, 0.012f), (0.36f, 2.37f, 130f, 0.05f) })
                ModelosReales.Place("croissant", "1k", g, new Vector3(cx, 0.764f + up, cz), yaw, Vector3.one * 0.62f);

            // Almanaque, dibujo y lista en la heladera
            Print(g, "Almanaque", new Vector3(5f - T / 2 - 0.006f, 1.95f, 3.06f), new Vector3(0, 270, 0), 0.3f, 0.43f, 0.02f);
            Print(fridgeDoor, "Dibujo_Abuelo", new Vector3(0.42f + 0.3495f, 1.12f, 4.53f), new Vector3(0, 90, -2f), 0.3f, 0.213f, 0.012f);
            Print(g, "Lista_Super", new Vector3(0.42f + 0.3495f, 1.63f, 4.56f), new Vector3(0, 90, 3f), 0.12f, 0.168f, 0.01f);
            foreach (var (iy, iz, mat) in new[] { (1.215f, 4.53f, m.Orange), (1.705f, 4.56f, m.Curtain) })
                Sphere("Iman", g, new Vector3(0.42f + 0.352f, iy, iz), new Vector3(0.01f, 0.022f, 0.022f), mat).transform.SetParent(iy < 1.3f ? fridgeDoor : g, true);
        }

        static void Bottles(Transform g, Vector3 pos, string kind)
        {
            var b = ModelosReales.Place("wine_bottles_01", "1k", g, pos, 0, Vector3.one);
            ModelosReales.Remove(b, n => !n.EndsWith(kind));
            foreach (var r in b.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, x => x.name.Contains("glass") || x.name.Contains("wine_") && !x.name.Contains("bottles_01_label") && !x.name.Contains("seal") ? MakeMat("Botella_Oscura", new Color(0.03f, 0.05f, 0.025f), 0.92f) : x);
                var c = r.bounds.center;
                b.transform.position += new Vector3(pos.x - c.x, 0, pos.z - c.z);
            }
        }

        static void Mate(Transform g, Vector3 pos)
        {
            var t = Group("Mate", g);
            t.position = pos;
            Shape("Calabaza", t, Vector3.zero, Cup(new(0.001f, 0.012f), new(0.026f, 0.014f), new(0.037f, 0.04f), new(0.034f, 0.07f), new(0.03f, 0.085f), new(0.033f, 0.087f), new(0.037f, 0.07f), new(0.041f, 0.04f), new(0.03f, 0.006f), new(0.02f, 0f), new(0.001f, 0f)), leather);
            Shape("Virola", t, Vector3.zero, Formas.Lathe(new(0.03f, 0.086f), new(0.033f, 0.089f), new(0.036f, 0.086f), new(0.036f, 0.076f)), chrome);
            Cyl("Yerba", t, new Vector3(0, 0.076f, 0), 0.062f, 0.006f, MakeMat("Yerba", new Color(0.16f, 0.2f, 0.07f), 0.05f));
            Shape("Bombilla", t, Vector3.zero, Formas.Tube(0.0032f, new(0.01f, 0.03f, 0), new(-0.004f, 0.085f, 0.004f), new(-0.022f, 0.135f, 0.008f), new(-0.04f, 0.15f, 0.012f), new(-0.055f, 0.153f, 0.015f)), chrome);
        }

        // ---------- Comedor ----------

        static void DetailDining(Transform d)
        {
            FlatRug(d, "Alfombra_Comedor", 6.35f, 8.75f, 0.75f, 4.3f, 0.004f);
            // Consola de la abuela contra la pared del living
            ModelosReales.Place("ClassicConsole_01", "1k", d, new Vector3(6.55f, 0, 4.72f), 180, new Vector3(0.82f, 0.9f, 0.66f));
            Solid(d, new Vector3(6.55f, 0.43f, 4.75f), new Vector3(1.26f, 0.86f, 0.36f));
            const float y = 0.855f;
            ModelosReales.Place("antique_ceramic_vase_01", "1k", d, new Vector3(6.98f, y, 4.76f), 30, Vector3.one * 0.85f);
            ModelosReales.Place("horse_statue_01", "1k", d, new Vector3(6.14f, y, 4.76f), 200, Vector3.one);
            CandleHolder(d, new Vector3(6.42f, y, 4.78f), 1); CandleHolder(d, new Vector3(6.7f, y, 4.78f), 1);
            ModelosReales.Place("carved_wooden_plate", "1k", d, new Vector3(6.56f, y + 0.002f, 4.68f), 0, Vector3.one * 0.8f);
            Framed(d, "Cuadro_Flores", new Vector3(6.55f, 1.68f, 5f - T / 2 - 0.003f), 180, 0.54f, 0.72f, brass, 0.055f);
        }

        static void CandleHolder(Transform g, Vector3 pos, int kind)
        {
            var c = ModelosReales.Place("brass_candleholders", "1k", g, pos, 0, Vector3.one);
            ModelosReales.Remove(c, n => !n.EndsWith("0" + kind));
            foreach (var r in c.GetComponentsInChildren<Renderer>())
            {
                var q = r.bounds.center;
                c.transform.position += new Vector3(pos.x - q.x, 0, pos.z - q.z);
                NoFlame(r);
            }
        }

        /// <summary>Saca la llama de las velas: están apagadas.</summary>
        static void NoFlame(Renderer r)
        {
            var f = r.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(f.sharedMesh);
            for (int i = 0; i < r.sharedMaterials.Length; i++)
                if (r.sharedMaterials[i] != null && r.sharedMaterials[i].name.Contains("flame")) mesh.SetTriangles(new int[0], i);
            f.sharedMesh = mesh;
        }

        // ---------- Living ----------

        /// <summary>Devuelve la pantalla del velador, que se prende con la llave del living.</summary>
        static Renderer DetailLiving(Transform lv)
        {
            FlatRug(lv, "Alfombra_Living", 0.62f, 2.82f, 6.35f, 9.65f, 0f);

            // Hogar de ladrillo contra la escalera
            const float fx = 5.46f, bx = 6f - T, z0 = 7.35f, z1 = 8.85f, o0 = 7.78f, o1 = 8.42f;
            Block("Hogar", lv, new Vector3(fx, 0, z0), new Vector3(bx, 0.74f, o0), brick);
            Block("Hogar", lv, new Vector3(fx, 0, o1), new Vector3(bx, 0.74f, z1), brick);
            Block("Hogar", lv, new Vector3(fx, 0.74f, z0), new Vector3(bx, 1.22f, z1), brick);
            Block("Hogar_Chimenea", lv, new Vector3(fx + 0.06f, 1.22f, z0 + 0.12f), new Vector3(bx, CH, z1 - 0.12f), brick);
            var soot = MakeMat("Hollin", new Color(0.025f, 0.022f, 0.02f), 0.05f);
            Block("Hogar_Fondo", lv, new Vector3(bx - 0.04f, 0.04f, o0), new Vector3(bx, 0.74f, o1), soot);
            foreach (float z in new[] { o0, o1 - 0.004f }) Block("Hogar_Lado", lv, new Vector3(fx + 0.05f, 0.04f, z), new Vector3(bx, 0.74f, z + 0.004f), soot, false);
            Block("Hogar_Arriba", lv, new Vector3(fx + 0.05f, 0.734f, o0), new Vector3(bx, 0.74f, o1), soot, false);
            Block("Hogar_Piso", lv, new Vector3(fx - 0.22f, 0, z0 - 0.06f), new Vector3(bx, 0.045f, z1 + 0.06f), granite);
            Shape("Repisa_Hogar", lv, new Vector3((fx + bx) / 2 - 0.05f, 1.255f, (z0 + z1) / 2), Formas.Rounded(new Vector3(bx - fx + 0.1f, 0.07f, z1 - z0 + 0.16f), 0.012f, 1.1f), m.DarkWood);
            Solid(lv, new Vector3((fx + bx) / 2 - 0.05f, 1.255f, (z0 + z1) / 2), new Vector3(bx - fx + 0.1f, 0.07f, z1 - z0 + 0.16f));
            // Leña y parrilla
            foreach (var (lx, ly, lz, yaw, dia) in new[] { (5.66f, 0.13f, 8.1f, 4f, 0.09f), (5.74f, 0.125f, 8.08f, -6f, 0.08f), (5.7f, 0.205f, 8.1f, 14f, 0.085f) })
                Cyl("Leno", lv, new Vector3(lx, ly, lz), dia, 0.42f, m.Bark).transform.rotation = Quaternion.Euler(90, yaw, 0);
            for (int i = 0; i < 5; i++) Shape("Parrilla", lv, new Vector3(5.7f, 0, 7.9f + i * 0.1f), Formas.Tube(0.006f, new(-0.13f, 0.045f, 0), new(-0.13f, 0.08f, 0), new(0, 0.08f, 0), new(0.11f, 0.08f, 0), new(0.11f, 0.045f, 0)), rubber);
            Shape("Ceniza", lv, new Vector3(5.7f, 0.05f, 8.1f), Formas.Heap(1f), soot).transform.localScale = new Vector3(0.3f, 0.05f, 0.45f);
            // Atizador y palita
            var tools = Group("Herramientas_Hogar", lv);
            tools.position = new Vector3(5.36f, 0.045f, 7.42f);
            Shape("Pie", tools, Vector3.zero, Formas.Lathe(new(0.001f, 0.012f), new(0.06f, 0.01f), new(0.065f, 0f), new(0.001f, 0f)), rubber);
            Shape("Palo", tools, Vector3.zero, Formas.Tube(0.006f, new(0, 0, 0), new(0, 0.3f, 0), new(0, 0.62f, 0)), brass);
            foreach (float a in new[] { -1f, 1f }) Shape("Hierro", tools, Vector3.zero, Formas.Tube(0.0045f, new(0.01f, 0.6f, a * 0.04f), new(0.01f, 0.3f, a * 0.042f), new(0.01f, 0.06f, a * 0.044f), new(0.03f, 0.05f, a * 0.044f)), rubber);
            Solid(lv, new Vector3(5.36f, 0.3f, 7.42f), new Vector3(0.14f, 0.6f, 0.14f));
            // Arriba de la repisa
            var clock = ModelosReales.Place("mantel_clock_01", "1k", lv, new Vector3(5.6f, 1.291f, 8.1f), 270, Vector3.one * 1.05f);
            ModelosReales.Swap(clock, "mantel_clock_01_glass", ModelosReales.Glass());
            CandleHolder(lv, new Vector3(5.6f, 1.291f, 7.52f), 2);
            CandleHolder(lv, new Vector3(5.6f, 1.291f, 8.74f), 1);
            Standing(lv, 2, new Vector3(5.6f, 1.291f, 8.46f), 262, 0.8f);
            ModelosReales.Place("fancy_picture_frame_02", "1k", lv, new Vector3(fx + 0.058f, 1.98f, 8.1f), 270, Vector3.one);

            // Reloj de pie: da la hora de verdad
            var gf = ModelosReales.Place("vintage_grandfather_clock_01", "1k", lv, new Vector3(7.2f + T + 0.2f, 0, 7.35f), 90, Vector3.one);
            gf.name = "Reloj_De_Pie";
            ModelosReales.Swap(gf, "vintage_grandfather_clock_01_glass", ModelosReales.Glass());
            Solid(lv, new Vector3(7.2f + T + 0.2f, 1.1f, 7.35f), new Vector3(0.42f, 2.2f, 0.62f));
            var hands = gf.AddComponent<WallClock>();
            hands.center = new Vector3(0, 1.732f, 0);
            var tick = gf.AddComponent<LoopSound>();
            tick.clipName = "reloj"; tick.volume = 0.35f; tick.minDistance = 0.8f;
            foreach (var r in gf.GetComponentsInChildren<Renderer>())
            {
                // El eje de las agujas está en el centro de la esfera; el modelo trae la aguja sola
                bool hour = r.name.EndsWith("HourHand"), min = r.name.EndsWith("MinuteHand");
                if (!hour && !min) continue;
                var c = gf.transform.InverseTransformPoint(r.bounds.center) - gf.transform.InverseTransformPoint(r.transform.position);
                float a = Mathf.Atan2(-c.x, c.y) * Mathf.Rad2Deg;
                Debug.Log("[Batch] Aguja " + r.name + " eje " + gf.transform.InverseTransformPoint(r.transform.position).ToString("F3") + " centro " + gf.transform.InverseTransformPoint(r.bounds.center).ToString("F3"));
                if (hour) (hands.hourHand, hands.hourStart) = (r.transform, a); else (hands.minuteHand, hands.minuteStart) = (r.transform, a);
            }

            // Mecedora de la abuela al lado de la ventana
            var rock = ModelosReales.Place("Rockingchair_01", "1k", lv, new Vector3(4.55f, -0.1f, 10.3f), 205, Vector3.one);
            rock.name = "Mecedora";
            Solid(lv, new Vector3(4.55f, 0.45f, 10.3f), new Vector3(0.56f, 0.9f, 0.7f));

            // Ventilador de techo
            var fan = ModelosReales.Place("ceiling_fan", "1k", lv, new Vector3(2f, CH, 7.4f), 0, Vector3.one * 0.9f);
            foreach (var r in fan.GetComponentsInChildren<Renderer>())
                if (r.name.EndsWith("_blades")) r.gameObject.AddComponent<Spinner>().degreesPerSecond = 70f;

            ChristmasTree(lv, new Vector3(0.62f, 0, 10.35f));

            // Térmica de la casa y router
            var box = ModelosReales.Place("power_box_01", "1k", lv, new Vector3(5.35f, 1.65f, 10.955f), 180, Vector3.one * 0.75f);
            ModelosReales.Remove(box, n => n.EndsWith("_door"));
            var router = Placed("Router", lv, new Vector3(0.2f, 0.575f, 7.42f), 80);
            Shape("Caja", router, new Vector3(0, 0.016f, 0), Formas.Rounded(new Vector3(0.2f, 0.032f, 0.13f), 0.01f), m.Black);
            foreach (float ax in new[] { -0.08f, 0.08f }) Shape("Antena", router, new Vector3(ax, 0.02f, -0.055f), Formas.Tube(0.0045f, new(0, 0, 0), new(0, 0.08f, -0.004f), new(ax * 0.15f, 0.17f, -0.01f)), m.Black);
            var leds = new List<Renderer>();
            for (int i = 0; i < 4; i++) leds.Add(Shape("Led", router, new Vector3(-0.045f + i * 0.02f, 0.022f, 0.0645f), Formas.Rounded(new Vector3(0.006f, 0.003f, 0.002f), 0.0008f), m.Led).GetComponent<Renderer>());
            var bl = router.gameObject.AddComponent<BlinkingLeds>();
            bl.leds = leds.ToArray();

            ModelosReales.Place("potted_plant_02", "1k", lv, new Vector3(5.5f, 0, 5.42f), 20, Vector3.one * 0.95f);
            Solid(lv, new Vector3(5.5f, 0.3f, 5.42f), new Vector3(0.46f, 0.6f, 0.46f));
            var boots = ModelosReales.Place("rubber_boots", "1k", lv, new Vector3(9.15f + 0.3f, 0.002f, 10.82f), 180, Vector3.one);
            ModelosReales.Remove(boots, n => n.Contains("dirt"));
            return TableLamp(lv, new Vector3(9.72f, 0.818f, 7.95f), 1.1f, true);
        }

        /// <summary>Arbolito de Navidad (la noche es un 14 de diciembre) con sus luces.</summary>
        static void ChristmasTree(Transform lv, Vector3 pos)
        {
            var t = Group("Arbolito", lv);
            t.position = pos;
            var green = MakeMat("Arbolito_Verde", new Color(0.05f, 0.13f, 0.06f), 0.2f);
            green.SetFloat("_Cull", 0f);
            var rnd = new System.Random(12);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            const float h = 1.75f, baseY = 0.28f;
            float Radius(float y) { float k = (y - baseY) / (h - baseY); return Mathf.Lerp(0.5f, 0.02f, k) * (0.86f + 0.14f * Mathf.Sin(k * 40f)); }
            // Ramitas con agujas: tiras finitas a los dos lados de cada rama
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            for (int i = 0; i < 620; i++)
            {
                float y = baseY + (h - baseY) * Mathf.Pow(R(0, 1), 1.35f), a = R(0, Mathf.PI * 2), r = Radius(y) * R(0.82f, 1.05f);
                Vector3 outw = new(Mathf.Cos(a), 0, Mathf.Sin(a)), p0 = new Vector3(0, y + r * 0.28f, 0) + outw * r * 0.25f, p1 = outw * r + new Vector3(0, y - r * 0.1f, 0), dir = (p1 - p0).normalized;
                Vector3 s = Vector3.Cross(dir, Vector3.up).normalized, u = Vector3.Cross(s, dir);
                int steps = 9;
                for (int k = 0; k < steps; k++)
                {
                    Vector3 c = Vector3.Lerp(p0, p1, (k + 0.6f) / steps);
                    for (int q = 0; q < 5; q++)
                    {
                        float an = q * 72f + k * 25f;
                        Vector3 side = Quaternion.AngleAxis(an, dir) * s, tip = c + (side * 0.8f + dir * 0.75f) * 0.036f, wide = Vector3.Cross(side, dir) * 0.0022f + dir * 0.0015f;
                        int b = v.Count;
                        v.Add(c - wide); v.Add(c + wide); v.Add(tip);
                        for (int z = 0; z < 3; z++) { n.Add((outw + Vector3.up * 0.5f + side * 0.6f).normalized); uv.Add(Vector2.zero); }
                        tr.AddRange(new[] { b, b + 1, b + 2 });
                    }
                }
            }
            var mesh = new Mesh { name = "Arbolito_Ramas", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tr, 0); mesh.RecalculateBounds();
            Shape("Ramas", t, Vector3.zero, mesh, green);
            Shape("Relleno", t, Vector3.zero, Formas.Lathe(new(0.02f, baseY + 0.02f), new(0.3f, baseY + 0.05f), new(0.2f, 0.85f), new(0.09f, 1.35f), new(0.002f, h - 0.06f)), MakeMat("Arbolito_Adentro", new Color(0.015f, 0.035f, 0.018f), 0.05f));
            Cyl("Tronco", t, new Vector3(0, 0.16f, 0), 0.045f, 0.32f, m.Bark);
            foreach (float a in new[] { 0f, 120f, 240f }) Shape("Pata", t, Vector3.zero, Formas.Tube(0.009f, new(0, 0.14f, 0), new(0, 0.06f, 0.1f), new(0, 0.01f, 0.2f)), rubber, new Vector3(0, a, 0));
            // Bolas y luces
            var red = Mats.Make("Bola_Roja", new Color(0.55f, 0.05f, 0.05f), 0.9f, 0.5f); var gold = Mats.Make("Bola_Dorada", new Color(0.7f, 0.5f, 0.16f), 0.9f, 0.6f); var blue = Mats.Make("Bola_Azul", new Color(0.06f, 0.14f, 0.45f), 0.9f, 0.5f);
            for (int i = 0; i < 34; i++)
            {
                float y = baseY + 0.08f + (h - baseY - 0.2f) * i / 34f, a = i * 2.39996f;
                Sphere("Bola", t, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Radius(y) * 1.0f + Vector3.up * (y - 0.05f), Vector3.one * R(0.045f, 0.062f), i % 3 == 0 ? red : i % 3 == 1 ? gold : blue);
            }
            var bulbs = new List<Renderer>();
            var mat = Mats.Make("Lucecita", new Color(0.3f, 0.3f, 0.3f), 0.6f);
            mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", Color.white * 0.01f);
            for (int i = 0; i < 72; i++)
            {
                float y = baseY + 0.05f + (h - baseY - 0.12f) * i / 72f, a = i * 0.62f;
                bulbs.Add(Sphere("Luz", t, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Radius(y) * 1.03f + Vector3.up * (y - 0.02f), new Vector3(0.012f, 0.02f, 0.012f), mat).GetComponent<Renderer>());
            }
            foreach (var b in bulbs) b.shadowCastingMode = ShadowCastingMode.Off;
            Shape("Estrella", t, new Vector3(0, h + 0.05f, 0), Star(0.09f, 0.04f, 0.02f), gold, new Vector3(0, 135, 0));
            var glow = PointLight("Brillo_Arbolito", pos + new Vector3(0.3f, 0.95f, -0.45f), new Color(1f, 0.62f, 0.4f), 0.35f, 3.2f, false, t);
            var lights = t.gameObject.AddComponent<TreeLights>();
            lights.bulbs = bulbs.ToArray();
            lights.glow = glow;
            // Regalos
            foreach (var (x, z, w, hh, d, mt, yaw) in new[] { (0.42f, -0.3f, 0.26f, 0.16f, 0.2f, red, 20f), (0.1f, -0.52f, 0.2f, 0.2f, 0.2f, blue, -15f), (0.5f, 0.05f, 0.18f, 0.1f, 0.3f, gold, 60f) })
            {
                var b = Group("Regalo", t);
                b.localPosition = new Vector3(x, 0, z); b.localRotation = Quaternion.Euler(0, yaw, 0);
                Shape("Caja", b, new Vector3(0, hh / 2, 0), Formas.Rounded(new Vector3(w, hh, d), 0.004f), mt);
                var ribbon = mt == gold ? red : gold;
                Shape("Cinta", b, new Vector3(0, hh / 2, 0), Formas.Rounded(new Vector3(w + 0.003f, hh + 0.003f, 0.022f), 0.001f), ribbon);
                Shape("Cinta", b, new Vector3(0, hh / 2, 0), Formas.Rounded(new Vector3(0.022f, hh + 0.003f, d + 0.003f), 0.001f), ribbon);
                foreach (float s in new[] { -1f, 1f }) Shape("Moño", b, new Vector3(0, hh, 0), Formas.Tube(0.006f, new(0, 0, 0), new(s * 0.04f, 0.035f, 0.01f), new(s * 0.055f, 0.012f, 0.02f), new(0, 0.002f, 0.004f)), ribbon);
            }
            Solid(t, new Vector3(0, 0.8f, 0), new Vector3(0.75f, 1.6f, 0.75f));
            Solid(t, new Vector3(0.3f, 0.1f, -0.25f), new Vector3(0.6f, 0.2f, 0.6f));
        }

        static Mesh Star(float outer, float inner, float thick)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 10; i++)
                {
                    Vector3 P(int k) { float a = k * Mathf.PI / 5f, r = k % 2 == 0 ? outer : inner; return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0); }
                    int b = v.Count;
                    v.Add(new Vector3(0, 0, s * thick)); v.Add(P(i)); v.Add(P(i + 1));
                    t.AddRange(s > 0 ? new[] { b, b + 2, b + 1 } : new[] { b, b + 1, b + 2 });
                }
            var m2 = new Mesh { name = "Estrella" };
            m2.SetVertices(v); m2.SetUVs(0, new List<Vector2>(new Vector2[v.Count])); m2.SetTriangles(t, 0);
            m2.RecalculateNormals();
            if (Vector3.Dot(m2.normals[0], Vector3.back) < 0) { t.Reverse(); m2.SetTriangles(t, 0); m2.RecalculateNormals(); }
            m2.RecalculateBounds();
            return m2;
        }

        /// <summary>De noche entra luz por las ventanas y dibuja el marco en el piso: azul de luna atrás, naranja del farol adelante.</summary>
        static void WindowLights(Transform g)
        {
            void W(string name, Vector3 from, Vector3 to, Color c, float power, float angle, Vector3 a, Vector3 b)
            {
                var l = new GameObject("Relleno_Ventana_" + name).AddComponent<Light>();
                l.transform.SetParent(g, false);
                l.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                l.type = LightType.Spot;
                l.color = c; l.intensity = power; l.range = 12f;
                l.spotAngle = angle; l.innerSpotAngle = angle * 0.8f;
                l.shadows = LightShadows.Soft; l.shadowNearPlane = 0.3f;
                l.cookie = WindowCookie(l, name, new[] { a, new Vector3(b.x, a.y, b.z), b, new Vector3(a.x, b.y, a.z) });
            }
            var moon = new Color(0.5f, 0.62f, 1f); var street = new Color(1f, 0.6f, 0.3f);
            W("Living", new Vector3(3.4f, 3.7f, 14.6f), new Vector3(2.75f, 1.35f, 11f), street, 60f, 34f, new Vector3(2f, 0.9f, 11.12f), new Vector3(3.6f, 2.1f, 11.12f));
            W("Comedor", new Vector3(8.6f, 4.2f, -3.2f), new Vector3(7.6f, 1.4f, 0f), moon, 55f, 34f, new Vector3(6.8f, 0.9f, -0.12f), new Vector3(8.4f, 2.1f, -0.12f));
            W("Comedor_Este", new Vector3(13.2f, 4.0f, 1.2f), new Vector3(10f, 1.4f, 2.4f), moon, 40f, 36f, new Vector3(10.12f, 0.9f, 1.5f), new Vector3(10.12f, 2.1f, 3.3f));
            W("Mama", new Vector3(6.4f, UP + 4f, -3.2f), new Vector3(7.3f, UP + 1.4f, 0f), moon, 45f, 32f, new Vector3(6.6f, UP + 0.9f, -0.12f), new Vector3(8f, UP + 2.1f, -0.12f));
        }

        // ---------- Escalera, pasillo ----------

        static void DetailStairs(Transform g)
        {
            const int n = 16;
            const float run = 3.6f, lift = 0.006f;
            var path = new List<Vector3> { new(6.6f, lift, 9.45f) };
            for (int i = 0; i < n; i++)
            {
                float zNear = 9.0f - i * run / n + lift, y0 = i * UP / n + lift, y1 = (i + 1) * UP / n + lift;
                path.Add(new Vector3(6.6f, y0, zNear));
                path.Add(new Vector3(6.6f, y1, zNear));
                Shape("Varilla", g, new Vector3(6.6f, y0 + 0.008f, zNear + 0.006f), Formas.Tube(0.006f, new(-0.4f, 0, 0), new(0, 0, 0), new(0.4f, 0, 0)), brass);
            }
            path.Add(new Vector3(6.6f, UP + lift, 5.4f));
            path.Add(new Vector3(6.6f, UP + lift, 5.04f));
            RunnerAlong(g, "Camino_Escalera", 0.74f, Vector3.right, path);
            // Fotos de familia que suben con la escalera
            foreach (var (z, k, s) in new[] { (8.25f, 2, 0.55f), (7.55f, 3, 0.6f), (6.85f, 2, 0.6f), (6.2f, 3, 0.55f) })
                Picture(g, k, new Vector3(6.002f, 1.55f + (9f - z) * UP / run, z), 90, s);
        }

        static void DetailHall(Transform g)
        {
            RunnerAlong(g, "Camino_Pasillo", 0.74f, Vector3.forward, new List<Vector3> { new(0.75f, UP + 0.006f, 4.67f), new(9.6f, UP + 0.006f, 4.67f) });
            Picture(g, 2, new Vector3(8.6f, UP + 1.65f, 5.396f), 180, 0.9f);
        }

        // ---------- Pieza de Luis ----------

        static void DetailLuis(Transform g)
        {
            Print(g, "Poster_Banda", new Vector3(0.62f, UP + 1.78f, 0.006f), new Vector3(0, 0, 1.2f), 0.6f, 0.853f, 0.02f);
            Print(g, "Poster_Juego", new Vector3(1.42f, UP + 1.72f, 0.006f), new Vector3(0, 0, -0.8f), 0.5f, 0.667f, 0.015f);
            Print(g, "Poster_Pelicula", new Vector3(0.006f, UP + 1.72f, 0.82f), new Vector3(0, 90, -1f), 0.5f, 0.711f, 0.025f);
            Print(g, "Acordes", new Vector3(3.6f - T / 2 - 0.006f, UP + 1.5f, 0.62f), new Vector3(0, 270, 0.6f), 0.46f, 0.322f, 0.015f);
            ModelosReales.Place("dartboard", "1k", g, new Vector3(3.6f - T / 2 - 0.003f, UP + 1.7f, 3.3f), 270, Vector3.one * 0.9f);
            var cards = ModelosReales.Place("postcard_set_01", "1k", g, new Vector3(3.6f - T / 2 + 0.2155f, UP + 1.42f, 1.0f), 270, Vector3.one * 0.9f);
            ModelosReales.Remove(cards, n => { int k = int.Parse(n.Substring(n.Length - 2)); return k % 4 == 1 || k > 12 || k == 7; });
            ModelosReales.Place("cassette_player", "1k", g, new Vector3(3.28f, UP + 1.565f + 0.1f, 0.12f), -15, Vector3.one * 0.85f);

            // Equipo de guitarra
            var amp = Placed("Amplificador", g, new Vector3(2.4f, UP, 0.16f), 0);
            Shape("Caja", amp, new Vector3(0, 0.2f, 0), Formas.Rounded(new Vector3(0.42f, 0.4f, 0.22f), 0.012f), m.Black);
            Shape("Tela", amp, new Vector3(0, 0.165f, 0.107f), Formas.Rounded(new Vector3(0.37f, 0.27f, 0.01f), 0.003f, 0.15f), m.Backpack);
            Shape("Panel", amp, new Vector3(0, 0.345f, 0.107f), Formas.Rounded(new Vector3(0.38f, 0.055f, 0.01f), 0.003f), brass);
            for (int i = 0; i < 6; i++) Shape("Perilla", amp, new Vector3(-0.1f + i * 0.048f, 0.345f, 0.112f), Cup(new(0.001f, 0.014f), new(0.009f, 0.014f), new(0.011f, 0.002f), new(0.011f, 0f), new(0.001f, 0f)), m.Black, new Vector3(90, 0, 0));
            Shape("Manija", amp, new Vector3(0, 0.4f, 0), Formas.Tube(0.008f, new(-0.08f, 0, 0), new(-0.07f, 0.025f, 0), new(0, 0.032f, 0), new(0.07f, 0.025f, 0), new(0.08f, 0, 0)), rubber);
            Shape("Cable", g, Vector3.zero, Formas.Tube(0.0035f, new(2.25f, UP + 0.33f, 0.275f), new(2.24f, UP + 0.1f, 0.34f), new(2.3f, UP + 0.004f, 0.42f), new(2.52f, UP + 0.004f, 0.58f), new(2.68f, UP + 0.004f, 0.4f), new(2.78f, UP + 0.004f, 0.62f), new(2.92f, UP + 0.06f, 0.56f), new(3.02f, UP + 0.26f, 0.52f)), m.Black);
            Solid(amp, new Vector3(0, 0.2f, 0), new Vector3(0.42f, 0.4f, 0.22f));
        }

        // ---------- Pieza de mamá ----------

        static void DetailMom(Transform mom)
        {
            var bag = ModelosReales.Place("vintage_suitcase", "1k", mom, new Vector3(9.72f, UP + 2.252f, 2.48f), 270, Vector3.one * 0.68f);
            ModelosReales.Remove(bag, n => n.Contains("_01_"));
            foreach (var r in bag.GetComponentsInChildren<Renderer>()) if (r.name.EndsWith("_bottom")) { bag.transform.position += new Vector3(0, 0, 2.48f - r.bounds.center.z); break; }
            Framed(mom, "Cuadro_Flores", new Vector3(7.6f, UP + 1.6f, 4f - T / 2 - 0.003f), 180, 0.42f, 0.56f, m.DarkWood);
        }

        // ---------- Afuera ----------

        static void DetailOutside(Transform o)
        {
            const float y = -0.12f;
            ModelosReales.Place("covered_car", "1k", o, new Vector3(13.2f, y, 12.2f), 4, Vector3.one);
            ModelosReales.Place("plastic_monobloc_chair_01", "1k", o, new Vector3(1.0f, y, 13.1f), 215, Vector3.one);
            ModelosReales.Place("plastic_monobloc_chair_01", "1k", o, new Vector3(-3.6f, y, 5.6f), 120, Vector3.one);
            ModelosReales.Place("planter_box_01", "1k", o, new Vector3(5.9f, y, 11.42f), 0, Vector3.one);
            ModelosReales.Place("planter_box_01", "1k", o, new Vector3(9.2f, y, 11.42f), 0, Vector3.one);
            for (int i = 0; i < 2; i++)
                Shape("Planta_Cantero", o, new Vector3(i == 0 ? 5.9f : 9.2f, 0.42f, 11.42f), Leaves(260, 40 + i, r => new Vector3(((float)r.NextDouble() - 0.5f) * 0.8f, (float)(r.NextDouble() * r.NextDouble()) * 0.35f, ((float)r.NextDouble() - 0.5f) * 0.3f), 0.1f), m.Leaves);
            ModelosReales.Place("garden_hose_wall_mounted_01", "1k", o, new Vector3(10.3f, 0.95f, 11.13f), 0, Vector3.one).SetActive(false);
            ModelosReales.Place("watering_can_metal_01", "1k", o, new Vector3(6.55f, y, 11.75f), 60, Vector3.one);
        }
    }
}
