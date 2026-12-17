using System.Collections.Generic;
using UnityEngine;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>Lo que se ve por las ventanas y por la puerta de calle: jardín, cerco, vereda, calle y casas de los vecinos.</summary>
    public static partial class CasaBuilder
    {
        static Mesh BoxesMesh(string name, float tile, int grain, IEnumerable<(Vector3 c, Vector3 s)> boxes)
        {
            var parts = new List<Mesh>();
            foreach (var (c, s) in boxes)
            {
                var mesh = Formas.TiledCube(c, s, tile, grain);
                var v = mesh.vertices;
                for (int i = 0; i < v.Length; i++) v[i] = Vector3.Scale(v[i], s) + c; // TiledCube viene en 1x1x1
                mesh.vertices = v;
                mesh.RecalculateBounds();
                parts.Add(mesh);
            }
            return Formas.Join(name, parts.ToArray());
        }

        /// <summary>Cerco de tablas verticales entre dos puntos (a lo largo de X o de Z).</summary>
        static void Fence(Transform o, Vector3 a, Vector3 b, float h = 1.85f)
        {
            var list = new List<(Vector3, Vector3)>();
            bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
            float len = alongX ? b.x - a.x : b.z - a.z;
            int n = Mathf.RoundToInt(len / 0.165f);
            var rnd = new System.Random(n);
            for (int i = 0; i < n; i++)
            {
                float hh = h + ((float)rnd.NextDouble() - 0.5f) * 0.05f;
                Vector3 p = Vector3.Lerp(a, b, (i + 0.5f) / n) + Vector3.up * hh / 2;
                list.Add((p, alongX ? new Vector3(0.145f, hh, 0.02f) : new Vector3(0.02f, hh, 0.145f)));
            }
            foreach (float y in new[] { 0.4f, 1.4f })
                list.Add(((a + b) / 2 + Vector3.up * y, alongX ? new Vector3(len, 0.08f, 0.07f) : new Vector3(0.07f, 0.08f, len)));
            Shape("Cerco", o, Vector3.zero, BoxesMesh("Cerco", 1.2f, 1, list), m.DarkWood);
        }

        static Mesh Leaves(int count, int seed, System.Func<System.Random, Vector3> where, float size)
        {
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i < count; i++)
            {
                Vector3 p = where(rnd);
                var q = Quaternion.Euler(R(-60, 60), R(0, 360), R(-50, 50));
                float s = size * R(0.7f, 1.3f);
                int k = v.Count;
                foreach (var c in new[] { new Vector3(0, 0, -0.5f), new Vector3(0.28f, 0.06f, 0f), new Vector3(0, 0, 0.6f), new Vector3(-0.28f, 0.06f, 0f) })
                {
                    v.Add(p + q * c * s);
                    n.Add((q * Vector3.up + Vector3.up * 0.6f).normalized);
                    uv.Add(new Vector2(c.x + 0.5f, c.z + 0.5f));
                }
                t.AddRange(new[] { k, k + 3, k + 2, k, k + 2, k + 1 });
            }
            var mesh = new Mesh { name = "Follaje", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Hedge(Transform o, Vector3 min, Vector3 max)
        {
            Vector3 c = (min + max) / 2, s = max - min;
            Shape("Arbusto", o, c, Formas.Rounded(s * 0.9f, 0.12f, 0.6f), m.Grass);
            float area = 2 * (s.x * s.y + s.z * s.y) + s.x * s.z;
            Shape("Arbusto_Hojas", o, c, Leaves(Mathf.RoundToInt(area * 420f), (int)(min.x * 10 + min.z * 7), r =>
            {
                var p = new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f);
                int ax = r.Next(5);
                if (ax < 2) p.x = p.x < 0 ? -0.49f : 0.49f; else if (ax < 4) p.z = p.z < 0 ? -0.49f : 0.49f; else p.y = 0.49f;
                return Vector3.Scale(p, s);
            }, 0.085f), m.Leaves);
        }

        /// <summary>Casa vecina: una silueta con techo a dos aguas, puerta y ventanas.</summary>
        static void NeighbourHouse(Transform o, Vector3 pos, float yaw, float w, float depth, Material lit)
        {
            var g = Placed("Casa_Vecina", o, pos, yaw);
            Box("Paredes", g, new Vector3(0, 1.5f, -depth / 2), new Vector3(w, 3f, depth), m.WallDark, false);
            // Techo: dos planos inclinados
            float half = depth / 2 + 0.4f, rise = 1.7f, ang = Mathf.Atan2(rise, half) * Mathf.Rad2Deg, len = Mathf.Sqrt(half * half + rise * rise);
            foreach (float s in new[] { -1f, 1f })
                Box("Techo", g, new Vector3(0, 3f + rise / 2, -depth / 2 + s * half / 2), new Vector3(w + 0.8f, 0.12f, len), m.Bark, false).transform.localRotation = Quaternion.Euler(s * ang, 0, 0);
            Box("Puerta", g, new Vector3(w * 0.05f, 1.02f, 0.01f), new Vector3(0.95f, 2.05f, 0.06f), m.DarkWood, false);
            foreach (float wx in new[] { -w * 0.3f, w * 0.32f })
            {
                Box("Marco", g, new Vector3(wx, 1.5f, 0.01f), new Vector3(1.6f, 1.3f, 0.06f), m.Wood, false);
                Box("Vidrio_Vecino", g, new Vector3(wx, 1.5f, 0.03f), new Vector3(1.44f, 1.14f, 0.05f), wx < 0 && lit != null ? lit : m.Black, false);
                Box("Parante", g, new Vector3(wx, 1.5f, 0.05f), new Vector3(0.05f, 1.14f, 0.05f), m.Wood, false);
            }
        }

        static void BuildNeighbourhood(Transform o)
        {
            // Vereda, cordón y calle del lado de la entrada
            var asphalt = MakeMat("Asfalto", new Color(0.1f, 0.1f, 0.105f), 0.45f);
            Block("Vereda", o, new Vector3(-30, -0.14f, 16), new Vector3(40, -0.06f, 17.8f), m.Stone, false);
            Block("Cordon", o, new Vector3(-30, -0.2f, 17.8f), new Vector3(40, -0.05f, 17.95f), m.Stone, false);
            Block("Calle", o, new Vector3(-30, -0.2f, 17.95f), new Vector3(40, -0.11f, 24.5f), asphalt, false);
            Block("Cordon", o, new Vector3(-30, -0.2f, 24.5f), new Vector3(40, -0.05f, 24.65f), m.Stone, false);
            Block("Vereda", o, new Vector3(-30, -0.14f, 24.65f), new Vector3(40, -0.06f, 26.4f), m.Stone, false);

            // Farol de la calle: luz naranja para abajo, que no entra en la casa
            foreach (float fx in new[] { 3.2f, -14f, 20.5f })
            {
            Shape("Farol_Poste", o, new Vector3(fx, -0.1f, 17.3f), Formas.Lathe(new(0.001f, 0f), new(0.12f, 0f), new(0.11f, 0.3f), new(0.06f, 0.4f), new(0.045f, 4.9f), new(0.001f, 4.92f)), m.Plastic);
            Shape("Farol_Brazo", o, new Vector3(fx, 4.75f, 17.3f), Formas.Tube(0.03f, new(0, 0, 0), new(0, 0.28f, 0.2f), new(0, 0.34f, 0.7f), new(0, 0.3f, 1.1f)), m.Plastic);
            Shape("Farol_Lampara", o, new Vector3(fx, 4.98f, 18.4f), Formas.Rounded(new Vector3(0.2f, 0.1f, 0.5f), 0.04f), m.Plastic);
            Shape("Farol_Vidrio", o, new Vector3(fx, 4.93f, 18.4f), Formas.Rounded(new Vector3(0.15f, 0.05f, 0.4f), 0.02f), m.LampShade);
            }
            foreach (float x in new[] { 3.2f, -14f, 20.5f })
            {
                var lamp = new GameObject("Farol_Luz").AddComponent<Light>();
                lamp.transform.SetParent(o, false);
                lamp.transform.SetPositionAndRotation(new Vector3(x, 4.85f, 18.4f), Quaternion.Euler(90, 0, 0));
                lamp.type = LightType.Spot;
                lamp.color = new Color(1f, 0.62f, 0.28f);
                lamp.intensity = 190f;
                lamp.range = 13f;
                lamp.spotAngle = 112f;
                lamp.innerSpotAngle = 50f;
                lamp.shadows = LightShadows.None;
            }

            // Cercos del terreno y arbustos al frente
            Fence(o, new Vector3(-9f, -0.12f, -9f), new Vector3(19f, -0.12f, -9f));
            Fence(o, new Vector3(-9f, -0.12f, -9f), new Vector3(-9f, -0.12f, 15.5f));
            Fence(o, new Vector3(19f, -0.12f, -9f), new Vector3(19f, -0.12f, 15.5f));
            Hedge(o, new Vector3(-8.6f, -0.12f, 14.9f), new Vector3(6.2f, 0.75f, 15.6f));
            Hedge(o, new Vector3(8.8f, -0.12f, 14.9f), new Vector3(18.6f, 0.75f, 15.6f));
            foreach (float x in new[] { 6.45f, 8.55f })
            {
                Block("Pilar", o, new Vector3(x - 0.2f, -0.12f, 15.05f), new Vector3(x + 0.2f, 1.15f, 15.45f), m.WallDark, false);
                Shape("Pilar_Tapa", o, new Vector3(x, 1.18f, 15.25f), Formas.Rounded(new Vector3(0.48f, 0.07f, 0.48f), 0.02f), m.Stone);
            }
            Shape("Buzon", o, new Vector3(8.55f, 0.75f, 15.5f), Formas.Rounded(new Vector3(0.28f, 0.2f, 0.1f), 0.015f), m.Plastic);

            // Vecinos: enfrente y a los costados. Un par de ventanas prendidas, lejos
            var lit = MakeMat("Ventana_Vecino", new Color(0.25f, 0.18f, 0.1f), 0.3f);
            lit.EnableKeyword("_EMISSION");
            lit.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            lit.SetColor("_EmissionColor", new Color(1f, 0.62f, 0.28f) * 0.55f);
            NeighbourHouse(o, new Vector3(1.5f, -0.1f, 30f), 180, 11f, 8f, null);
            NeighbourHouse(o, new Vector3(17f, -0.1f, 30.5f), 180, 10f, 8f, lit);
            NeighbourHouse(o, new Vector3(-15f, -0.1f, 30f), 180, 12f, 8f, lit);
            NeighbourHouse(o, new Vector3(-17f, -0.1f, 3f), 90, 12f, 8f, null);
            NeighbourHouse(o, new Vector3(27f, -0.1f, 4f), 270, 12f, 8f, null);
            NeighbourHouse(o, new Vector3(6f, -0.1f, -19f), 0, 12f, 8f, lit);
            StreetAtNight(o);
        }
    }
}
