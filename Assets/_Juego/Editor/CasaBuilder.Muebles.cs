using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static JuegoDeMiedo.EditorTools.Escultura;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>Terminaciones de toda la casa (marcos, zócalos, ventanas, cortinas), baños, pieza de mamá y pasillo.</summary>
    public static partial class CasaBuilder
    {
        static Material loza, chrome, tileFloor, tileWall, tileSplash, granite, cabinet, rug, curtainLight, glassware, rubber, leather, bone, quilt, denim;

        static void FurnitureMats()
        {
            Material Tex(string name, string asset, Color tint, float meters, float normal = 1f, float smooth = 1f)
            {
                var mat = Mats.Make(name, Color.white, 0.5f);
                ModelosReales.Dress(mat, asset, tint, normal, smooth);
                m.Tiled[mat] = (meters, 0);
                return mat;
            }
            loza = Mats.Make("Loza", new Color(0.74f, 0.74f, 0.72f), 0.86f);
            chrome = Mats.Make("Cromo", new Color(0.62f, 0.63f, 0.65f), 0.8f, 0.45f);
            tileFloor = Tex("Azulejo_Piso_Bano", "Tiles040", new Color(0.62f, 0.66f, 0.68f), 1.4f);
            tileWall = Tex("Azulejo_Pared_Bano", "Tiles036", new Color(0.86f, 0.92f, 0.9f), 1.1f);
            tileSplash = Tex("Azulejo_Cocina", "Tiles133A", new Color(0.95f, 0.92f, 0.84f), 0.9f);
            granite = Tex("Granito", "Granite002A", new Color(0.42f, 0.41f, 0.4f), 0.8f);
            rug = Tex("Alfombra", "Carpet015", new Color(0.75f, 0.5f, 0.42f), 0.7f);
            leather = Tex("Cuero", "Leather026", new Color(0.62f, 0.4f, 0.27f), 0.5f, 1f, 0.75f);
            leather.SetFloat("_Cull", 0f);
            cabinet = Mats.Make("Mueble_Cocina", new Color(0.66f, 0.64f, 0.56f), 0.42f);
            curtainLight = Tex("Cortina_Clara", "Fabric061", new Color(0.78f, 0.74f, 0.66f), 0.4f);
            curtainLight.SetFloat("_Cull", 0f);
            quilt = Tex("Cubrecama_Mama", "Fabric030", new Color(0.72f, 0.5f, 0.5f), 0.5f);
            quilt.SetFloat("_Cull", 0f);
            denim = Tex("Jean", "Fabric030", new Color(0.3f, 0.42f, 0.78f), 0.22f);
            denim.SetFloat("_Cull", 0f);
            glassware = ModelosReales.Glass();
            rubber = Mats.Make("Goma_Negra", new Color(0.02f, 0.02f, 0.02f), 0.25f);
            bone = Mats.Make("Plastico_Blanco", new Color(0.82f, 0.81f, 0.77f), 0.6f);
        }

        // =====================================================================
        // Terminaciones
        // =====================================================================

        /// <summary>Marco de una abertura en una pared a lo largo de X (o de Z si alongX es falso), de los dos lados.</summary>
        static void Frame(Transform g, bool alongX, float fixedCoord, float a, float b, float y, float h)
        {
            const float w = 0.07f, th = 0.018f;
            void B(float s0, float s1, float y0, float y1, float c0, float c1)
            {
                if (alongX) Block("Contramarco", g, new Vector3(s0, y0, c0), new Vector3(s1, y1, c1), m.Wood, false);
                else Block("Contramarco", g, new Vector3(c0, y0, s0), new Vector3(c1, y1, s1), m.Wood, false);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                float ca = fixedCoord + side * T / 2, cb = ca + side * th;
                float c0 = Mathf.Min(ca, cb), c1 = Mathf.Max(ca, cb);
                B(a - w, a + 0.004f, y, y + h + w, c0, c1);
                B(b - 0.004f, b + w, y, y + h + w, c0, c1);
                B(a + 0.004f, b - 0.004f, y + h - 0.004f, y + h + w, c0, c1);
            }
            float m0 = fixedCoord - T / 2 - 0.001f, m1 = fixedCoord + T / 2 + 0.001f;
            B(a - 0.002f, a + 0.01f, y, y + h, m0, m1);
            B(b - 0.01f, b + 0.002f, y, y + h, m0, m1);
            B(a, b, y + h - 0.01f, y + h + 0.002f, m0, m1);
        }

        /// <summary>Zócalo pegado a una pared: "at" es la cara de la pared y "dir" para qué lado sale. Los tramos van de a pares.</summary>
        static void Skirting(Transform g, bool alongX, float at, float dir, float y, params float[] spans)
        {
            float c0 = Mathf.Min(at, at + dir * 0.014f), c1 = Mathf.Max(at, at + dir * 0.014f);
            for (int i = 0; i + 1 < spans.Length; i += 2)
                if (alongX) Block("Zocalo", g, new Vector3(spans[i], y, c0), new Vector3(spans[i + 1], y + 0.08f, c1), m.DarkWood, false);
                else Block("Zocalo", g, new Vector3(c0, y, spans[i]), new Vector3(c1, y + 0.08f, spans[i + 1]), m.DarkWood, false);
        }

        /// <summary>Ventana fija con marco, parante y vidrio. "inner" es la cara de adentro de la pared; "dir" apunta hacia adentro.</summary>
        static Transform Window(Transform g, bool alongX, float inner, float dir, float a, float b, float y0, float y1, bool opens = false)
        {
            var w = Group("Ventana", g);
            GameObject B(string name, float s0, float s1, float u0, float u1, float c0, float c1, Material mat)
            {
                float lo = Mathf.Min(inner + dir * c0, inner + dir * c1), hi = Mathf.Max(inner + dir * c0, inner + dir * c1);
                return alongX ? Block(name, w, new Vector3(s0, u0, lo), new Vector3(s1, u1, hi), mat, false) : Block(name, w, new Vector3(lo, u0, s0), new Vector3(hi, u1, s1), mat, false);
            }
            const float f = 0.045f;
            float mid = (a + b) / 2;
            B("Marco_Abajo", a, b, y0, y0 + f, -0.09f, -0.03f, m.Wood);
            B("Marco_Arriba", a, b, y1 - f, y1, -0.09f, -0.03f, m.Wood);
            B("Marco_Lado", a, a + f, y0 + f, y1 - f, -0.09f, -0.03f, m.Wood);
            B("Marco_Lado", b - f, b, y0 + f, y1 - f, -0.09f, -0.03f, m.Wood);
            if (!opens) B("Parante", mid - 0.03f, mid + 0.03f, y0 + f, y1 - f, -0.085f, -0.035f, m.Wood);
            B("Repisa", a - 0.05f, b + 0.05f, y0 - 0.03f, y0 + 0.002f, -0.1f, 0.045f, m.Wood);
            B("Contramarco", a - 0.06f, a, y0 + 0.002f, y1 + 0.06f, 0f, 0.016f, m.Wood);
            B("Contramarco", b, b + 0.06f, y0 + 0.002f, y1 + 0.06f, 0f, 0.016f, m.Wood);
            B("Contramarco", a, b, y1, y1 + 0.06f, 0f, 0.016f, m.Wood);
            if (!opens) B("Vidrio_Fijo", a, b, y0, y1, -0.062f, -0.058f, ModelosReales.Glass()).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            float cc = inner - dir * 0.06f;
            Solid(w, alongX ? new Vector3(mid, (y0 + y1) / 2, cc) : new Vector3(cc, (y0 + y1) / 2, mid), alongX ? new Vector3(b - a, y1 - y0, 0.05f) : new Vector3(0.05f, y1 - y0, b - a));
            return w;
        }

        /// <summary>Par de cortinas recogidas a los costados, con su barral.</summary>
        static void Drapes(Transform g, bool alongX, float inner, float dir, float a, float b, float top, float bottom, Material mat, float gather = 0.3f)
        {
            float c = inner + dir * 0.075f;
            Vector3 V(float s, float y) => alongX ? new Vector3(s, y, c) : new Vector3(c, y, s);
            float len = b - a + 0.5f;
            var rod = Cyl("Barral", g, V((a + b) / 2, top + 0.02f), 0.022f, len, chrome);
            rod.transform.rotation = alongX ? Quaternion.Euler(0, 0, 90) : Quaternion.Euler(90, 0, 0);
            foreach (float e in new[] { -1f, 1f }) Sphere("Remate", g, V((a + b) / 2 + e * len / 2, top + 0.02f), Vector3.one * 0.045f, chrome);
            var cloth = Formas.HangingCloth(6, 1.6f, 4f);
            foreach (float s in new[] { a - 0.22f + gather / 2, b + 0.22f - gather / 2 })
            {
                var go = Shape("Cortina_Fija", g, V(s, (top + bottom) / 2), cloth, mat);
                go.transform.localRotation = Quaternion.Euler(0, alongX ? (dir > 0 ? 270 : 90) : (dir > 0 ? 0 : 180), 0);
                go.transform.localScale = new Vector3(0.1f, top - bottom, gather);
            }
        }

        static void Plafon(string name, Transform g, Vector3 ceiling, out Renderer bulb)
        {
            Shape(name + "_Base", g, ceiling, Formas.Lathe(new(0.001f, -0.028f), new(0.15f, -0.028f), new(0.16f, -0.02f), new(0.16f, 0f), new(0.001f, 0.001f)), chrome);
            var go = Shape(name, g, ceiling, Formas.Lathe(new(0.001f, -0.1f), new(0.05f, -0.097f), new(0.1f, -0.08f), new(0.135f, -0.052f), new(0.145f, -0.026f), new(0.001f, -0.025f)), m.Bulb);
            bulb = go.GetComponent<Renderer>();
            bulb.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Renderer HangingLamp(Transform g, float x, float z, float ceiling, float scale)
        {
            var lamp = ModelosReales.Place("modern_ceiling_lamp_01", "1k", g, new Vector3(x, ceiling - 1.173f * scale, z), 0, Vector3.one * scale);
            ModelosReales.Swap(lamp, "modern_ceiling_globe", m.Bulb);
            ModelosReales.Swap(lamp, "modern_ceiling_lamp_01_glass", m.Bulb);
            var r = lamp.GetComponentInChildren<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        static void Picture(Transform g, int kind, Vector3 pos, float yaw, float scale)
        {
            string n = "hanging_picture_frame_0" + kind;
            var go = ModelosReales.Place(n, "1k", g, pos, yaw, Vector3.one * scale);
            ModelosReales.Swap(go, n + "_glass", ModelosReales.Glass());
        }

        static GameObject Standing(Transform g, int kind, Vector3 pos, float yaw, float scale)
        {
            string n = "standing_picture_frame_0" + kind;
            var go = ModelosReales.Place(n, "1k", g, pos, yaw, Vector3.one * scale);
            ModelosReales.Swap(go, n + "_glass", ModelosReales.Glass());
            return go;
        }

        static Faucet Tap(Transform g, Vector3 pos, float height, float reach, float fall = 0.2f, bool usable = false)
        {
            var knobs = new List<Transform>();
            var t = Group("Griferia", g);
            t.localPosition = pos;
            Shape("Base", t, Vector3.zero, Formas.Lathe(new(0.001f, 0f), new(0.026f, 0f), new(0.026f, 0.008f), new(0.016f, 0.018f), new(0.015f, 0.05f), new(0.001f, 0.051f)), chrome);
            Shape("Pico", t, Vector3.zero, Formas.Tube(0.0095f, new(0, 0.03f, 0), new(0, height * 0.7f, 0), new(0, height, reach * 0.3f), new(0, height * 0.97f, reach * 0.75f), new(0, height * 0.72f, reach)), chrome);
            foreach (float s in new[] { -1f, 1f })
            {
                var k = Group("Llave_Giro", t);
                k.localPosition = new Vector3(s * 0.075f, 0, 0);
                knobs.Add(k);
                Shape("Cruz", k, new Vector3(0, 0.043f, 0), Formas.Rounded(new Vector3(0.062f, 0.01f, 0.011f), 0.004f), chrome);
                Shape("Cruz", k, new Vector3(0, 0.043f, 0), Formas.Rounded(new Vector3(0.011f, 0.01f, 0.062f), 0.004f), chrome);
                Shape("Llave", k, Vector3.zero, Formas.Lathe(new(0.001f, 0f), new(0.02f, 0f), new(0.012f, 0.012f), new(0.012f, 0.028f), new(0.022f, 0.034f), new(0.022f, 0.05f), new(0.001f, 0.054f)), chrome);
                Sphere("Tapita", k, new Vector3(0, 0.054f, 0), new Vector3(0.016f, 0.005f, 0.016f), s < 0 ? m.Towel : m.Curtain);
            }
            // El chorro: un hilo de agua que se afina al caer
            var spout = Group("Boca", t);
            spout.localPosition = new Vector3(0, height * 0.72f, reach);
            var stream = Shape("Chorro", spout, Vector3.zero, Formas.Lathe(new(0.0035f, -fall), new(0.004f, -fall * 0.6f), new(0.0052f, -fall * 0.15f), new(0.0068f, 0f)), m.Glass);
            stream.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var f = t.gameObject.AddComponent<Faucet>();
            f.knobs = knobs.ToArray();
            f.stream = stream.transform;
            f.usable = usable;
            if (usable)
            {
                var col = t.gameObject.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0, 0.07f, reach * 0.5f);
                col.size = new Vector3(0.26f, 0.2f, reach + 0.1f);
            }
            return f;
        }

        /// <summary>Puerta o cajón de un mueble: un frente con su tirador. Mira hacia +Z local.</summary>
        static void Front(Transform g, Vector3 center, float w, float h, Material mat, float knobX, float knobY)
        {
            Shape("Frente", g, center, Formas.Rounded(new Vector3(w - 0.008f, h - 0.008f, 0.02f), 0.005f, 1f), mat);
            if (w > 0.2f && h > 0.25f) Shape("Panel", g, center + new Vector3(0, 0, 0.006f), Formas.Rounded(new Vector3(w - 0.12f, h - 0.12f, 0.016f), 0.006f, 1f), mat);
            Shape("Tirador", g, center + new Vector3(knobX, knobY, 0.018f), Formas.Rounded(new Vector3(h < 0.25f ? 0.1f : 0.012f, h < 0.25f ? 0.012f : 0.1f, 0.026f), 0.005f), chrome);
        }

        static Renderer TableLamp(Transform g, Vector3 pos, float scale, bool lit = false)
        {
            var t = Group("Velador", g);
            t.position = pos;
            t.localScale = Vector3.one * scale;
            Shape("Base", t, Vector3.zero, Formas.Lathe(new(0.001f, 0f), new(0.075f, 0f), new(0.078f, 0.012f), new(0.05f, 0.022f), new(0.02f, 0.035f), new(0.015f, 0.08f), new(0.028f, 0.11f), new(0.03f, 0.14f), new(0.014f, 0.19f), new(0.012f, 0.26f), new(0.001f, 0.265f)), m.DarkWood);
            var shade = Shape("Pantalla", t, Vector3.zero, Formas.Lathe(new(0.13f, 0.24f), new(0.132f, 0.245f), new(0.085f, 0.42f), new(0.083f, 0.425f)), lit ? m.LampShade : curtainLight).GetComponent<Renderer>();
            if (lit) shade.shadowCastingMode = ShadowCastingMode.Off;
            return shade;
        }

        // =====================================================================
        // Baños
        // =====================================================================

        static float ToiletBowl(Vector3 p, bool open)
        {
            float d = Oval(p, new Vector3(0, 0.12f, 0.29f), 0.105f, 0.2f, 0.12f, 0.03f);
            d = Union(d, Ellipsoid(p, new Vector3(0, 0.36f, 0.4f), new Vector3(0.185f, 0.23f, 0.245f)), 0.09f);
            d = Union(d, RoundBox(p, new Vector3(0, 0.31f, 0.13f), new Vector3(0.26f, 0.18f, 0.22f), 0.05f), 0.06f);
            d = Cut(d, 0.395f - p.y, 0.02f);
            if (open) d = Cut(d, Ellipsoid(p, new Vector3(0, 0.42f, 0.41f), new Vector3(0.14f, 0.2f, 0.19f)), 0.025f);
            return d;
        }

        static Transform Placed(string name, Transform parent, Vector3 pos, float yaw)
        {
            var g = Group(name, parent);
            g.position = pos;
            g.rotation = Quaternion.Euler(0, yaw, 0);
            return g;
        }

        static void Toilet(Transform parent, Vector3 pos, float yaw)
        {
            var g = Placed("Inodoro", parent, pos, yaw);
            Shape("Taza", g, Vector3.zero, Save("Inodoro_Taza", new Vector3(-0.21f, -0.01f, -0.01f), new Vector3(0.21f, 0.42f, 0.67f), 0.011f, p => ToiletBowl(p, false)), loza);
            Shape("Tanque", g, Vector3.zero, Save("Inodoro_Tanque", new Vector3(-0.23f, 0.34f, -0.01f), new Vector3(0.23f, 0.82f, 0.22f), 0.01f, p =>
                Mathf.Min(RoundBox(p, new Vector3(0, 0.565f, 0.1f), new Vector3(0.37f - (0.75f - p.y) * 0.08f, 0.39f, 0.17f), 0.035f), RoundBox(p, new Vector3(0, 0.775f, 0.102f), new Vector3(0.4f, 0.035f, 0.19f), 0.014f))), loza);
            Shape("Tapa", g, Vector3.zero, Save("Inodoro_Tapa", new Vector3(-0.21f, 0.38f, 0.16f), new Vector3(0.21f, 0.46f, 0.67f), 0.006f, p =>
                Mathf.Min(Oval(p, new Vector3(0, 0.407f, 0.415f), 0.188f, 0.24f, 0.0095f, 0.008f), Oval(p, new Vector3(0, 0.431f, 0.413f), 0.185f, 0.236f, 0.011f, 0.01f))), bone);
            Shape("Boton", g, new Vector3(0, 0.792f, 0.1f), Cup(new(0.001f, 0.008f), new(0.02f, 0.007f), new(0.022f, 0.004f), new(0.027f, 0.003f), new(0.028f, 0f), new(0.001f, 0f)), chrome);
            var flush = Group("Tirar_La_Cadena", g);
            flush.localPosition = new Vector3(0, 0.78f, 0.1f);
            var fc = flush.gameObject.AddComponent<BoxCollider>();
            fc.isTrigger = true; fc.size = new Vector3(0.3f, 0.14f, 0.24f);
            var sp = flush.gameObject.AddComponent<SoundProp>();
            sp.prompt = "Tirar la cadena"; sp.clip = "cisterna"; sp.volume = 0.5f; sp.wait = 6f;
            sp.part = g.Find("Boton"); sp.push = new Vector3(0, -0.006f, 0);
            Solid(g, new Vector3(0, 0.2f, 0.36f), new Vector3(0.36f, 0.44f, 0.58f));
            Solid(g, new Vector3(0, 0.6f, 0.1f), new Vector3(0.4f, 0.4f, 0.19f));
        }

        static void Bidet(Transform parent, Vector3 pos, float yaw)
        {
            var g = Placed("Bidet", parent, pos, yaw);
            Shape("Taza", g, Vector3.zero, Save("Bidet_Taza", new Vector3(-0.21f, -0.01f, -0.01f), new Vector3(0.21f, 0.42f, 0.67f), 0.01f, p => ToiletBowl(p, true)), loza);
            Tap(g, new Vector3(0, 0.39f, 0.13f), 0.09f, 0.1f);
            Solid(g, new Vector3(0, 0.2f, 0.34f), new Vector3(0.36f, 0.42f, 0.6f));
        }

        static void Sink(Transform parent, Vector3 pos, float yaw)
        {
            var g = Placed("Bacha", parent, pos, yaw);
            Shape("Pileta", g, Vector3.zero, Save("Bacha_Pileta", new Vector3(-0.31f, 0.6f, -0.01f), new Vector3(0.31f, 0.9f, 0.5f), 0.009f, p =>
            {
                float d = RoundBox(p, new Vector3(0, 0.83f, 0.1f), new Vector3(0.56f, 0.085f, 0.19f), 0.03f);
                d = Union(d, Oval(p, new Vector3(0, 0.83f, 0.235f), 0.28f, 0.235f, 0.042f, 0.025f), 0.03f);
                d = Union(d, Ellipsoid(p, new Vector3(0, 0.82f, 0.22f), new Vector3(0.22f, 0.17f, 0.19f)), 0.05f);
                d = Mathf.Max(d, p.y - 0.872f);
                return Cut(d, Ellipsoid(p, new Vector3(0, 0.885f, 0.275f), new Vector3(0.205f, 0.145f, 0.15f)), 0.018f);
            }), loza);
            Shape("Pie", g, Vector3.zero, Save("Bacha_Pie", new Vector3(-0.15f, -0.01f, 0.02f), new Vector3(0.15f, 0.76f, 0.32f), 0.012f, p =>
            {
                float extra = 0.045f * Mathf.Exp(-p.y * 9f) + 0.03f * Mathf.Clamp01((p.y - 0.5f) * 4f);
                return Oval(p, new Vector3(0, 0.36f, 0.16f), 0.075f + extra, 0.07f + extra, 0.37f, 0.01f);
            }), loza);
            Tap(g, new Vector3(0, 0.868f, 0.07f), 0.13f, 0.13f, 0.19f, true);
            Solid(g, new Vector3(0, 0.44f, 0.23f), new Vector3(0.54f, 0.88f, 0.46f));
        }

        static void Tub(Transform parent, Vector3 min, float length, float depth)
        {
            var g = Placed("Banera", parent, min, 0);
            Vector3 c = new(length / 2, 0.28f, depth / 2);
            Shape("Banera", g, Vector3.zero, Save("Banera", new Vector3(-0.02f, -0.02f, -0.02f), new Vector3(length + 0.02f, 0.6f, depth + 0.03f), 0.016f, p =>
            {
                float d = RoundBox(p, c, new Vector3(length, 0.56f, depth), 0.03f);
                d = Union(d, RoundBox(p, new Vector3(c.x, 0.545f, depth - 0.02f), new Vector3(length, 0.035f, 0.06f), 0.016f), 0.01f);
                float slope = Mathf.Clamp01((0.56f - p.y) / 0.45f);
                float inner = RoundBox(p, new Vector3(c.x - slope * 0.03f, 0.42f, c.z), new Vector3(length - 0.15f - slope * 0.16f, 0.66f, depth - 0.15f - slope * 0.08f), 0.17f);
                return Cut(d, inner, 0.04f);
            }), loza);
            Solid(g, c, new Vector3(length, 0.56f, depth));
        }

        /// <summary>Espejo que refleja de verdad. Mira hacia -X local.</summary>
        static void RealMirror(Transform parent, Vector3 pos, float yaw, float w, float h, string name)
        {
            var mirror = Placed(name, parent, pos, yaw);
            Box("Fondo", mirror, new Vector3(0.008f, 0, 0), new Vector3(0.014f, h + 0.05f, w + 0.05f), m.DarkWood, false);
            foreach (float s in new[] { -1f, 1f })
            {
                Shape("Marco", mirror, new Vector3(-0.004f, 0, s * (w / 2 + 0.012f)), Formas.Rounded(new Vector3(0.026f, h + 0.06f, 0.032f), 0.008f, 1.2f), m.DarkWood);
                Shape("Marco", mirror, new Vector3(-0.004f, s * (h / 2 + 0.012f), 0), Formas.Rounded(new Vector3(0.026f, 0.032f, w + 0.06f), 0.008f, 1.2f), m.DarkWood);
            }
            var mesh = new Mesh { name = name + "_Vidrio" };
            mesh.vertices = new[] { new Vector3(0, -h / 2, -w / 2), new Vector3(0, -h / 2, w / 2), new Vector3(0, h / 2, w / 2), new Vector3(0, h / 2, -w / 2) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var view = Shape(name + "_Vidrio", mirror, new Vector3(-0.002f, 0, 0), mesh, m.Mirror).AddComponent<MirrorView>();
            view.width = w; view.height = h; view.depth = 2f;
        }

        static void TileRoom(Transform g, float x0, float x1, float z0, float z1, float top, float doorA, float doorB)
        {
            const float t = 0.01f;
            Block("Piso_Azulejo", g, new Vector3(x0, UP - 0.01f, z0), new Vector3(x1, UP + 0.006f, z1), tileFloor, false);
            void Wall(float ax, float az, float bx, float bz)
            {
                if (bx - ax < 0.005f) return;
                Block("Azulejo", g, new Vector3(ax, UP, az), new Vector3(bx, UP + top, bz), tileWall, false);
                float e = 0.006f;
                Block("Guarda", g, new Vector3(ax - e, UP + top, az - e), new Vector3(bx + e, UP + top + 0.03f, bz + e), granite, false);
            }
            Wall(x0, z0, x1, z0 + t);
            Wall(x0, z0 + t, x0 + t, z1 - t);
            Wall(x1 - t, z0 + t, x1, z1 - t);
            Wall(x0, z1 - t, doorA - 0.07f, z1);
            Wall(doorB + 0.07f, z1 - t, x1, z1);
        }

        static void BuildBathrooms(CasaRefs r, Transform g)
        {
            const float x0 = 3.6f + T / 2, x1 = 5.6f - T / 2, zN = 4f - T / 2;
            const float y = UP + 0.004f;
            var bath = Group("Bano", g);
            TileRoom(bath, x0, x1, 0f, zN, 1.75f, 4.2f, 5.0f);
            Tub(bath, new Vector3(x0 + 0.012f, y, 0.012f), x1 - x0 - 0.024f, 0.74f);
            var taps = Placed("Griferia_Banera", bath, new Vector3(x1 - 0.012f, UP + 0.72f, 0.38f), 270);
            Shape("Pico", taps, Vector3.zero, Formas.Tube(0.017f, new(0, 0, 0), new(0, 0, 0.07f), new(0, -0.01f, 0.13f), new(0, -0.045f, 0.145f)), chrome);
            foreach (float s in new[] { -0.1f, 0.1f })
                Shape("Llave", taps, new Vector3(s, 0.03f, 0), Formas.Lathe(new(0.001f, 0f), new(0.03f, 0f), new(0.016f, 0.012f), new(0.016f, 0.03f), new(0.028f, 0.036f), new(0.026f, 0.058f), new(0.001f, 0.06f)), chrome, new Vector3(90, 0, 0));
            Shape("Cano_Ducha", taps, Vector3.zero, Formas.Tube(0.011f, new(0, 0.05f, 0.012f), new(0, 0.8f, 0.012f), new(0, 1.26f, 0.012f), new(0, 1.36f, 0.09f), new(0, 1.34f, 0.2f), new(0, 1.3f, 0.24f)), chrome);
            Shape("Flor_Ducha", taps, new Vector3(0, 1.27f, 0.255f), Formas.Lathe(new(0.001f, -0.012f), new(0.062f, -0.012f), new(0.065f, -0.004f), new(0.035f, 0.016f), new(0.012f, 0.04f), new(0.001f, 0.042f)), chrome, new Vector3(-22, 0, 0));
            // Cortina de baño a medio correr
            var rod = Cyl("Barral_Bano", bath, new Vector3((x0 + x1) / 2, UP + 2.0f, 0.74f), 0.022f, x1 - x0, chrome);
            rod.transform.rotation = Quaternion.Euler(0, 0, 90);
            var shower = Shape("Cortina_Bano", bath, new Vector3(x0 + 0.46f, UP + 1.17f, 0.79f), Formas.HangingCloth(8, 2.4f, 4f), curtainLight, new Vector3(0, 270, 0));
            shower.transform.localScale = new Vector3(0.09f, 1.64f, 0.84f);
            // Uno al lado del otro en la pared este: inodoro y bidet. Enfrente, la bacha con su espejo
            Toilet(bath, new Vector3(x1 - 0.012f, y, 2.35f), 270);
            Bidet(bath, new Vector3(x1 - 0.012f, y, 1.55f), 270);
            Sink(bath, new Vector3(x0 + 0.012f, y, 1.95f), 90);
            RealMirror(bath, new Vector3(x0 + 0.024f, UP + 1.5f, 1.95f), 180, 0.5f, 0.66f, "Espejo_Bano");
            Block("Estante", bath, new Vector3(x0 + 0.01f, UP + 1.07f, 1.68f), new Vector3(x0 + 0.12f, UP + 1.078f, 2.22f), m.White, false);
            foreach (float zz in new[] { 1.74f, 2.16f }) Block("Soporte", bath, new Vector3(x0 + 0.01f, UP + 1.055f, zz - 0.008f), new Vector3(x0 + 0.1f, UP + 1.07f, zz + 0.008f), chrome, false);
            var cupPos = new Vector3(x0 + 0.066f, UP + 1.078f, 2.1f);
            Shape("Vaso_Cepillos", bath, cupPos, Cup(new(0.001f, 0.004f), new(0.029f, 0.004f), new(0.034f, 0.095f), new(0.037f, 0.095f), new(0.032f, 0f), new(0.001f, 0f)), m.Towel);
            Shape("Cepillo", bath, cupPos, Formas.Tube(0.0042f, new(0, 0.006f, 0), new(0.02f, 0.07f, 0.02f), new(0.03f, 0.16f, 0.03f), new(0.033f, 0.185f, 0.033f)), m.Curtain);
            Shape("Cepillo", bath, cupPos, Formas.Tube(0.0042f, new(0, 0.006f, 0), new(-0.01f, 0.07f, -0.024f), new(-0.015f, 0.16f, -0.036f), new(-0.017f, 0.185f, -0.04f)), m.Clothes);
            Shape("Jabon", bath, new Vector3(x0 + 0.1f, UP + 0.887f, 2.16f), Formas.Rounded(new Vector3(0.05f, 0.022f, 0.08f), 0.01f), m.Towel, new Vector3(0, 12, 0));
            // Toallero, papel higiénico, destapador y canasto de la ropa
            Shape("Toallero", bath, new Vector3(x0 + 0.01f, UP + 1.3f, 2.95f), Formas.Tube(0.008f, new(0, 0, -0.27f), new(0.055f, 0, -0.265f), new(0.065f, 0, -0.24f), new(0.065f, 0, 0.24f), new(0.055f, 0, 0.265f), new(0, 0, 0.27f)), chrome);
            Shape("Toalla_Bano", bath, new Vector3(x0 + 0.078f, UP + 1.02f, 2.97f), Formas.HangingCloth(2, 1.1f, 1.4f, 0.6f), m.Towel).transform.localScale = new Vector3(0.045f, 0.58f, 0.36f);
            Shape("Portarrollo", bath, new Vector3(x1 - 0.012f, UP + 0.72f, 2.78f), Formas.Tube(0.006f, new(0, 0, 0), new(-0.05f, 0, 0), new(-0.06f, -0.005f, -0.01f), new(-0.06f, -0.005f, -0.14f)), chrome);
            Shape("Rollo", bath, new Vector3(x1 - 0.072f, UP + 0.713f, 2.70f), Formas.Lathe(new(0.02f, -0.05f), new(0.052f, -0.05f), new(0.053f, 0f), new(0.052f, 0.05f), new(0.02f, 0.05f)), m.Socks, new Vector3(90, 0, 0));
            ModelosReales.Place("plunger", "1k", bath, new Vector3(x1 - 0.13f, UP + 0.006f, 1.95f), 0, Vector3.one);
            ModelosReales.Place("wicker_basket_02", "1k", bath, new Vector3(x0 + 0.26f, UP + 0.006f, 3.55f), 60, Vector3.one * 1.5f);
            Solid(bath, new Vector3(x0 + 0.22f, UP + 0.16f, 3.55f), new Vector3(0.36f, 0.32f, 0.4f));
            ModelosReales.Place("rubber_duck_toy", "1k", bath, new Vector3(x0 + 1.25f, UP + 0.563f, 0.06f), 20, Vector3.one * 0.32f);
            ModelosReales.Place("multi_cleaner_bottle", "1k", bath, new Vector3(x1 - 0.08f, UP + 0.563f, 0.7f), 20, Vector3.one * 0.85f);
            Block("Alfombrita", bath, new Vector3(4.3f, UP + 0.006f, 0.84f), new Vector3(4.82f, UP + 0.018f, 1.24f), curtainLight, false);

            Plafon("Foco_Bano", bath, new Vector3(4.6f, UP + CH, 2f), out var bulb);
            var light = PointLight("Luz_Bano", new Vector3(4.6f, UP + CH - 0.3f, 2f), new Color(0.95f, 0.97f, 1f), 1.8f, 5f, true, bath);
            r.bathSwitch = Switch("Llave_Bano", new Vector3(3.95f, UP + 1.3f, 4f + T / 2 + 0.02f), "el baño", new[] { light }, new[] { bulb });
            FillLight("Relleno_Bano", new Vector3(4.6f, UP + 2.4f, 2f), new Color(0.6f, 0.65f, 0.8f), 0.4f, 4f, bath);

            // Baño de mamá
            const float s0 = 8.2f + T / 2;
            var suite = Group("Bano_Mama", g);
            TileRoom(suite, s0, 10f, 0f, 1.8f - T / 2, 1.75f, 8.4f, 9.2f);
            Toilet(suite, new Vector3(9.62f, y, 0.012f), 0);
            Sink(suite, new Vector3(s0 + 0.012f, y, 0.55f), 90);
            RealMirror(suite, new Vector3(s0 + 0.024f, UP + 1.5f, 0.55f), 180, 0.44f, 0.6f, "Espejo_Suite");
            Shape("Toallero", suite, new Vector3(9.99f, UP + 1.25f, 1.15f), Formas.Tube(0.008f, new(0, 0, -0.22f), new(-0.055f, 0, -0.215f), new(-0.065f, 0, -0.19f), new(-0.065f, 0, 0.19f), new(-0.055f, 0, 0.215f), new(0, 0, 0.22f)), chrome);
            Shape("Toalla_Mama", suite, new Vector3(9.912f, UP + 1.0f, 1.15f), Formas.HangingCloth(2, 1.1f, 1.4f, 0.6f), curtainLight, new Vector3(0, 180, 0)).transform.localScale = new Vector3(0.045f, 0.54f, 0.32f);
            FillLight("Relleno_Suite", new Vector3(9.1f, UP + 2.2f, 0.9f), new Color(0.55f, 0.62f, 0.85f), 0.35f, 3f, suite);
        }

        // =====================================================================
        // Pieza de mamá
        // =====================================================================

        static void BuildMomRoom(CasaRefs r, Transform g)
        {
            var mom = Group("Pieza_Mama", g);
            const float x0 = 5.6f + T / 2;
            // Cama de dos plazas, cabecera contra la pared del baño
            var bed = Placed("Cama_Mama", mom, new Vector3(6.68f, UP, 2.65f), 90);
            foreach (float sx in new[] { -0.76f, 0.76f })
            {
                Box("Larguero", bed, new Vector3(sx, 0.32f, 0), new Vector3(0.04f, 0.18f, 1.95f), m.DarkWood, false);
                foreach (float sz in new[] { -0.95f, 0.95f }) Box("Pata", bed, new Vector3(sx, 0.2f, sz), new Vector3(0.07f, 0.4f, 0.07f), m.DarkWood, false);
            }
            Shape("Colchon", bed, new Vector3(0, 0.5f, 0), Formas.Rounded(new Vector3(1.48f, 0.23f, 1.92f), 0.05f, 0.5f), m.Sheet);
            Shape("Cubrecama", bed, Vector3.zero, Formas.Blanket(0.782f, -0.4f, 0.965f, 0.622f, 0.3f, 0.5f), quilt);
            Shape("Sabana_Doblada", bed, Vector3.zero, Formas.Blanket(0.782f, -0.46f, -0.2f, 0.622f, 0.24f, 0.25f, 0.022f), m.Sheet);
            foreach (float sx in new[] { -0.37f, 0.37f })
                Shape("Almohada", bed, new Vector3(sx, 0.69f, -0.73f), Formas.Pillow(new Vector3(0.64f, 0.18f, 0.4f), 0.25f), m.Pillow, new Vector3(-4f, sx * 8f, 0));
            Box("Respaldo", bed, new Vector3(0, 0.66f, -0.985f), new Vector3(1.58f, 0.95f, 0.04f), m.DarkWood, false);
            foreach (float sx in new[] { -0.52f, 0f, 0.52f }) Shape("Tablero", bed, new Vector3(sx, 0.85f, -0.965f), Formas.Rounded(new Vector3(0.46f, 0.42f, 0.03f), 0.012f, 1.2f), m.DarkWood);
            Shape("Respaldo_Borde", bed, new Vector3(0, 1.16f, -0.975f), Formas.Rounded(new Vector3(1.66f, 0.07f, 0.08f), 0.028f, 1.2f), m.DarkWood);
            Box("Piecero", bed, new Vector3(0, 0.38f, 0.985f), new Vector3(1.58f, 0.38f, 0.035f), m.DarkWood, false);
            Shape("Piecero_Borde", bed, new Vector3(0, 0.58f, 0.985f), Formas.Rounded(new Vector3(1.62f, 0.05f, 0.06f), 0.02f, 1.2f), m.DarkWood);
            Solid(bed, new Vector3(0, 0.31f, 0), new Vector3(1.6f, 0.62f, 2.0f));
            Solid(bed, new Vector3(0, 0.6f, -0.98f), new Vector3(1.6f, 1.2f, 0.05f));
            // Punto de los pies: el cuerpo acostado se estira hacia el respaldo (oeste), boca arriba
            r.momBedPoint = Point("Mama_Acostada", new Vector3(7.45f, UP + 0.8f, 3.02f), 90f, mom);
            r.momBathPoint = Point("Mama_Sale_Del_Bano", new Vector3(8.8f, UP, 2.3f), 0, mom);

            foreach (float z in new[] { 1.5f, 3.68f })
            {
                ModelosReales.Place("side_table_01", "1k", mom, new Vector3(x0 + 0.24f, UP, z), 90, new Vector3(0.85f, 1f, 1f));
                Solid(mom, new Vector3(x0 + 0.24f, UP + 0.27f, z), new Vector3(0.46f, 0.54f, 0.48f));
                TableLamp(mom, new Vector3(x0 + 0.19f, UP + 0.548f, z + (z < 2 ? -0.08f : 0.07f)), 0.95f);
            }
            var alarm = ModelosReales.Place("alarm_clock_01", "1k", mom, new Vector3(x0 + 0.33f, UP + 0.548f, 3.55f), 105, Vector3.one * 0.85f);
            ModelosReales.Swap(alarm, "alarm_clock_01_glass", ModelosReales.Glass());
            ModelosReales.Place("wicker_basket_01", "1k", mom, new Vector3(x0 + 0.24f, UP + 0.22f, 1.5f), 90, Vector3.one);
            Standing(mom, 1, new Vector3(x0 + 0.33f, UP + 0.548f, 1.62f), 70, 0.8f);

            // Cómoda en el rincón, con sus cosas
            ModelosReales.Place("painted_wooden_cabinet", "1k", mom, new Vector3(6.17f, UP, 0.26f), 0, new Vector3(0.82f, 0.8f, 0.82f));
            Solid(mom, new Vector3(6.17f, UP + 0.47f, 0.27f), new Vector3(0.98f, 0.94f, 0.5f));
            ModelosReales.Place("ceramic_vase_01", "1k", mom, new Vector3(5.86f, UP + 0.943f, 0.2f), 30, Vector3.one * 0.7f);
            ModelosReales.Place("potted_plant_04", "1k", mom, new Vector3(6.45f, UP + 0.943f, 0.22f), 80, Vector3.one * 0.8f);
            Shape("Perfume", mom, new Vector3(6.08f, UP + 0.943f, 0.28f), Formas.Lathe(new(0.001f, 0f), new(0.026f, 0f), new(0.03f, 0.02f), new(0.024f, 0.06f), new(0.009f, 0.068f), new(0.009f, 0.078f), new(0.014f, 0.08f), new(0.013f, 0.1f), new(0.001f, 0.102f)), leather);
            Shape("Crema", mom, new Vector3(6.19f, UP + 0.943f, 0.3f), Formas.Lathe(new(0.001f, 0f), new(0.032f, 0f), new(0.034f, 0.03f), new(0.035f, 0.032f), new(0.035f, 0.048f), new(0.001f, 0.05f)), bone);

            // Placard contra la pared este, lejos de la puerta
            var ward = Placed("Placard", mom, new Vector3(9.99f, UP, 2.48f), 270);
            Box("Cuerpo", ward, new Vector3(0, 1.135f, 0.28f), new Vector3(1.04f, 2.13f, 0.56f), m.Wood);
            Box("Base", ward, new Vector3(0, 0.035f, 0.26f), new Vector3(1.0f, 0.07f, 0.5f), m.DarkWood, false);
            Shape("Cornisa", ward, new Vector3(0, 2.225f, 0.29f), Formas.Rounded(new Vector3(1.1f, 0.05f, 0.64f), 0.018f, 1.2f), m.Wood);
            foreach (float s in new[] { -1f, 1f })
            {
                Front(ward, new Vector3(s * 0.26f, 1.36f, 0.57f), 0.52f, 1.66f, m.Wood, -s * 0.21f, -0.1f);
                Front(ward, new Vector3(s * 0.26f, 0.3f, 0.57f), 0.52f, 0.4f, m.Wood, 0, 0.1f);
            }

            // Ventana (se abre con la tormenta) con cortina que vuela
            Window(mom, true, 0f, 1f, 6.6f, 8.0f, UP + 0.9f, UP + 2.1f, true);
            var leaves = Placed("Hojas_Ventana_Mama", mom, new Vector3(7.3f, UP, 0f), 270);
            r.momSash = Sash("Hoja_Este", leaves, new Vector3(7.955f, UP + 0.945f, -0.05f), 0.653f, 1.11f, 1f);
            Sash("Hoja_Oeste", leaves, new Vector3(6.645f, UP + 0.945f, -0.05f), 0.653f, 1.11f, -1f);
            var rod = Cyl("Barral", mom, new Vector3(7.3f, UP + 2.36f, 0.12f), 0.022f, 1.95f, chrome);
            rod.transform.rotation = Quaternion.Euler(0, 0, 90);
            var mcurt = Group("Cortina_Mama", mom);
            mcurt.position = new Vector3(7.3f, UP, 0.12f);
            var momCurtain = mcurt.gameObject.AddComponent<Curtain>();
            momCurtain.cloth = Shape("Tela", mcurt, Vector3.zero, TurnedCloth(), m.Curtain).transform;
            momCurtain.openLocalPos = new Vector3(-0.72f, 1.25f, 0.0f);
            momCurtain.openLocalScale = new Vector3(0.35f, 2.2f, 0.1f);
            momCurtain.closedLocalPos = new Vector3(0.05f, 1.25f, 0.0f);
            momCurtain.closedLocalScale = new Vector3(1.5f, 2.2f, 0.09f);
            // Con el viento queda corrida: libre de la cómoda (a la derecha) y de la hoja abierta (a la izquierda)
            momCurtain.windLocalPos = new Vector3(-0.06f, 1.25f, 0.03f);
            momCurtain.windLocalScale = new Vector3(0.95f, 2.2f, 0.12f);
            momCurtain.isClosed = true;
            r.momCurtain = momCurtain;

            FlatRug(mom, "Alfombra_Mama", 7.75f, 8.75f, 1.95f, 3.6f, UP);
            DetailMom(mom);
            Picture(mom, 2, new Vector3(x0 + 0.002f, UP + 1.75f, 2.65f), 90, 1.0f);
            Plafon("Foco_Mama", mom, new Vector3(7.8f, UP + CH, 2.6f), out var off);
            off.sharedMaterial = m.White; // apagado: mamá duerme
            FillLight("Relleno_Mama", new Vector3(7.9f, UP + 2.5f, 2.9f), new Color(0.55f, 0.62f, 0.85f), 1.15f, 7f, mom);
            Skirting(mom, false, x0, 1f, UP, 0f, 4f - T / 2);
            Skirting(mom, true, 4f - T / 2, -1f, UP, x0, 8.93f);
            Skirting(mom, true, 0f, 1f, UP, x0, 8.2f - T / 2);
        }

        /// <summary>La tela colgada, girada para quedar a lo largo de X.</summary>
        static Mesh TurnedCloth()
        {
            var src = Formas.HangingCloth(9, 3.5f, 5.5f);
            var v = src.vertices;
            var n = src.normals;
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = new Vector3(-v[i].z, v[i].y, v[i].x);
                n[i] = new Vector3(-n[i].z, n[i].y, n[i].x);
            }
            src.vertices = v; src.normals = n;
            src.RecalculateTangents(); src.RecalculateBounds();
            return src;
        }

        static void FinishHallway(Transform g)
        {
            const float w0 = T / 2;
            Frame(g, true, 4f, 4.2f, 5.0f, UP, 2.05f);
            Frame(g, true, 4f, 9.0f, 9.8f, UP, 2.05f);
            Frame(g, true, 1.8f, 8.4f, 9.2f, UP, 2.05f);
            Skirting(g, true, 4f + w0, 1f, UP, 0f, 2.28f, 3.27f, 4.13f, 5.07f, 8.93f, 9.87f, 10f);
            Skirting(g, true, 5.4f, -1f, UP, 0f, 6f - T, 7.2f + T, 10f);
            Skirting(g, false, 0f, 1f, UP, 4f + w0, 5.4f);
            Skirting(g, false, 10f, -1f, UP, 4f + w0, 5.4f);
            Picture(g, 3, new Vector3(1.4f, UP + 1.6f, 5.398f), 180, 0.95f);
            Picture(g, 2, new Vector3(3.6f, UP + 1.6f, 5.398f), 180, 0.8f);
            Picture(g, 3, new Vector3(6.4f, UP + 1.6f, 4f + w0 + 0.002f), 0, 0.95f);
            Picture(g, 2, new Vector3(7.7f, UP + 1.62f, 4f + w0 + 0.002f), 0, 1f);
            ModelosReales.Place("side_table_tall_01", "1k", g, new Vector3(0.28f, UP, 5.1f), 0, Vector3.one);
            ModelosReales.Place("potted_plant_04", "1k", g, new Vector3(0.28f, UP + 0.76f, 5.1f), 40, Vector3.one);
            Solid(g, new Vector3(0.28f, UP + 0.4f, 5.1f), new Vector3(0.38f, 0.8f, 0.38f));
            DetailHall(g);
        }

        static void StairRail(Transform g)
        {
            Vector3 a = new(7.12f, 0.9f, 8.95f), b = new(7.12f, UP + 0.9f, 5.45f);
            Shape("Pasamanos", g, Vector3.zero, Formas.Tube(0.024f, a + new Vector3(0.06f, -0.02f, 0.08f), a, Vector3.Lerp(a, b, 0.33f), Vector3.Lerp(a, b, 0.66f), b, b + new Vector3(0.06f, 0.02f, -0.06f)), m.DarkWood);
            for (int i = 0; i < 4; i++)
                Shape("Soporte", g, Vector3.Lerp(a, b, 0.08f + i * 0.28f), Formas.Tube(0.008f, new(0, -0.02f, 0), new(0, -0.06f, 0), new(0.04f, -0.08f, 0), new(0.08f, -0.08f, 0)), chrome);
        }
    }
}
