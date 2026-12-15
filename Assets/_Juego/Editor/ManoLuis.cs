using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// La mano derecha de Luis agarrando el celular, de una sola pieza: se describen los huesos con su grosor
    /// y se calcula una piel continua que los envuelve. Coordenadas del celular (7,2 x 15 cm, pantalla hacia -Z).
    /// </summary>
    public static class ManoLuis
    {
        const string MeshPath = "Assets/_Juego/Modelos/Generados/Mano_Luis.asset";
        const string MatDir = "Assets/_Juego/Materiales/Reales";

        struct Bone
        {
            public Vector3 a, d;
            public float ra, rb, inv;
            public Bone(Vector3 a, Vector3 b, float ra, float rb) { this.a = a; d = b - a; this.ra = ra; this.rb = rb; inv = 1f / d.sqrMagnitude; }
            public float Dist(Vector3 p)
            {
                Vector3 q = p - a;
                float t = Mathf.Clamp01(Vector3.Dot(q, d) * inv);
                return (q - d * t).magnitude - Mathf.Lerp(ra, rb, t);
            }
        }

        static float SMin(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        static readonly Vector3 Wrist = new(0.046f, -0.112f, 0.034f);
        static readonly Vector3 Elbow = new(0.15f, -0.42f, 0.13f);

        static List<Bone[]> fingers;
        static List<Bone> palm;
        static Bone[] thumb;
        static List<(Vector3 pos, Vector3 axis)> joints;
        static List<(Vector3 pos, Vector3 outDir, Vector3 along, float w, float l)> nails;

        static void Pose()
        {
            fingers = new(); palm = new(); joints = new(); nails = new();
            // indice, mayor, anular, meñique: nudillo, 1ra falange, 2da, punta
            float[] y0 = { 0.006f, -0.015f, -0.035f, -0.053f };
            float[] y1 = { 0.016f, -0.007f, -0.029f, -0.050f };
            float[] y2 = { 0.022f, -0.002f, -0.026f, -0.049f };
            float[] y3 = { 0.024f, 0.001f, -0.024f, -0.048f };
            float[] r = { 0.0085f, 0.0088f, 0.0083f, 0.0071f };
            float[] reach = { -0.0395f, -0.0405f, -0.0398f, -0.0385f };
            for (int i = 0; i < 4; i++)
            {
                var k0 = new Vector3(0.032f, y0[i], 0.029f + (i == 3 ? -0.002f : 0f));
                var k1 = new Vector3(-0.010f, y1[i], 0.0245f);
                var k2 = new Vector3(reach[i] - 0.004f, y2[i], 0.0105f);
                var k3 = new Vector3(reach[i] + 0.0035f, y3[i], -0.0085f - r[i] * 0.25f);
                fingers.Add(new[]
                {
                    new Bone(k0, k1, r[i] * 1.16f, r[i] * 1.04f),
                    new Bone(k1, k2, r[i] * 1.04f, r[i] * 0.96f),
                    new Bone(k2, k3, r[i] * 0.95f, r[i] * 0.78f),
                });
                joints.Add((k1, (k2 - k0).normalized));
                joints.Add((k2, (k3 - k1).normalized));
                palm.Add(new Bone(Wrist + new Vector3(0.006f - i * 0.003f, 0, 0), k0, 0.0165f, r[i] * 1.22f));
                var al = (k3 - k2).normalized;
                nails.Add((k3 + new Vector3(-0.5f, 0, -0.86f) * r[i] * 0.72f - al * 0.002f, new Vector3(-0.5f, 0, -0.86f), al, r[i] * 0.62f, 0.0062f));
            }
            // Base del pulgar y pulgar
            palm.Add(new Bone(Wrist, new Vector3(0.052f, -0.062f, 0.010f), 0.018f, 0.0135f));
            palm.Add(new Bone(new Vector3(0.048f, -0.085f, 0.02f), new Vector3(0.036f, -0.04f, 0.026f), 0.015f, 0.011f));
            var t0 = new Vector3(0.0525f, -0.060f, 0.008f);
            var t1 = new Vector3(0.0500f, -0.026f, -0.0085f);
            var t2 = new Vector3(0.0345f, -0.003f, -0.0128f);
            thumb = new[] { new Bone(t0, t1, 0.0128f, 0.0100f), new Bone(t1, t2, 0.0102f, 0.0078f) };
            joints.Add((t1, (t2 - t0).normalized));
            var ta = (t2 - t1).normalized;
            var to = Vector3.Cross(ta, Vector3.Cross(new Vector3(0.12f, 0.1f, -1f), ta)).normalized;
            nails.Add((t2 + to * 0.0062f - ta * 0.0015f, to, ta, 0.0062f, 0.0078f));
            palm.Add(new Bone(Wrist, Vector3.Lerp(Wrist, Elbow, 0.5f), 0.0215f, 0.029f));
        }

        static float Field(Vector3 p)
        {
            float body = 1f;
            for (int i = 0; i < palm.Count; i++) body = i == 0 ? palm[0].Dist(p) : SMin(body, palm[i].Dist(p), 0.012f);
            float fs = 1f;
            foreach (var f in fingers)
            {
                float d = SMin(SMin(f[0].Dist(p), f[1].Dist(p), 0.004f), f[2].Dist(p), 0.004f);
                fs = SMin(fs, d, 0.0016f);
            }
            float th = SMin(thumb[0].Dist(p), thumb[1].Dist(p), 0.005f);
            float v = SMin(SMin(body, fs, 0.009f), th, 0.012f);
            // Arruguitas en los nudillos
            foreach (var (pos, axis) in joints)
            {
                Vector3 q = p - pos;
                if (q.sqrMagnitude > 0.0004f) continue;
                float s = Vector3.Dot(q, axis);
                v += 0.00028f * Mathf.Exp(-s * s / 0.000012f) * (0.5f + 0.5f * Mathf.Cos(s * 2f * Mathf.PI / 0.0024f));
            }
            // Uñas: placa apenas levantada con un surco alrededor
            foreach (var n in nails)
            {
                float m = NailMask(n, p);
                if (m > -0.6f) v += m > 0f ? -0.00035f * Mathf.Clamp01(m * 4f) : 0.0003f * Mathf.Exp(-m * m * 30f);
            }
            return v;
        }

        /// <summary>Mayor que 0 adentro de la uña, 0 en el borde.</summary>
        static float NailMask((Vector3 pos, Vector3 outDir, Vector3 along, float w, float l) n, Vector3 p)
        {
            Vector3 q = p - n.pos;
            if (q.sqrMagnitude > 0.0003f || Vector3.Dot(q, n.outDir) < -0.0045f) return -9f;
            Vector3 side = Vector3.Cross(n.outDir, n.along).normalized;
            float u = Mathf.Abs(Vector3.Dot(q, side) / n.w), v = Mathf.Abs(Vector3.Dot(q, n.along) / n.l);
            return 1f - Mathf.Pow(u * u * u + v * v * v, 1f / 3f);
        }

        static Vector3 Grad(Vector3 p)
        {
            const float e = 0.0004f;
            return new Vector3(
                Field(p + Vector3.right * e) - Field(p - Vector3.right * e),
                Field(p + Vector3.up * e) - Field(p - Vector3.up * e),
                Field(p + Vector3.forward * e) - Field(p - Vector3.forward * e)).normalized;
        }

        static Mesh Skin()
        {
            Pose();
            const float h = 0.0011f;
            var min = new Vector3(-0.058f, -0.205f, -0.029f);
            var max = new Vector3(0.112f, 0.042f, 0.104f);
            int nx = Mathf.CeilToInt((max.x - min.x) / h), ny = Mathf.CeilToInt((max.y - min.y) / h), nz = Mathf.CeilToInt((max.z - min.z) / h);
            var f = new float[nx * ny * nz];
            int Id(int x, int y, int z) => x + nx * (y + ny * z);
            System.Threading.Tasks.Parallel.For(0, nz, z =>
            {
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                        f[Id(x, y, z)] = Field(min + new Vector3(x, y, z) * h);
            });
            // Piel: un vértice por cubito que cruza la superficie
            var map = new int[f.Length];
            var v = new List<Vector3>(); var t = new List<int>();
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        Vector3 sum = Vector3.zero; int cnt = 0;
                        void Edge(int ax, int ay, int az, int bx, int by, int bz)
                        {
                            float fa = f[Id(x + ax, y + ay, z + az)], fb = f[Id(x + bx, y + by, z + bz)];
                            if (fa < 0 == fb < 0) return;
                            sum += Vector3.Lerp(new Vector3(ax, ay, az), new Vector3(bx, by, bz), fa / (fa - fb)); cnt++;
                        }
                        for (int i = 0; i < 2; i++)
                            for (int j = 0; j < 2; j++) { Edge(0, i, j, 1, i, j); Edge(i, 0, j, i, 1, j); Edge(i, j, 0, i, j, 1); }
                        map[Id(x, y, z)] = -1;
                        if (cnt == 0) continue;
                        map[Id(x, y, z)] = v.Count;
                        v.Add(min + (new Vector3(x, y, z) + sum / cnt) * h);
                    }
            void Quad(int a, int b, int c, int d, bool flip)
            {
                int i = map[a], j = map[b], k = map[c], l = map[d];
                if (i < 0 || j < 0 || k < 0 || l < 0) return;
                t.AddRange(flip ? new[] { i, k, j, i, l, k } : new[] { i, j, k, i, k, l });
            }
            for (int z = 1; z < nz - 1; z++)
                for (int y = 1; y < ny - 1; y++)
                    for (int x = 1; x < nx - 1; x++)
                    {
                        bool s = f[Id(x, y, z)] < 0;
                        if (s != f[Id(x + 1, y, z)] < 0) Quad(Id(x, y - 1, z - 1), Id(x, y, z - 1), Id(x, y, z), Id(x, y - 1, z), !s);
                        if (s != f[Id(x, y + 1, z)] < 0) Quad(Id(x - 1, y, z - 1), Id(x - 1, y, z), Id(x, y, z), Id(x, y, z - 1), !s);
                        if (s != f[Id(x, y, z + 1)] < 0) Quad(Id(x - 1, y - 1, z), Id(x, y - 1, z), Id(x, y, z), Id(x - 1, y, z), !s);
                    }
            var n = new Vector3[v.Count];
            var uv = new Vector2[v.Count];
            System.Threading.Tasks.Parallel.For(0, v.Count, i =>
            {
                var p = v[i];
                n[i] = Grad(p);
                // Color: u = cuánto rojo (nudillos, yemas), v = uña
                float red = 0.3f;
                foreach (var (pos, _) in joints) red += 0.35f * Mathf.Exp(-(p - pos).sqrMagnitude / 0.00009f);
                foreach (var nl in nails) red += 0.3f * Mathf.Exp(-(p - nl.pos).sqrMagnitude / 0.00012f);
                red += 0.12f * Mathf.Sin(p.x * 310f + Mathf.Sin(p.y * 270f) * 1.7f) * Mathf.Sin(p.y * 230f + p.z * 190f);
                float nail = 0f;
                foreach (var nl in nails) nail = Mathf.Max(nail, Mathf.Clamp01(NailMask(nl, p) * 5f));
                uv[i] = new Vector2(Mathf.Clamp(red, 0.03f, 0.97f), Mathf.Lerp(0.04f, 0.96f, nail));
            });
            // El sentido de los triángulos tiene que mirar para afuera
            Vector3 c0 = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]);
            if (Vector3.Dot(c0, n[t[0]]) < 0) t.Reverse();
            var m = new Mesh { name = "Mano_Luis", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            MeshUtility.Optimize(m);
            Debug.Log("[Batch] Mano: " + v.Count + " puntos");
            return m;
        }

        static Mesh Sleeve()
        {
            Vector3 dir = (Elbow - Wrist).normalized;
            Vector3 side = Vector3.Cross(dir, Vector3.forward).normalized, up = Vector3.Cross(side, dir);
            return Formas.Surface("Manga", 56, 60, (a, b) =>
            {
                // b: 0 = adentro del puño, sale, dobla y sube hacia el codo
                float an = a * Mathf.PI * 2f;
                float s, r;
                if (b < 0.1f) { s = Mathf.Lerp(0.06f, 0.034f, b / 0.1f); r = 0.0295f; }
                else if (b < 0.16f) { float k = (b - 0.1f) / 0.06f; s = 0.034f - 0.003f * Mathf.Sin(k * Mathf.PI); r = Mathf.Lerp(0.0295f, 0.0335f, k); }
                else if (b < 0.4f) { float k = (b - 0.16f) / 0.24f; s = Mathf.Lerp(0.034f, 0.062f, k); r = 0.0335f + 0.0006f * Mathf.Cos(an * 28f); }
                else
                {
                    float k = (b - 0.4f) / 0.6f;
                    s = Mathf.Lerp(0.062f, 0.3f, k);
                    float fold = Mathf.Sin(s * 170f + Mathf.Sin(an * 2f + 1f) * 1.6f + Mathf.Sin(an * 3f) * 0.8f);
                    r = Mathf.Lerp(0.034f, 0.048f, Mathf.Sqrt(k)) + 0.0028f * fold * Mathf.Clamp01(k * 8f) * (1f - 0.5f * k);
                }
                return Wrist + dir * s + (side * Mathf.Cos(an) + up * Mathf.Sin(an)) * r;
            }, (a, b) => new Vector2(a * 0.8f, b * 1.1f), (side * -1f));
        }

        static Material SkinMat()
        {
            Directory.CreateDirectory(MatDir);
            const string png = MatDir + "/Piel_Mano_Tonos.png", path = MatDir + "/Piel_Mano_Luis.mat";
            var tex = new Texture2D(64, 64, TextureFormat.RGB24, false);
            Color pale = new(0.70f, 0.50f, 0.385f), red = new(0.66f, 0.36f, 0.28f), nail = new(0.78f, 0.56f, 0.48f);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    tex.SetPixel(x, y, Color.Lerp(Color.Lerp(pale, red, x / 63f), nail, y / 63f));
            File.WriteAllBytes(png, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(png);
            var imp = (TextureImporter)AssetImporter.GetAtPath(png);
            if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport(); }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
            mat.SetColor("_BaseColor", new Color(0.62f, 0.6f, 0.6f));
            mat.SetFloat("_Smoothness", 0.38f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Agrega la mano y la manga como hijas del celular.</summary>
        public static void Build(Transform phone, Material sleeveMat)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MeshPath));
            AssetDatabase.DeleteAsset(MeshPath);
            var skin = Skin();
            AssetDatabase.CreateAsset(skin, MeshPath);
            var root = new GameObject("Mano_Derecha").transform;
            root.SetParent(phone, false);
            void Part(string name, Mesh mesh, Material mat)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Part("Piel", skin, SkinMat());
            Part("Manga", Sleeve(), sleeveMat);
        }
    }
}
