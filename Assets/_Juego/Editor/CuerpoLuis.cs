using UnityEngine;
using UnityEngine.Rendering;
using static JuegoDeMiedo.EditorTools.Escultura;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// Luis como se ve en el espejo (provisorio hasta tener el personaje final): buzo con capucha, pelo medio largo,
    /// pantalón de pijama y medias. Mide 1,66 m; mira hacia +Z. Sólo lo dibuja la cámara del espejo.
    /// </summary>
    public static class CuerpoLuis
    {
        const float Neck = 1.43f;

        static Vector3 M(Vector3 p) { p.x = Mathf.Abs(p.x); return p; }
        static Vector2 Cloth(Vector3 p, Vector3 n) => new Vector2(Mathf.Atan2(p.x, p.z) * 0.45f, p.y * 2.2f);

        // ---- Buzo
        static float Torso(Vector3 p)
        {
            var q = M(p);
            float d = Ellipsoid(p, new Vector3(0, 1.17f, -0.005f), new Vector3(0.178f, 0.24f, 0.122f));
            d = Union(d, Ellipsoid(p, new Vector3(0, 0.96f, 0), new Vector3(0.172f, 0.2f, 0.125f)), 0.08f);
            d = Union(d, Capsule(q, new Vector3(0.05f, 1.365f, -0.015f), new Vector3(0.165f, 1.315f, -0.012f), 0.062f, 0.06f), 0.07f);
            // pliegues suaves
            d += 0.0035f * Mathf.Sin(p.y * 42f + Mathf.Sin(p.x * 18f) * 1.8f + p.z * 9f) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.2f, 0.9f, p.y));
            // bolsillo canguro
            d = Union(d, RoundBox(p, new Vector3(0, 0.93f, 0.108f), new Vector3(0.23f, 0.15f, 0.05f), 0.02f), 0.018f);
            // elástico de abajo
            d = Union(d, Oval(p, new Vector3(0, 0.8f, 0), 0.158f, 0.115f, 0.03f, 0.012f), 0.012f);
            // capucha caída, con el hueco del cuello
            float hood = Ellipsoid(p, new Vector3(0, 1.39f, -0.075f), new Vector3(0.125f, 0.075f, 0.085f));
            hood = Union(hood, Torus(p, new Vector3(0, 1.395f, -0.012f), 0.082f, 0.026f, new Vector3(0, 0.94f, -0.34f)), 0.03f);
            d = Union(d, hood, 0.025f);
            return Cut(d, Capsule(p, new Vector3(0, 1.36f, 0.012f), new Vector3(0, 1.6f, 0.03f), 0.056f, 0.075f), 0.012f);
        }

        static float Cords(Vector3 p)
        {
            var q = M(p);
            return Mathf.Min(Capsule(q, new Vector3(0.042f, 1.345f, 0.085f), new Vector3(0.05f, 1.2f, 0.118f), 0.0035f, 0.0035f),
                Capsule(q, new Vector3(0.05f, 1.2f, 0.118f), new Vector3(0.0505f, 1.185f, 0.119f), 0.005f, 0.005f));
        }

        // ---- Cabeza (el punto 0 queda en la base del cuello)
        static float Head(Vector3 p)
        {
            var q = M(p);
            float d = Ellipsoid(p, new Vector3(0, 0.15f, 0.005f), new Vector3(0.074f, 0.092f, 0.092f));          // cráneo
            d = Union(d, Ellipsoid(p, new Vector3(0, 0.085f, 0.03f), new Vector3(0.056f, 0.068f, 0.062f)), 0.04f); // cara
            d = Union(d, Capsule(q, new Vector3(0.048f, 0.062f, 0.005f), new Vector3(0.012f, 0.026f, 0.072f), 0.013f, 0.013f), 0.03f); // mandíbula
            d = Union(d, Capsule(p, new Vector3(0, -0.08f, -0.012f), new Vector3(0, 0.06f, 0.0f), 0.05f, 0.046f), 0.03f); // cuello
            d = Union(d, Capsule(q, new Vector3(0.012f, 0.133f, 0.088f), new Vector3(0.048f, 0.134f, 0.07f), 0.007f, 0.006f), 0.016f); // cejas (hueso)
            d = Cut(d, Ellipsoid(q, new Vector3(0.031f, 0.115f, 0.098f), new Vector3(0.018f, 0.011f, 0.016f)), 0.012f); // cuencas
            d = Union(d, Ellipsoid(q, new Vector3(0.031f, 0.115f, 0.0755f), new Vector3(0.0135f, 0.0125f, 0.0125f)), 0.002f); // párpados
            d = Union(d, Capsule(p, new Vector3(0, 0.118f, 0.089f), new Vector3(0, 0.083f, 0.106f), 0.006f, 0.0095f), 0.012f); // nariz
            d = Union(d, Ellipsoid(q, new Vector3(0.0095f, 0.079f, 0.098f), new Vector3(0.0065f, 0.006f, 0.008f)), 0.008f);
            d = Union(d, Ellipsoid(p, new Vector3(0, 0.0575f, 0.087f), new Vector3(0.0175f, 0.0048f, 0.009f)), 0.008f); // labios
            d = Union(d, Ellipsoid(p, new Vector3(0, 0.0475f, 0.086f), new Vector3(0.0155f, 0.0055f, 0.009f)), 0.008f);
            d = Cut(d, Ellipsoid(new Vector3(p.x, p.y + Mathf.Abs(p.x) * Mathf.Abs(p.x) * 7f, p.z), new Vector3(0, 0.0525f, 0.098f), new Vector3(0.0165f, 0.0012f, 0.009f)), 0.003f);
            d = Union(d, Ellipsoid(q, new Vector3(0.078f, 0.1f, -0.004f), new Vector3(0.009f, 0.031f, 0.019f)), 0.01f); // orejas
            return d;
        }

        static float Hair(Vector3 p)
        {
            // Casco alrededor del cráneo, cortado para dejar la cara libre; los mechones salen de ondas a lo largo de la caída
            float an = Mathf.Atan2(p.x, p.z);
            float strand = Mathf.Sin(an * 27f + Mathf.Sin(p.y * 46f) * 1.6f + p.y * 24f) * 0.5f + Mathf.Sin(an * 53f + p.y * 41f) * 0.25f
                + Mathf.Sin(an * 9f + 1.7f + p.y * 12f) * 0.7f + Mathf.Sin(an * 5f - 0.6f) * 0.5f;
            float d = Ellipsoid(p, new Vector3(0, 0.158f, -0.004f), new Vector3(0.09f, 0.105f, 0.107f));
            d = Union(d, Ellipsoid(p, new Vector3(0, 0.1f, -0.045f), new Vector3(0.078f, 0.08f, 0.066f)), 0.03f);   // nuca
            d = Union(d, Ellipsoid(M(p), new Vector3(0.075f, 0.112f, 0.012f), new Vector3(0.019f, 0.046f, 0.034f)), 0.02f); // sobre las orejas
            d += strand * 0.0045f;
            // Puntas desparejas
            float tips = 0.052f + 0.014f * Mathf.Sin(an * 17f + 0.4f) + 0.008f * Mathf.Sin(an * 37f) - Mathf.Max(0f, -p.z) * 0.35f;
            d = Cut(d, p.y - tips, 0.006f);
            // Flequillo despeinado hacia un costado
            float hairline = 0.15f + 0.011f * Mathf.Sin(p.x * 88f + 0.6f) + 0.007f * Mathf.Sin(p.x * 190f) + p.x * 0.24f;
            float open = Mathf.Max(p.y - (hairline - 0.1f * Mathf.Abs(p.x)), Mathf.Max(0.03f - p.z, Mathf.Abs(p.x) - 0.068f - 0.004f * Mathf.Sin(p.y * 160f)));
            return Cut(d, open, 0.008f);
        }

        static float Eyes(Vector3 p) => Ellipsoid(M(p), new Vector3(0.031f, 0.1148f, 0.0762f), new Vector3(0.0122f, 0.0075f, 0.0128f));
        static float Iris(Vector3 p) => Ellipsoid(M(p), new Vector3(0.0305f, 0.1148f, 0.0845f), new Vector3(0.0055f, 0.0056f, 0.0053f));
        static float Brows(Vector3 p) => Capsule(M(p), new Vector3(0.016f, 0.1335f, 0.0935f), new Vector3(0.046f, 0.1355f, 0.0775f), 0.0035f, 0.0025f);

        // ---- Brazo (0 = hombro, cuelga hacia -Y) y antebrazo (0 = codo)
        static float UpperArm(Vector3 p) => Capsule(p, Vector3.zero, new Vector3(0, -0.26f, 0), 0.06f, 0.049f) + 0.003f * Mathf.Sin(p.y * 70f + p.x * 25f + Mathf.Sin(p.z * 30f));
        static float Forearm(Vector3 p)
        {
            float d = Capsule(p, Vector3.zero, new Vector3(0, -0.205f, 0), 0.049f, 0.041f) + 0.0035f * Mathf.Sin(p.y * 95f + p.z * 22f + Mathf.Sin(p.x * 35f));
            return Union(d, Capsule(p, new Vector3(0, -0.232f, 0), new Vector3(0, -0.262f, 0), 0.033f, 0.031f), 0.012f);
        }
        static float Hand(Vector3 p)
        {
            float d = RoundBox(p, new Vector3(0, -0.325f, 0.003f), new Vector3(0.03f, 0.09f, 0.076f), 0.014f);
            d = Union(d, Capsule(p, new Vector3(0, -0.25f, 0), new Vector3(0, -0.3f, 0), 0.026f, 0.028f), 0.02f);
            for (int i = 0; i < 4; i++)
            {
                float z = 0.031f - i * 0.0185f, len = i == 3 ? 0.052f : i == 1 ? 0.072f : 0.066f;
                Vector3 a = new(0, -0.362f, z), b = a + new Vector3(0.008f, -len * 0.55f, 0), c = b + new Vector3(0.02f, -len * 0.42f, 0);
                d = Union(d, Union(Capsule(p, a, b, 0.0092f, 0.0085f), Capsule(p, b, c, 0.0085f, 0.007f), 0.004f), 0.006f);
            }
            return Union(d, Capsule(p, new Vector3(0.004f, -0.3f, 0.036f), new Vector3(0.014f, -0.352f, 0.058f), 0.0115f, 0.0085f), 0.014f);
        }

        // ---- Pierna (0 = cadera) y pantorrilla con la media (0 = rodilla)
        static float Thigh(Vector3 p) => Capsule(p, Vector3.zero, new Vector3(0, -0.4f, 0), 0.088f, 0.066f) + 0.0035f * Mathf.Sin(p.y * 48f + p.x * 20f + Mathf.Sin(p.z * 24f));
        static float Shin(Vector3 p)
        {
            float d = Capsule(p, Vector3.zero, new Vector3(0, -0.36f, -0.005f), 0.066f, 0.062f) + 0.004f * Mathf.Sin(p.y * 62f + p.z * 24f);
            return Cut(d, RoundBox(p, new Vector3(0, -0.47f, 0), new Vector3(0.3f, 0.16f, 0.3f), 0.004f), 0.008f);
        }
        static float Foot(Vector3 p)
        {
            float d = Capsule(p, new Vector3(0, -0.34f, -0.01f), new Vector3(0, -0.4f, -0.01f), 0.036f, 0.036f);
            d = Union(d, Capsule(p, new Vector3(0, -0.425f, -0.03f), new Vector3(0, -0.437f, 0.12f), 0.036f, 0.032f), 0.03f);
            return Mathf.Max(d, -0.46f - p.y);
        }

        // ---- Para la escena del pis: pie descalzo y la media suelta
        static float BareFoot(Vector3 p)
        {
            float d = Capsule(p, new Vector3(0, -0.3f, -0.012f), new Vector3(0, -0.41f, -0.014f), 0.032f, 0.028f);
            d = Union(d, Ellipsoid(p, new Vector3(0, -0.437f, -0.035f), new Vector3(0.031f, 0.03f, 0.036f)), 0.025f); // talón
            d = Union(d, Capsule(p, new Vector3(0, -0.415f, 0.0f), new Vector3(0.003f, -0.441f, 0.085f), 0.03f, 0.02f), 0.03f); // empeine
            d = Union(d, Ellipsoid(p, new Vector3(0.002f, -0.445f, 0.085f), new Vector3(0.042f, 0.018f, 0.034f)), 0.02f);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.028f + i * 0.0165f, z = i == 0 ? 0.142f : 0.14f - i * 0.0085f, r = i == 0 ? 0.0115f : 0.0082f - i * 0.0004f;
                d = Union(d, Capsule(p, new Vector3(x * 0.95f, -0.446f, 0.1f), new Vector3(x, -0.449f, z - r), r * 0.95f, r), 0.006f);
            }
            return Mathf.Max(d, -0.46f - p.y);
        }

        /// <summary>Media vacía, aplastada: la punta hacia +Z y la boca con el elástico hacia -Z.</summary>
        static float EmptySock(Vector3 p)
        {
            float wave = 0.005f * Mathf.Sin(p.z * 46f + p.x * 30f) + 0.003f * Mathf.Sin(p.x * 80f + p.z * 25f);
            var q = new Vector3(p.x, (p.y - wave) * 2.6f, p.z);
            float d = Capsule(q, new Vector3(0.012f, 0, 0.02f), new Vector3(0.026f, 0, 0.105f), 0.041f, 0.036f);
            d = Union(d, Capsule(q, new Vector3(-0.008f, 0, -0.12f), new Vector3(0.0f, 0, 0.0f), 0.04f, 0.044f), 0.02f);
            d = Union(d, Mathf.Abs(p.z + 0.14f) < 0.02f ? Capsule(q, new Vector3(-0.03f, 0, -0.14f), new Vector3(0.016f, 0, -0.14f), 0.02f, 0.02f) : 1f, 0.004f);
            d = Cut(d, Capsule(q, new Vector3(-0.034f, 0, -0.175f), new Vector3(0.018f, 0, -0.175f), 0.018f, 0.018f), 0.004f);
            return d * 0.45f;
        }

        public static Mesh LooseSock() => Save("Luis_Media_Suelta", new Vector3(-0.07f, -0.035f, -0.18f), new Vector3(0.08f, 0.035f, 0.16f), 0.0032f, EmptySock);

        static Material Mat(string name, Color c, float smooth) => CasaBuilder.MakeMat(name, c, smooth);

        public static void Build(CasaRefs refs)
        {
            var hoodie = Mat("Buzo_Luis", new Color(2f, 2f, 2.1f), 0.05f);
            ModelosReales.Dress(hoodie, "Fabric061", new Color(0.36f, 0.4f, 0.47f), 0.6f, 0.3f);
            var pajama = Mat("Pijama_Espejo", new Color(1.5f, 1.5f, 1.5f), 0.05f);
            ModelosReales.Dress(pajama, "Fabric030", new Color(0.55f, 0.62f, 0.9f), 0.6f, 0.3f);
            var skin = Mat("Piel_Luis", new Color(0.7f, 0.5f, 0.4f), 0.32f);
            var hair = Mat("Pelo_Luis", new Color(0.075f, 0.047f, 0.032f), 0.28f);
            var eye = Mat("Ojo_Blanco", new Color(0.78f, 0.76f, 0.73f), 0.8f);
            var iris = Mat("Ojo_Iris", new Color(0.05f, 0.03f, 0.02f), 0.9f);
            var sock = Mat("Medias", new Color(0.85f, 0.85f, 0.85f), 0.05f);
            var cord = Mat("Cordon_Buzo", new Color(0.8f, 0.8f, 0.78f), 0.1f);

            var root = new GameObject("Luis_En_El_Espejo").transform;
            var body = root.gameObject.AddComponent<MirrorBody>();
            body.player = refs.player;
            GameObject Part(string name, Transform parent, Mesh mesh, Material mat)
            {
                var go = new GameObject(name) { layer = MirrorView.BodyLayer };
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                return go;
            }
            Transform Pivot(string name, Transform parent, Vector3 pos)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent, false);
                t.localPosition = pos;
                return t;
            }
            Vector3 V(float x, float y, float z) => new(x, y, z);

            var upper = Pivot("Torso", root, V(0, 0, 0));
            var upperMesh = Save("Luis_Buzo", V(-0.27f, 0.74f, -0.22f), V(0.27f, 1.5f, 0.2f), 0.006f, Torso, Cloth);
            Part("Buzo", upper, upperMesh, hoodie);
            Part("Cordones", upper, Save("Luis_Cordones", V(-0.07f, 1.17f, 0.06f), V(0.07f, 1.36f, 0.14f), 0.002f, Cords), cord);
            var head = Pivot("Cabeza", upper, V(0, Neck, 0.0f));
            Part("Cara", head, Save("Luis_Cara", V(-0.1f, -0.14f, -0.12f), V(0.1f, 0.26f, 0.13f), 0.0028f, Head), skin);
            Part("Pelo", head, Save("Luis_Pelo", V(-0.12f, -0.02f, -0.14f), V(0.12f, 0.285f, 0.13f), 0.0028f, Hair), hair);
            Part("Ojos", head, Save("Luis_Ojos", V(-0.05f, 0.1f, 0.055f), V(0.05f, 0.13f, 0.095f), 0.0015f, Eyes), eye);
            Part("Iris", head, Save("Luis_Iris", V(-0.05f, 0.1f, 0.07f), V(0.05f, 0.13f, 0.095f), 0.001f, Iris), iris);
            Part("Cejas", head, Save("Luis_Cejas", V(-0.06f, 0.12f, 0.06f), V(0.06f, 0.15f, 0.105f), 0.0015f, Brows), hair);
            var mUp = Save("Luis_Brazo", V(-0.08f, -0.33f, -0.08f), V(0.08f, 0.08f, 0.08f), 0.005f, UpperArm, Cloth);
            var mFore = Save("Luis_Antebrazo", V(-0.07f, -0.31f, -0.07f), V(0.07f, 0.07f, 0.07f), 0.005f, Forearm, Cloth);
            var mHandR = Save("Luis_Mano_D", V(-0.05f, -0.47f, -0.06f), V(0.06f, -0.22f, 0.08f), 0.003f, p => Hand(new Vector3(-p.x, p.y, p.z)));
            var mHandL = Save("Luis_Mano_I", V(-0.05f, -0.47f, -0.06f), V(0.06f, -0.22f, 0.08f), 0.003f, p => Hand(p));
            var mThigh = Save("Luis_Muslo", V(-0.11f, -0.49f, -0.11f), V(0.11f, 0.11f, 0.11f), 0.006f, Thigh, Cloth);
            var mShin = Save("Luis_Pantorrilla", V(-0.09f, -0.44f, -0.09f), V(0.09f, 0.09f, 0.09f), 0.006f, Shin, Cloth);
            var mFoot = Save("Luis_Pie", V(-0.06f, -0.48f, -0.09f), V(0.06f, -0.29f, 0.17f), 0.004f, Foot);
            body.torso = upper;
            body.head = head;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f; // 0 = derecha
                var arm = Pivot(i == 0 ? "Brazo_D" : "Brazo_I", upper, V(s * 0.185f, 1.315f, -0.012f));
                Part("Manga", arm, mUp, hoodie);
                var fore = Pivot("Antebrazo", arm, V(0, -0.26f, 0));
                Part("Manga", fore, mFore, hoodie);
                Part("Mano", fore, i == 0 ? mHandR : mHandL, skin);
                body.arms[i] = arm; body.forearms[i] = fore;
                var leg = Pivot(i == 0 ? "Pierna_D" : "Pierna_I", root, V(s * 0.083f, 0.86f, 0));
                Part("Pantalon", leg, mThigh, pajama);
                var shin = Pivot("Pantorrilla", leg, V(0, -0.4f, 0));
                Part("Pantalon", shin, mShin, pajama);
                Part("Media", shin, mFoot, sock);
                body.legs[i] = leg; body.shins[i] = shin;
            }
            // Las mismas piernas, pero para la cámara de Luis cuando mira para abajo
            var own = new GameObject("Piernas_De_Luis").transform;
            var feet = own.gameObject.AddComponent<PiesLuis>();
            GameObject Seen(GameObject go) { go.layer = 0; return go; }
            Seen(Part("Buzo", own, upperMesh, hoodie)).transform.localPosition = V(0, 0, -0.46f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                var leg = Pivot(i == 0 ? "Pierna_D" : "Pierna_I", own, V(s * 0.095f, 0.86f, -0.22f));
                Seen(Part("Pantalon", leg, mThigh, pajama));
                var shin = Pivot("Pantorrilla", leg, V(0, -0.4f, 0));
                Seen(Part("Pantalon", shin, mShin, pajama));
                feet.socks[i] = Seen(Part("Media", shin, mFoot, sock)).GetComponent<Renderer>();
                var mBare = Save("Luis_Pie_Descalzo_" + i, V(-0.06f, -0.48f, -0.09f), V(0.06f, -0.29f, 0.17f), 0.003f, p => BareFoot(new Vector3(p.x * s, p.y, p.z)));
                feet.bare[i] = Seen(Part("Pie", shin, mBare, skin)).GetComponent<Renderer>();
                feet.legs[i] = leg; feet.shins[i] = shin;
            }
            feet.looseSock = LooseSock();
            own.gameObject.SetActive(false);
            refs.feet = feet;

            refs.player.playerCamera.cullingMask &= ~(1 << MirrorView.BodyLayer);
        }
    }
}
