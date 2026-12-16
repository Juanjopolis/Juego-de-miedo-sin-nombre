using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>Formas hechas por código para lo que no sale de un modelo bajado: telas, bordes redondeados, lámpara, guitarra.</summary>
    public static class Formas
    {
        static Mesh Finish(string name, List<Vector3> v, List<Vector2> uv, List<int> t, List<Vector3> n = null)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            if (n != null) m.SetNormals(n); else m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Cubo de 1x1x1 con la textura en tamaño real (en metros), para que no se estire en paredes y pisos.
        /// grain: 0 = sin veta, 1 = la veta va a lo ancho de la imagen, 2 = a lo alto. La veta sigue el lado más largo.
        /// </summary>
        public static Mesh TiledCube(Vector3 center, Vector3 size, float tile, int grain)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var n = new List<Vector3>();
            for (int axis = 0; axis < 3; axis++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int ua = axis == 0 ? 2 : 0, va = axis == 1 ? 2 : 1;
                    bool swap = grain != 0 && (size[ua] >= size[va]) != (grain == 1);
                    int i0 = v.Count;
                    var nn = Vector3.zero; nn[axis] = s;
                    for (int k = 0; k < 4; k++)
                    {
                        var p = Vector3.zero;
                        p[axis] = 0.5f * s;
                        p[ua] = (k == 1 || k == 2) ? 0.5f : -0.5f;
                        p[va] = k >= 2 ? 0.5f : -0.5f;
                        v.Add(p);
                        n.Add(nn);
                        float a = (center[ua] + p[ua] * size[ua]) / tile, b = (center[va] + p[va] * size[va]) / tile;
                        uv.Add(swap ? new Vector2(b, a) : new Vector2(a, b));
                    }
                    bool flip = Vector3.Dot(Vector3.Cross(v[i0 + 1] - v[i0], v[i0 + 2] - v[i0]), nn) < 0;
                    t.AddRange(flip ? new[] { i0, i0 + 2, i0 + 1, i0, i0 + 3, i0 + 2 } : new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
                }
            return Finish("Cubo", v, uv, t, n);
        }

        /// <summary>Caja con los bordes redondeados (medidas reales).</summary>
        public static Mesh Rounded(Vector3 size, float r, float tile = 1f, int seg = 4)
        {
            r = Mathf.Min(r, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.499f);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var n = new List<Vector3>();
            Vector3 h = size * 0.5f, inner = h - Vector3.one * r;
            List<float> Cuts(float hh)
            {
                var l = new List<float>();
                for (int i = 0; i <= seg; i++) l.Add(-hh + r * (1f - Mathf.Tan((1f - i / (float)seg) * Mathf.PI / 4f)));
                for (int i = seg; i >= 0; i--) l.Add(-l[i]);
                return l;
            }
            for (int axis = 0; axis < 3; axis++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int ua = axis == 0 ? 2 : 0, va = axis == 1 ? 2 : 1;
                    var cu = Cuts(h[ua]); var cv = Cuts(h[va]);
                    int i0 = v.Count, w = cu.Count;
                    foreach (var b in cv)
                        foreach (var a in cu)
                        {
                            var p = Vector3.zero; p[axis] = h[axis] * s; p[ua] = a; p[va] = b;
                            var q = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                            var nn = (p - q).normalized;
                            v.Add(q + nn * r); n.Add(nn); uv.Add(new Vector2(a, b) / tile);
                        }
                    var o = Vector3.zero; o[axis] = s;
                    AddGrid(t, v, i0, w, cv.Count, o);
                }
            return Finish("Caja_Redondeada", v, uv, t, n);
        }

        static void AddGrid(List<int> t, List<Vector3> v, int i0, int w, int h, Vector3 outward)
        {
            int mid = i0 + w * (h / 2 - 1) + w / 2 - 1;
            bool flip = Vector3.Dot(Vector3.Cross(v[mid + 1] - v[mid], v[mid + w] - v[mid]), outward) < 0;
            for (int y = 0; y < h - 1; y++)
                for (int x = 0; x < w - 1; x++)
                {
                    int a = i0 + y * w + x, b = a + 1, c = a + w, d = c + 1;
                    t.AddRange(flip ? new[] { a, c, b, b, c, d } : new[] { a, b, c, b, d, c });
                }
        }

        /// <summary>Superficie a partir de una función f(u, v) con u y v entre 0 y 1.</summary>
        public static Mesh Surface(string name, int nu, int nv, Func<float, float, Vector3> f, Func<float, float, Vector2> fuv, Vector3 outward)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++)
                {
                    float a = i / (float)nu, b = j / (float)nv;
                    v.Add(f(a, b)); uv.Add(fuv(a, b));
                }
            AddGrid(t, v, 0, nu + 1, nv + 1, outward);
            return Finish(name, v, uv, t);
        }

        static float Noise(float x, float y) => Mathf.PerlinNoise(x + 37.2f, y + 91.7f) * 2f - 1f;

        /// <summary>Tela colgada con pliegues, en un cubo de 1x1x1 (x = profundidad, y = alto, z = ancho).</summary>
        public static Mesh HangingCloth(int folds, float uvW, float uvH, float depth = 1f)
        {
            return Surface("Tela_Colgada", folds * 12, 14, (a, b) =>
            {
                float z = a - 0.5f, y = 0.5f - b;
                float ph = a * folds * Mathf.PI * 2f + Noise(a * 4f, 0.3f) * 1.4f + Noise(a * 3f, b * 1.5f) * 0.5f;
                float amp = depth * Mathf.Lerp(0.28f, 0.42f, b) * (1f + 0.3f * Noise(a * folds * 0.6f, 7f));
                return new Vector3(Mathf.Sin(ph) * amp + (0.06f + 0.25f * (1f - depth)) * Noise(a * 5f, b * 4f), y, z + Mathf.Cos(ph) * 0.12f / folds);
            }, (a, b) => new Vector2(a * uvW, b * uvH), Vector3.right);
        }

        /// <summary>Frazada sobre el colchón: plana arriba, cae por los costados con arrugas.</summary>
        public static Mesh Blanket(float halfW, float z0, float z1, float top, float drop, float tile, float lift = 0f)
        {
            float r = 0.05f, arc = r * Mathf.PI / 2f, flat = halfW - r, total = flat + arc + drop;
            return Surface("Frazada", 90, 70, (a, b) =>
            {
                float s = (a * 2f - 1f) * total, sg = Mathf.Sign(s), d = Mathf.Abs(s);
                float z = Mathf.Lerp(z0, z1, b);
                Vector3 p, n;
                if (d <= flat) { p = new Vector3(s, top, z); n = Vector3.up; }
                else if (d <= flat + arc)
                {
                    float an = (d - flat) / r;
                    n = new Vector3(Mathf.Sin(an) * sg, Mathf.Cos(an), 0);
                    p = new Vector3(flat * sg, top - r, z) + n * r;
                }
                else { n = new Vector3(sg, 0, 0); p = new Vector3(halfW * sg, top - r - (d - flat - arc), z); }
                float hang = Mathf.Clamp01((d - flat) / drop);
                float wr = 0.012f * Mathf.Abs(Noise(s * 5f + z * 3f, z * 6f)) + 0.006f * Noise(s * 14f, z * 11f);
                wr += hang * 0.022f * (0.6f + Mathf.Sin(z * 21f + sg + Noise(z * 4f, sg) * 2.5f));
                p += n * (Mathf.Max(0.003f, wr + 0.004f) + lift);
                if (hang >= 1f) p.y += 0.012f * Noise(z * 5f, sg * 3f);
                return p;
            }, (a, b) => new Vector2(a * total * 2f, b * (z1 - z0)) / tile, Vector3.up);
        }

        /// <summary>Almohada inflada, con un hundimiento en el medio.</summary>
        public static Mesh Pillow(Vector3 size, float tile)
        {
            Vector3 Side(float a, float b, float s)
            {
                float u = a * 2f - 1f, w = b * 2f - 1f;
                float h = Mathf.Pow(Mathf.Max(0, (1f - u * u * u * u) * (1f - w * w * w * w)), 0.45f);
                float dent = s > 0 ? 0.28f * Mathf.Exp(-(u * u * 5f + w * w * 4f)) : 0f;
                float wr = 0.07f * Noise(u * 3f, w * 4f) * h;
                return new Vector3(u * size.x * 0.5f * (1f - 0.07f * (1f - w * w)), s * size.y * 0.5f * (h * (1f - dent) + wr), w * size.z * 0.5f * (1f - 0.09f * (1f - u * u)));
            }
            Vector2 Uv(float a, float b) => new Vector2(a * size.x, b * size.z) / tile;
            return Join("Almohada", Surface("a", 36, 26, (a, b) => Side(a, b, 1f), Uv, Vector3.up), Surface("b", 36, 26, (a, b) => Side(a, b, -1f), Uv, Vector3.down));
        }

        /// <summary>Bulto de ropa tirada, en un cubo de 1x1x1.</summary>
        public static Mesh Heap(float uvScale)
        {
            return Surface("Bulto_Ropa", 72, 40, (a, b) =>
            {
                float an = a * Mathf.PI * 2f, r = Mathf.Sin(b * Mathf.PI * 0.5f);
                float cx = Mathf.Cos(an), cz = Mathf.Sin(an);
                float edge = 0.43f + 0.07f * Noise(cx * 1.7f, cz * 1.7f);
                float f1 = Noise(cx * r * 1.9f + 3f, cz * r * 1.9f), f2 = Noise(cx * r * 4.2f, cz * r * 4.2f + 9f);
                float h = (1f - Mathf.Pow(r, 4f)) * (0.95f + 0.55f * f1 + 0.22f * f2);
                return new Vector3(cx * r * edge, -0.48f + h, cz * r * edge);
            }, (a, b) => new Vector2(Mathf.Cos(a * Mathf.PI * 2f), Mathf.Sin(a * Mathf.PI * 2f)) * Mathf.Sin(b * Mathf.PI * 0.5f) * uvScale, Vector3.up);
        }

        /// <summary>Pieza torneada: perfil (radio, alto) de abajo hacia arriba, girado alrededor del eje Y.</summary>
        public static Mesh Lathe(params Vector2[] prof)
        {
            const int n = 40;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int j = 0; j < prof.Length; j++)
                for (int i = 0; i <= n; i++)
                {
                    float an = i / (float)n * Mathf.PI * 2f;
                    v.Add(new Vector3(Mathf.Cos(an) * prof[j].x, prof[j].y, Mathf.Sin(an) * prof[j].x));
                    uv.Add(new Vector2(i * 3f / n, j / (prof.Length - 1f)));
                }
            for (int j = 0; j < prof.Length - 1; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            return Finish("Torneado", v, uv, t);
        }

        /// <summary>Contorno cerrado (z, y) con espesor en X. Para la caja de la guitarra.</summary>
        public static Mesh Extrude(List<Vector2> outline, Vector2 mid, float thick, float tile)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var n = new List<Vector3>();
            void Tri(int a, int b, int c, Vector3 o)
            {
                bool f = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), o) < 0;
                t.AddRange(f ? new[] { a, c, b } : new[] { a, b, c });
            }
            for (int s = -1; s <= 1; s += 2)
            {
                int c0 = v.Count;
                var side = new Vector3(s, 0, 0);
                v.Add(new Vector3(s * thick / 2, mid.y, mid.x)); n.Add(side); uv.Add(mid / tile);
                foreach (var p in outline) { v.Add(new Vector3(s * thick / 2, p.y, p.x)); n.Add(side); uv.Add(p / tile); }
                for (int i = 0; i < outline.Count; i++) Tri(c0, c0 + 1 + i, c0 + 1 + (i + 1) % outline.Count, side);
            }
            float len = 0;
            for (int i = 0; i <= outline.Count; i++)
            {
                Vector2 p = outline[i % outline.Count], q0 = outline[(i + outline.Count - 1) % outline.Count], q1 = outline[(i + 1) % outline.Count];
                Vector2 d = (q1 - q0).normalized;
                var nn = new Vector3(0, -d.x, d.y);
                if (Vector2.Dot(new Vector2(nn.z, nn.y), p - mid) < 0) nn = -nn;
                if (i > 0) len += Vector2.Distance(p, outline[i - 1]);
                for (int s = -1; s <= 1; s += 2)
                {
                    v.Add(new Vector3(s * thick / 2, p.y, p.x)); n.Add(nn); uv.Add(new Vector2(len, s * thick / 2) / tile);
                }
                if (i > 0) { int k = v.Count - 4; Tri(k, k + 1, k + 2, nn); Tri(k + 1, k + 3, k + 2, nn); }
            }
            return Finish("Contorno", v, uv, t, n);
        }

        /// <summary>Rama: un tubo con corteza que sigue una curva de "a" a "c" pasando cerca de "b", cada vez más fino.</summary>
        public static Mesh Branch(Vector3 a, Vector3 b, Vector3 c, float ra, float rb)
        {
            Vector3 At(float t) => Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t)
                + new Vector3(Mathf.Sin(t * 11f), Mathf.Sin(t * 17f + 1f), Mathf.Sin(t * 13f + 2f)) * ra * 0.35f * t;
            float len = (b - a).magnitude + (c - b).magnitude;
            return Surface("Rama", 12, 40, (u, v) =>
            {
                Vector3 dir = (At(v + 0.01f) - At(v - 0.01f)).normalized;
                Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized, up = Vector3.Cross(side, dir);
                float an = u * Mathf.PI * 2f, r = Mathf.Lerp(ra, rb, v) * (1f + 0.08f * Mathf.Sin(an * 3f + v * 20f));
                if (v > 0.995f) r = 0.001f;
                return At(v) + (side * Mathf.Cos(an) + up * Mathf.Sin(an)) * r;
            }, (u, v) => new Vector2(u * 0.8f, v * len * 1.5f), Vector3.zero);
        }

        /// <summary>Caño doblado: sigue los puntos con curvas suaves, con las puntas tapadas.</summary>
        public static Mesh Tube(float radius, params Vector3[] p)
        {
            int segs = (p.Length - 1) * 8;
            Vector3 P(int i) => i < 0 ? p[0] * 2f - p[1] : i >= p.Length ? p[^1] * 2f - p[^2] : p[i];
            Vector3 At(float t)
            {
                float f = Mathf.Clamp01(t) * (p.Length - 1);
                int i = Mathf.Min((int)f, p.Length - 2);
                float k = f - i;
                Vector3 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2);
                return 0.5f * (2f * b + (c - a) * k + (2f * a - 5f * b + 4f * c - d) * k * k + (3f * b - a - 3f * c + d) * k * k * k);
            }
            const int n = 10;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            Vector3 side = Vector3.zero;
            for (int j = -1; j <= segs + 1; j++)
            {
                float t = Mathf.Clamp01(j / (float)segs);
                Vector3 dir = (At(t + 0.002f) - At(t - 0.002f)).normalized;
                if (side == Vector3.zero) side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up);
                side = Vector3.ProjectOnPlane(side, dir).normalized; // sin retorcerse en las curvas
                Vector3 up = Vector3.Cross(dir, side);
                float r = j < 0 || j > segs ? radius * 0.02f : radius;
                for (int i = 0; i <= n; i++)
                {
                    float an = i / (float)n * Mathf.PI * 2f;
                    v.Add(At(t) + (side * Mathf.Cos(an) + up * Mathf.Sin(an)) * r);
                    uv.Add(new Vector2(i * 2f / n, t * segs * 0.2f));
                }
            }
            for (int j = 0; j < segs + 2; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1;
                    tr.AddRange(new[] { a, b, c, b, d, c });
                }
            return Finish("Cano", v, uv, tr);
        }

        public static Mesh Join(string name, params Mesh[] parts)
        {
            var ci = new CombineInstance[parts.Length];
            for (int i = 0; i < parts.Length; i++) ci[i] = new CombineInstance { mesh = parts[i], transform = Matrix4x4.identity };
            var m = new Mesh { name = name };
            m.CombineMeshes(ci, true, true);
            return m;
        }

        public static Mesh Moved(Mesh src, Vector3 offset)
        {
            var m = new Mesh { name = src.name };
            m.CombineMeshes(new[] { new CombineInstance { mesh = src, transform = Matrix4x4.Translate(offset) } }, true, true);
            return m;
        }
    }
}
