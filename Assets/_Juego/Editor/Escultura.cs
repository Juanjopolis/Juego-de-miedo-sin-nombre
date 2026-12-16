using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// Modela cosas redondeadas (sanitarios, cuerpos, caras) a partir de formas simples que se funden entre sí.
    /// Cada forma es una función que dice a cuánto está un punto de la superficie (negativo = adentro).
    /// </summary>
    public static class Escultura
    {
        const string Dir = "Assets/_Juego/Modelos/Generados";

        // ---------- Formas ----------

        public static float Capsule(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
        {
            Vector3 d = b - a, q = p - a;
            float t = Mathf.Clamp01(Vector3.Dot(q, d) / d.sqrMagnitude);
            return (q - d * t).magnitude - Mathf.Lerp(ra, rb, t);
        }

        public static float Ellipsoid(Vector3 p, Vector3 c, Vector3 r)
        {
            Vector3 q = p - c;
            float k0 = new Vector3(q.x / r.x, q.y / r.y, q.z / r.z).magnitude;
            float k1 = new Vector3(q.x / (r.x * r.x), q.y / (r.y * r.y), q.z / (r.z * r.z)).magnitude;
            return k1 < 1e-6f ? -Mathf.Min(r.x, Mathf.Min(r.y, r.z)) : k0 * (k0 - 1f) / k1;
        }

        public static float RoundBox(Vector3 p, Vector3 c, Vector3 size, float r)
        {
            Vector3 q = p - c;
            q = new Vector3(Mathf.Abs(q.x), Mathf.Abs(q.y), Mathf.Abs(q.z)) - size * 0.5f + Vector3.one * r;
            return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f) - r;
        }

        /// <summary>Columna vertical de base ovalada.</summary>
        public static float Oval(Vector3 p, Vector3 c, float rx, float rz, float halfH, float round)
        {
            float x = (p.x - c.x) / rx, z = (p.z - c.z) / rz;
            float k = Mathf.Sqrt(x * x + z * z);
            float g = Mathf.Sqrt(x * x / (rx * rx) + z * z / (rz * rz));
            float side = (g < 1e-6f ? -Mathf.Min(rx, rz) : k * (k - 1f) / g) + round;
            float y = Mathf.Abs(p.y - c.y) - halfH + round;
            return Mathf.Min(Mathf.Max(side, y), 0f) + new Vector2(Mathf.Max(side, 0f), Mathf.Max(y, 0f)).magnitude - round;
        }

        public static float Torus(Vector3 p, Vector3 c, float R, float r, Vector3 axis)
        {
            Vector3 q = p - c;
            float h = Vector3.Dot(q, axis);
            return new Vector2((q - axis * h).magnitude - R, h).magnitude - r;
        }

        public static float Union(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        public static float Cut(float a, float b, float k) => -Union(-a, b, k);

        // ---------- Malla ----------

        static readonly Dictionary<string, Mesh> made = new();

        /// <summary>Calcula la malla y la guarda como archivo, así la escena no se hace gigante.</summary>
        public static Mesh Save(string name, Vector3 min, Vector3 max, float h, Func<Vector3, float> field, Func<Vector3, Vector3, Vector2> uv = null)
        {
            if (made.TryGetValue(name, out var ready) && ready != null) return ready; // la misma pieza, en otro lugar de la casa
            Directory.CreateDirectory(Dir);
            string path = Dir + "/" + name + ".asset";
            AssetDatabase.DeleteAsset(path);
            var m = Build(name, min, max, h, field, uv);
            AssetDatabase.CreateAsset(m, path);
            made[name] = m;
            return m;
        }

        public static Mesh Build(string name, Vector3 min, Vector3 max, float h, Func<Vector3, float> field, Func<Vector3, Vector3, Vector2> uvOf = null)
        {
            int nx = Mathf.CeilToInt((max.x - min.x) / h) + 1, ny = Mathf.CeilToInt((max.y - min.y) / h) + 1, nz = Mathf.CeilToInt((max.z - min.z) / h) + 1;
            var f = new float[nx * ny * nz];
            int Id(int x, int y, int z) => x + nx * (y + ny * z);
            Parallel.For(0, nz, z =>
            {
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                    {
                        // Los bordes siempre quedan afuera: la malla sale cerrada
                        bool edge = x == 0 || y == 0 || z == 0 || x == nx - 1 || y == ny - 1 || z == nz - 1;
                        float d = field(min + new Vector3(x, y, z) * h);
                        f[Id(x, y, z)] = edge ? Mathf.Max(d, h * 0.01f) : d;
                    }
            });
            var map = new int[f.Length];
            var v = new List<Vector3>(); var t = new List<int>();
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        int id = Id(x, y, z);
                        map[id] = -1;
                        Vector3 sum = Vector3.zero; int cnt = 0;
                        void Edge(int ax, int ay, int az, int bx, int by, int bz)
                        {
                            float fa = f[Id(x + ax, y + ay, z + az)], fb = f[Id(x + bx, y + by, z + bz)];
                            if (fa < 0 == fb < 0) return;
                            sum += Vector3.Lerp(new Vector3(ax, ay, az), new Vector3(bx, by, bz), fa / (fa - fb)); cnt++;
                        }
                        for (int i = 0; i < 2; i++)
                            for (int j = 0; j < 2; j++) { Edge(0, i, j, 1, i, j); Edge(i, 0, j, i, 1, j); Edge(i, j, 0, i, j, 1); }
                        if (cnt == 0) continue;
                        map[id] = v.Count;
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
            if (v.Count == 0) throw new Exception("La escultura " + name + " quedó vacía");
            var n = new Vector3[v.Count];
            var uv = new Vector2[v.Count];
            float e = h * 0.5f;
            Parallel.For(0, v.Count, i =>
            {
                var p = v[i];
                n[i] = new Vector3(
                    field(p + Vector3.right * e) - field(p - Vector3.right * e),
                    field(p + Vector3.up * e) - field(p - Vector3.up * e),
                    field(p + Vector3.forward * e) - field(p - Vector3.forward * e)).normalized;
                uv[i] = uvOf != null ? uvOf(p, n[i]) : new Vector2(p.x + p.z, p.y) * 2f;
            });
            // El sentido de los triángulos tiene que mirar para afuera
            float vote = 0;
            for (int i = 0; i + 2 < t.Count; i += 3)
                vote += Vector3.Dot(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]), n[t[i]]);
            if (vote < 0) t.Reverse();
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateTangents();
            m.RecalculateBounds();
            MeshUtility.Optimize(m);
            return m;
        }
    }
}
