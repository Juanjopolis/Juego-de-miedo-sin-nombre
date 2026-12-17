using System.Collections.Generic;
using UnityEngine;
using static JuegoDeMiedo.EditorTools.Escultura;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>Muebles de la cocina, el comedor y el living, y la guitarra eléctrica de Luis.</summary>
    public static partial class CasaBuilder
    {
        static float sofaSeat = 0.45f;
        static Transform dinnerSet;

        /// <summary>Pieza torneada dibujada de adentro hacia afuera (tazas, platos, perillas).</summary>
        static Mesh Cup(params Vector2[] profile)
        {
            System.Array.Reverse(profile);
            return Formas.Lathe(profile);
        }
        static Mesh BowlMesh() => Cup(new(0.001f, 0.006f), new(0.05f, 0.008f), new(0.095f, 0.035f), new(0.122f, 0.085f), new(0.128f, 0.098f), new(0.134f, 0.1f), new(0.134f, 0.096f), new(0.127f, 0.084f), new(0.1f, 0.03f), new(0.055f, 0.001f), new(0.001f, 0f));
        static Mesh PlateMesh() => Cup(new(0.001f, 0.006f), new(0.072f, 0.006f), new(0.08f, 0.0075f), new(0.087f, 0.013f), new(0.09f, 0.0145f), new(0.127f, 0.0215f), new(0.13f, 0.021f), new(0.127f, 0.0175f), new(0.09f, 0.0095f), new(0.07f, 0f), new(0.001f, 0f));
        static Mesh GlassMesh() => Cup(new(0.001f, 0.01f), new(0.026f, 0.01f), new(0.033f, 0.11f), new(0.0345f, 0.111f), new(0.0345f, 0.11f), new(0.028f, 0f), new(0.001f, 0f));

        static void Bread(Transform g, Vector3 pos, float yaw)
            => Shape("Pancito", g, pos, Formas.Rounded(new Vector3(0.115f, 0.058f, 0.072f), 0.028f, 1f, 6), m.Cardboard, new Vector3(0, yaw, 0));

        static Faucet kitchenTap;
        static Transform waterGlass, fridgeDoor;
        static readonly List<GameObject> shelfBowls = new();

        static void FurnishKitchen(Transform g)
        {
            // Bajomesada con puertas, mesada de granito con la pileta hundida y azulejos atrás
            const float x0 = 2.0f, x1 = 4.94f, d = 0.58f;
            Block("Zocalo_Mueble", g, new Vector3(x0 + 0.02f, 0, 0), new Vector3(x1, 0.09f, d - 0.07f), m.Black, false);
            Block("Cuerpo_Bajomesada", g, new Vector3(x0, 0.09f, 0), new Vector3(x1, 0.72f, d), cabinet, false);
            Block("Cuerpo_Frente", g, new Vector3(x0, 0.72f, 0.53f), new Vector3(x1, 0.865f, d), cabinet, false);
            Block("Cuerpo_Lado", g, new Vector3(x0, 0.72f, 0), new Vector3(x0 + 0.02f, 0.865f, 0.53f), cabinet, false);
            Solid(g, new Vector3((x0 + x1) / 2, 0.45f, 0.31f), new Vector3(x1 - x0, 0.9f, 0.62f));
            const int n = 5;
            const float w = (x1 - x0) / n;
            for (int i = 0; i < n; i++)
            {
                float cx = x0 + (i + 0.5f) * w, knob = (i % 2 == 0 ? 1f : -1f) * w * 0.36f;
                if (i == 2) Front(g, new Vector3(cx, 0.475f, d + 0.01f), w, 0.75f, cabinet, knob, 0.22f);
                else
                {
                    Front(g, new Vector3(cx, 0.76f, d + 0.01f), w, 0.18f, cabinet, 0, 0.01f);
                    Front(g, new Vector3(cx, 0.38f, d + 0.01f), w, 0.56f, cabinet, knob, 0.14f);
                }
                Front(g, new Vector3(cx, 1.91f, 0.33f), w, 0.7f, cabinet, knob, -0.22f); // alacena
            }
            Block("Cuerpo_Alacena", g, new Vector3(x0, 1.56f, 0), new Vector3(x1, 2.26f, 0.32f), cabinet);
            const float sx0 = 3.12f, sx1 = 3.68f, sz0 = 0.13f, sz1 = 0.5f;
            Block("Mesada", g, new Vector3(x0 - 0.01f, 0.865f, 0), new Vector3(sx0, 0.9f, 0.63f), granite, false);
            Block("Mesada", g, new Vector3(sx1, 0.865f, 0), new Vector3(x1, 0.9f, 0.63f), granite, false);
            Block("Mesada", g, new Vector3(sx0, 0.865f, 0), new Vector3(sx1, 0.9f, sz0), granite, false);
            Block("Mesada", g, new Vector3(sx0, 0.865f, sz1), new Vector3(sx1, 0.9f, 0.63f), granite, false);
            Shape("Pileta", g, new Vector3((sx0 + sx1) / 2, 0, (sz0 + sz1) / 2), Save("Pileta_Cocina", new Vector3(-0.31f, 0.72f, -0.22f), new Vector3(0.31f, 0.92f, 0.22f), 0.007f, p =>
            {
                float rim = RoundBox(p, new Vector3(0, 0.902f, 0), new Vector3(0.6f, 0.016f, 0.41f), 0.006f);
                float shell = RoundBox(p, new Vector3(0, 0.82f, 0), new Vector3(0.565f, 0.17f, 0.375f), 0.04f);
                return Cut(Mathf.Min(rim, shell), RoundBox(p, new Vector3(0, 0.9f, 0), new Vector3(0.53f, 0.3f, 0.34f), 0.05f), 0.006f);
            }), chrome);
            kitchenTap = Tap(g, new Vector3(3.4f, 0.9f, 0.065f), 0.24f, 0.18f, 0.32f);
            // El vaso de Luis, boca arriba al lado de la pileta (el agua aparece cuando se sirve)
            waterGlass = Shape("Vaso_De_Agua", g, new Vector3(3.05f, 0.9f, 0.5f), GlassMesh(), glassware).transform;
            Shape("Agua", waterGlass, new Vector3(0, 0.011f, 0), Cup(new(0.001f, 0.082f), new(0.0305f, 0.082f), new(0.0255f, 0f), new(0.001f, 0f)), m.Glass).GetComponent<Renderer>().enabled = false;
            Block("Azulejos", g, new Vector3(1.42f, 0.9f, 0), new Vector3(x1, 1.56f, 0.011f), tileSplash, false);
            Block("Azulejos_Este", g, new Vector3(x1 - 0.011f, 0.9f, 0.011f), new Vector3(x1, 1.56f, 0.66f), tileSplash, false);

            // Cocina eléctrica con la olla de la cena
            ModelosReales.Place("electric_stove", "2k", g, new Vector3(1.72f, 0, 0.305f), 0, new Vector3(1.05f, 1.045f, 0.95f));
            Solid(g, new Vector3(1.72f, 0.45f, 0.32f), new Vector3(0.53f, 0.9f, 0.62f));
            ModelosReales.Place("pot_enamel_01", "1k", g, new Vector3(1.6f, 0.9f, 0.22f), 25, Vector3.one * 0.95f);
            // Sobre la mesada
            ModelosReales.Place("vintage_microwave", "1k", g, new Vector3(2.36f, 0.9f, 0.27f), 0, new Vector3(0.5f, 0.52f, 0.5f));
            ModelosReales.Place("vintage_electric_kettle", "1k", g, new Vector3(4.12f, 0.9f, 0.24f), 215, Vector3.one * 0.85f);
            ModelosReales.Place("wooden_cutting_board", "1k", g, new Vector3(2.86f, 0.9f, 0.36f), 82, Vector3.one * 0.85f);
            ModelosReales.Place("wooden_spoon", "1k", g, new Vector3(2.86f, 0.948f, 0.4f), 30, Vector3.one);
            ModelosReales.Place("multi_cleaner_bottle", "1k", g, new Vector3(3.82f, 0.9f, 0.1f), 30, Vector3.one * 0.95f);
            ModelosReales.Place("wicker_basket_01", "1k", g, new Vector3(4.62f, 0.9f, 0.28f), 10, Vector3.one * 0.95f);
            Bread(g, new Vector3(4.56f, 0.95f, 0.25f), 20); Bread(g, new Vector3(4.68f, 0.95f, 0.31f), -35); Bread(g, new Vector3(4.62f, 0.985f, 0.27f), 70);
            Shape("Repasador", g, new Vector3(1.8f, 0.6f, 0.675f), Formas.HangingCloth(2, 0.8f, 1f, 0.5f), m.Curtain, new Vector3(0, 270, 0)).transform.localScale = new Vector3(0.03f, 0.34f, 0.22f);

            // Heladera con freezer arriba, notas e imanes
            var fridge = Placed("Heladera", g, new Vector3(0.42f, 0, 4.45f), 90);
            Shape("Fondo", fridge, new Vector3(0, 0.95f, -0.32f), Formas.Rounded(new Vector3(0.72f, 1.8f, 0.04f), 0.015f, 1f, 3), bone);
            foreach (float s in new[] { -1f, 1f }) Shape("Lado", fridge, new Vector3(s * 0.338f, 0.95f, -0.03f), Formas.Rounded(new Vector3(0.044f, 1.8f, 0.62f), 0.018f, 1f, 4), bone);
            Shape("Arriba", fridge, new Vector3(0, 1.575f, -0.03f), Formas.Rounded(new Vector3(0.7f, 0.55f, 0.62f), 0.018f, 1f, 4), bone);
            Shape("Abajo", fridge, new Vector3(0, 0.1f, -0.03f), Formas.Rounded(new Vector3(0.7f, 0.1f, 0.62f), 0.015f, 1f, 3), bone);
            // Adentro: estantes, comida y la luz que se prende al abrir
            foreach (float sy in new[] { 0.48f, 0.78f, 1.05f })
            {
                Box("Estante", fridge, new Vector3(0, sy, -0.05f), new Vector3(0.628f, 0.006f, 0.48f), m.Glass, false);
                Box("Estante_Borde", fridge, new Vector3(0, sy, 0.192f), new Vector3(0.628f, 0.014f, 0.008f), bone, false);
            }
            Vector3 In(float x, float y, float z) => fridge.TransformPoint(new Vector3(x, y, z));
            ModelosReales.Remove(ModelosReales.Place("long_life_food", "1k", fridge, new Vector3(0.05f, 0.784f, 0f), 90, Vector3.one * 0.9f), n => n.Contains("beans") || n.Contains("sardines"));
            ModelosReales.Place("jug_01", "1k", fridge, new Vector3(0.2f, 0.484f, 0.02f), 60, Vector3.one * 0.95f);
            ModelosReales.Place("pot_enamel_01", "1k", fridge, new Vector3(-0.12f, 0.484f, -0.02f), 70, Vector3.one * 0.8f);
            Shape("Milanesas", fridge, new Vector3(-0.1f, 1.054f, 0f), PlateMesh(), loza);
            for (int i = 0; i < 3; i++) Shape("Milanesa", fridge, new Vector3(-0.1f + (i - 1) * 0.02f, 1.066f + i * 0.013f, (i - 1) * 0.015f), Formas.Rounded(new Vector3(0.17f, 0.014f, 0.11f), 0.0068f, 1f, 4), m.Cardboard, new Vector3(0, 35 * i, 0));
            Shape("Manteca", fridge, new Vector3(0.18f, 1.073f, 0.05f), Formas.Rounded(new Vector3(0.11f, 0.04f, 0.07f), 0.006f), m.Socks);
            foreach (float bx in new[] { -0.15f, 0.15f }) Shape("Cajon_Verduras", fridge, new Vector3(bx, 0.25f, -0.03f), Formas.Rounded(new Vector3(0.29f, 0.18f, 0.46f), 0.015f), m.White);
            var inside = PointLight("Luz_Heladera", In(0, 1.2f, 0.12f), new Color(1f, 0.95f, 0.82f), 0.32f, 2.2f, false, fridge);
            inside.enabled = false;
            // La puerta (bisagra del lado de la mesada, así abierta no tapa el paso al living)
            fridgeDoor = Group("Puerta_Heladera", fridge);
            fridgeDoor.localPosition = new Vector3(0.36f, 0, 0.29f);
            var fd = Shape("Puerta", fridgeDoor, new Vector3(-0.36f, 0.7f, 0.025f), Formas.Rounded(new Vector3(0.72f, 1.22f, 0.065f), 0.022f, 1f, 5), bone);
            fd.AddComponent<BoxCollider>().size = new Vector3(0.72f, 1.22f, 0.075f);
            Shape("Burlete", fridgeDoor, new Vector3(-0.36f, 0.7f, -0.012f), Formas.Rounded(new Vector3(0.66f, 1.14f, 0.012f), 0.005f), m.White);
            foreach (float sy in new[] { 0.35f, 0.75f }) Shape("Balcon", fridgeDoor, new Vector3(-0.36f, sy, -0.05f), Formas.Rounded(new Vector3(0.56f, 0.07f, 0.08f), 0.01f), m.White);
            Shape("Botella_Agua", fridgeDoor, new Vector3(-0.24f, 0.385f, -0.05f), Formas.Lathe(new(0.034f, 0f), new(0.036f, 0.01f), new(0.036f, 0.17f), new(0.014f, 0.23f), new(0.014f, 0.26f), new(0.001f, 0.262f)), glassware);
            var door = fridgeDoor.gameObject.AddComponent<Door>();
            door.openAngle = 105f; door.speed = 150f; door.thing = "la heladera";
            door.openSound = "heladera_abrir"; door.insideLight = inside; door.closeWhenFar = 2.6f;
            Shape("Freezer", fridge, new Vector3(0, 1.585f, 0.315f), Formas.Rounded(new Vector3(0.72f, 0.52f, 0.065f), 0.022f, 1f, 5), bone);
            foreach (var (hy, hh) in new[] { (1.02f, 0.4f), (1.5f, 0.24f) })
                Shape("Manija", hy < 1.2f ? fridgeDoor : fridge, hy < 1.2f ? new Vector3(-0.66f, hy, 0.055f) : new Vector3(-0.3f, hy, 0.345f), Formas.Tube(0.011f, new(0, -hh / 2, 0), new(0, -hh / 2 + 0.01f, 0.035f), new(0, -hh / 2 + 0.05f, 0.045f), new(0, hh / 2 - 0.05f, 0.045f), new(0, hh / 2 - 0.01f, 0.035f), new(0, hh / 2, 0)), chrome);
            Box("Zocalo", fridge, new Vector3(0, 0.04f, 0.0f), new Vector3(0.68f, 0.08f, 0.6f), m.Black, false);
            foreach (var (mx, my, mw, mh, mat, rz) in new[] { (0.16f, 1.16f, 0.07f, 0.07f, m.Orange, -8f), (0.12f, 1.62f, 0.12f, 0.09f, m.Towel, -3f) })
            {
                var on = my < 1.3f ? fridgeDoor : fridge;
                var off = my < 1.3f ? fridgeDoor.localPosition : Vector3.zero;
                Box("Nota", on, new Vector3(mx, my, 0.3485f) - off, new Vector3(mw, mh, 0.001f), mat, false, false).transform.localRotation = Quaternion.Euler(0, 0, rz);
                Sphere("Iman", on, new Vector3(mx, my + mh * 0.38f, 0.351f) - off, new Vector3(0.02f, 0.02f, 0.01f), m.Curtain);
            }
            Solid(fridge, new Vector3(0, 0.94f, -0.035f), new Vector3(0.74f, 1.85f, 0.63f));
            Solid(fridge, new Vector3(0, 1.585f, 0.3f), new Vector3(0.72f, 0.52f, 0.1f));
            var fls = fridge.gameObject.AddComponent<LoopSound>();
            fls.clipName = "heladera"; fls.volume = 0.25f; fls.minDistance = 1f;

            // Mesita de desayuno debajo de la ventana, con dos banquitos
            Shape("Mesita_Tabla", g, new Vector3(0.36f, 0.74f, 2.7f), Formas.Rounded(new Vector3(0.66f, 0.035f, 1.05f), 0.012f, 1.2f), m.Wood);
            foreach (float lx in new[] { 0.1f, 0.62f })
                foreach (float lz in new[] { 2.25f, 3.15f }) Box("Pata", g, new Vector3(lx, 0.36f, lz), new Vector3(0.045f, 0.72f, 0.045f), m.Wood, false);
            Box("Travesano", g, new Vector3(0.36f, 0.68f, 2.7f), new Vector3(0.56f, 0.07f, 0.94f), m.Wood, false);
            Solid(g, new Vector3(0.36f, 0.38f, 2.7f), new Vector3(0.66f, 0.76f, 1.05f));
            foreach (var (bx, bz, yaw) in new[] { (0.84f, 2.5f, 12f), (0.44f, 1.9f, -20f) })
            {
                ModelosReales.Place("painted_wooden_stool", "1k", g, new Vector3(bx, 0, bz), yaw, new Vector3(0.95f, 0.85f, 0.95f));
                Solid(g, new Vector3(bx, 0.25f, bz), new Vector3(0.36f, 0.5f, 0.36f));
            }
            ModelosReales.Place("wooden_bowl_01", "1k", g, new Vector3(0.36f, 0.757f, 2.75f), 0, Vector3.one * 0.95f);
            foreach (var (ax, az, ay) in new[] { (0.31f, 2.71f, 0.785f), (0.41f, 2.73f, 0.785f), (0.36f, 2.81f, 0.785f), (0.365f, 2.75f, 0.84f) })
                ModelosReales.Place("food_apple_01", "1k", g, new Vector3(ax, ay, az), ax * 4000, Vector3.one * 0.85f);

            // Bowls de metal en el estante
            Block("Estante_Bowls", g, new Vector3(4.68f, 1.3f, 1.0f), new Vector3(4.94f, 1.325f, 2.6f), m.Wood);
            foreach (float sz in new[] { 1.2f, 2.4f }) Shape("Mensula", g, new Vector3(4.93f, 1.3f, sz), Formas.Tube(0.008f, new(0, -0.16f, 0), new(0, -0.02f, 0), new(-0.02f, -0.005f, 0), new(-0.2f, -0.005f, 0)), chrome);
            var bowlMesh = BowlMesh();
            shelfBowls.Clear();
            for (int i = 0; i < 4; i++) shelfBowls.Add(Shape("Bowl_" + i, g, new Vector3(4.8f, 1.325f + (i == 3 ? 0.028f : 0f), i == 3 ? 1.62f : 1.2f + i * 0.42f), bowlMesh, chrome));
            shelfBowls.Reverse(); // el primero que se cae es el de arriba de la pila

            Window(g, false, 0f, 1f, 2.0f, 3.4f, 1.0f, 2.1f);
            Drapes(g, false, 0f, 1f, 2.0f, 3.4f, 2.22f, 0.95f, curtainLight, 0.26f);
            Frame(g, true, 5f, 1.0f, 2.2f, 0, 2.1f);
            Frame(g, false, 5f, 3.6f, 4.7f, 0, 2.1f);
            const float wi = 5f - T / 2;
            Skirting(g, true, wi, -1f, 0, 0f, 0.93f, 2.27f, wi);
            Skirting(g, false, 0f, 1f, 0, 0f, 4.05f);
            Skirting(g, false, wi, -1f, 0, 0.63f, 3.53f);
            Skirting(g, true, 0f, 1f, 0, 0f, 1.44f);
        }

        /// <summary>La campera de cuero del abuelo colgada del perchero.</summary>
        static void BuildJacket(Transform real)
        {
            float Jacket(Vector3 p)
            {
                var q = new Vector3(Mathf.Abs(p.x), p.y, p.z);
                float flare = Mathf.Clamp01((1.55f - p.y) / 0.75f);
                float d = RoundBox(p, new Vector3(0, 1.17f, 0), new Vector3(0.36f + flare * 0.08f, 0.72f, 0.15f + flare * 0.05f), 0.06f);
                d = Union(d, Capsule(q, new Vector3(0.04f, 1.58f, 0), new Vector3(0.2f, 1.49f, 0), 0.055f, 0.065f), 0.06f);
                float sleeve = Union(Capsule(q, new Vector3(0.215f, 1.47f, 0), new Vector3(0.275f, 1.17f, 0.015f), 0.062f, 0.052f), Capsule(q, new Vector3(0.275f, 1.17f, 0.015f), new Vector3(0.27f, 0.88f, 0.06f), 0.052f, 0.045f), 0.02f);
                d = Union(d, sleeve, 0.025f);
                d = Union(d, Torus(p, new Vector3(0, 1.6f, 0.01f), 0.075f, 0.026f, new Vector3(0, 0.95f, 0.3f)), 0.025f);
                d += 0.0016f * Mathf.Sin(p.y * 21f + Mathf.Sin(p.x * 11f + p.y * 7f) * 2.6f + p.z * 9f) + 0.0012f * Mathf.Sin(p.x * 37f + p.y * 13f);
                d = Cut(d, RoundBox(p, new Vector3(0, 1.1f, 0.13f), new Vector3(0.016f, 1.0f, 0.1f), 0.005f), 0.012f); // abertura del cierre
                return Cut(d, Capsule(p, new Vector3(0, 1.58f, 0.02f), new Vector3(0, 1.8f, 0.03f), 0.06f, 0.07f), 0.01f);
            }
            Shape("Campera_Cuero", real, Vector3.zero, Save("Campera_Abuelo", new Vector3(-0.36f, 0.76f, -0.16f), new Vector3(0.36f, 1.7f, 0.18f), 0.009f, Jacket, (p, nn) => new Vector2(Mathf.Atan2(p.x, p.z) * 0.5f, p.y * 2f)), leather);
            for (int i = 0; i < 4; i++) Sphere("Boton", real, new Vector3(0.03f, 1.4f - i * 0.15f, 0.102f), Vector3.one * 0.016f, chrome);
        }

        static void FurnishDining(Transform d)
        {
            ModelosReales.Place("WoodenTable_01", "2k", d, new Vector3(7.5f, 0, 2.5f), 90, new Vector3(0.98f, 1.375f, 1.5f));
            Solid(d, new Vector3(7.5f, 0.72f, 2.5f), new Vector3(0.98f, 0.08f, 1.76f));
            Solid(d, new Vector3(7.5f, 0.36f, 2.5f), new Vector3(0.8f, 0.7f, 1.6f));
            void Chair(float x, float z, float yaw, bool solid)
            {
                ModelosReales.Place("dining_chair_02", "1k", d, new Vector3(x, 0, z), yaw, Vector3.one * 0.95f);
                if (solid) Solid(d, new Vector3(x, 0.45f, z), new Vector3(0.42f, 0.9f, 0.42f));
            }
            Chair(7.5f, 1.2f, 0, false);      // Luis
            Chair(7.5f, 3.72f, 180, true);    // mamá
            Chair(8.3f, 2.05f, 270, true);
            Chair(8.3f, 2.95f, 270, true);

            // La mesa servida (todo junto, para que mamá la pueda levantar)
            dinnerSet = Group("Mesa_Servida", d);
            var table = d;
            d = dinnerSet;
            var glass = GlassMesh();
            Noodles(Shape("Plato_Mama", d, new Vector3(7.5f, 0.755f, 3.1f), PlateMesh(), loza).transform, 2, 0.75f);
            foreach (var (x, z) in new[] { (7.68f, 1.95f), (7.32f, 3.12f) })
                Shape("Vaso", d, new Vector3(x, 0.755f, z), glass, glassware);
            foreach (var (x, z) in new[] { (7.3f, 1.92f), (7.7f, 3.1f) })
            {
                Shape("Servilleta", d, new Vector3(x, 0.757f, z), Formas.Rounded(new Vector3(0.1f, 0.003f, 0.17f), 0.0012f), m.Socks, new Vector3(0, 3f, 0));
                foreach (float off in new[] { -0.02f, 0.02f }) Cutlery(d, new Vector3(x + off, 0.7605f, z), off < 0);
            }
            Shape("Jarra", d, new Vector3(7.62f, 0.755f, 2.55f), Cup(new(0.001f, 0.01f), new(0.05f, 0.01f), new(0.062f, 0.05f), new(0.058f, 0.12f), new(0.04f, 0.18f), new(0.045f, 0.22f), new(0.048f, 0.22f), new(0.044f, 0.18f), new(0.062f, 0.12f), new(0.066f, 0.05f), new(0.053f, 0f), new(0.001f, 0f)), glassware);
            ModelosReales.Place("wicker_basket_01", "1k", d, new Vector3(7.36f, 0.755f, 2.5f), 75, Vector3.one * 0.7f);
            Bread(d, new Vector3(7.33f, 0.79f, 2.46f), 15); Bread(d, new Vector3(7.39f, 0.79f, 2.54f), 60);

            foreach (var t in dinnerSet.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            d = table;

            // Vitrina de la abuela contra la pared de la cocina
            ModelosReales.Place("vintage_cabinet_01", "2k", d, new Vector3(5f + T / 2 + 0.235f, 0, 1.95f), 90, new Vector3(0.85f, 0.92f, 0.82f));
            Solid(d, new Vector3(5f + T / 2 + 0.27f, 1f, 1.95f), new Vector3(0.54f, 2f, 1.72f));
            ModelosReales.Place("potted_plant_02", "1k", d, new Vector3(9.55f, 0, 0.45f), 200, Vector3.one);
            Solid(d, new Vector3(9.6f, 0.3f, 0.4f), new Vector3(0.5f, 0.6f, 0.5f));
            ModelosReales.Place("fancy_picture_frame_01", "1k", d, new Vector3(5.85f, 1.6f, 0.002f), 0, Vector3.one * 1.1f);
            Picture(d, 3, new Vector3(9.998f, 1.6f, 4.1f), 270, 0.85f);

            Window(d, true, 0f, 1f, 6.8f, 8.4f, 0.9f, 2.1f);
            Drapes(d, true, 0f, 1f, 6.8f, 8.4f, 2.3f, 0.06f, m.Curtain);
            Window(d, false, 10f, -1f, 1.5f, 3.3f, 0.9f, 2.1f);
            Drapes(d, false, 10f, -1f, 1.5f, 3.3f, 2.3f, 0.06f, m.Curtain);
            Frame(d, true, 5f, 8.0f, 9.6f, 0, 2.2f);
            const float w0 = T / 2;
            Skirting(d, true, 0f, 1f, 0, 5f + w0, 10f);
            Skirting(d, false, 10f, -1f, 0, 0f, 5f - w0);
            Skirting(d, false, 5f + w0, 1f, 0, 0f, 3.53f, 4.77f, 5f - w0);
            Skirting(d, true, 5f - w0, -1f, 0, 5f + w0, 7.93f, 9.67f, 10f);
        }

        static void FurnishLiving(Transform lv)
        {
            const float w0 = T / 2;
            // Mueble bajo y tele grande
            ModelosReales.Place("modern_wooden_cabinet", "2k", lv, new Vector3(0.26f, 0, 8f), 90, new Vector3(0.86f, 0.85f, 0.92f));
            Solid(lv, new Vector3(0.26f, 0.3f, 8f), new Vector3(0.5f, 0.6f, 2.1f));
            Shape("Tele_Cuerpo", lv, new Vector3(0.075f, 1.22f, 8f), Formas.Rounded(new Vector3(0.05f, 0.92f, 1.62f), 0.012f), m.Tv);
            Shape("Tele_Soporte", lv, new Vector3(0.026f, 1.22f, 8f), Formas.Rounded(new Vector3(0.05f, 0.4f, 0.4f), 0.01f), m.Plastic);
            Solid(lv, new Vector3(0.06f, 1.22f, 8f), new Vector3(0.1f, 0.92f, 1.62f));
            Shape("Tele_Led", lv, new Vector3(0.101f, 0.772f, 8.0f), Formas.Rounded(new Vector3(0.003f, 0.006f, 0.02f), 0.001f), m.Led);
            ModelosReales.Place("ceramic_vase_01", "1k", lv, new Vector3(0.27f, 0.575f, 7.15f), 40, Vector3.one * 0.75f);
            ModelosReales.Place("gamepad", "1k", lv, new Vector3(0.3f, 0.577f, 8.55f), 110, Vector3.one * 0.42f);
            Shape("Consola", lv, new Vector3(0.24f, 0.6f, 8.78f), Formas.Rounded(new Vector3(0.22f, 0.045f, 0.28f), 0.008f), m.Plastic);

            // Sillón mirando la tele, mesa ratona y alfombra
            var sofa = ModelosReales.Place("sofa_03", "2k", lv, new Vector3(2.98f, 0, 8f), 270, new Vector3(0.86f, 0.86f, 0.9f));
            Solid(lv, new Vector3(2.95f, 0.22f, 8f), new Vector3(0.82f, 0.44f, 2.3f));
            Solid(lv, new Vector3(3.27f, 0.55f, 8f), new Vector3(0.22f, 0.9f, 2.3f));
            var seat = ModelosReales.Shelves(sofa, new Vector3(2.75f, 0, 8.3f));
            if (seat.Count > 0) sofaSeat = seat[0];
            Debug.Log("[Batch] Sillon: asiento a " + sofaSeat.ToString("F3"));
            ModelosReales.Place("modern_coffee_table_01", "1k", lv, new Vector3(1.42f, 0, 8f), 90, new Vector3(0.95f, 1f, 0.92f));
            Solid(lv, new Vector3(1.42f, 0.2f, 8f), new Vector3(0.55f, 0.4f, 1.14f));
            var mag = ModelosReales.Place("binder_notebook", "1k", lv, new Vector3(1.42f, 0.392f, 7.9f), 97, Vector3.one);
            ModelosReales.Remove(mag, n => n.EndsWith("_closed"));
            var cup = ModelosReales.Place("tea_set_01", "1k", lv, new Vector3(1.36f + 0.153f, 0.392f, 8.36f - 0.048f), 0, Vector3.one);
            ModelosReales.Remove(cup, n => n != "tea_set_01_cup_small_01");
            ModelosReales.Place("modern_arm_chair_01", "2k", lv, new Vector3(1.72f, 0, 10.25f), 190, Vector3.one * 0.92f);
            Solid(lv, new Vector3(1.72f, 0.4f, 10.27f), new Vector3(0.72f, 0.8f, 0.78f));

            // Biblioteca contra la escalera y cuadros
            const float sx = 6f - T;
            var shelves = ModelosReales.Place("wooden_display_shelves_01", "1k", lv, new Vector3(sx - 0.19f, 0, 6.45f), 270, Vector3.one);
            Solid(lv, new Vector3(sx - 0.19f, 0.78f, 6.45f), new Vector3(0.38f, 1.56f, 1.08f));
            var ys = new List<float>();
            foreach (float y in ModelosReales.Shelves(shelves, new Vector3(sx - 0.19f, 0, 6.45f)))
                if (ys.Count == 0 || ys[ys.Count - 1] - y > 0.15f) ys.Add(y);
            Debug.Log("[Batch] Biblioteca: " + string.Join(" ", ys.ConvertAll(y => y.ToString("F2"))));
            float Y(int i) => ys[Mathf.Clamp(i, 0, ys.Count - 1)];
            // Cada cosa en su cubículo (tres columnas), sin asomarse por los costados
            const float depth = 0.3f, wide = 0.3f;
            void Books(int level, float z, System.Predicate<int> outside)
            {
                var b = ModelosReales.Place("book_encyclopedia_set_01", "1k", lv, new Vector3(sx - 0.2f, Y(level), z), 270, Vector3.one * 0.95f);
                ModelosReales.Remove(b, n => outside(int.Parse(n.Substring(n.Length - 2))));
                Tuck(b, sx - 0.17f, Y(level), z, depth, 0.3f, wide);
            }
            Books(1, 6.09f, k => k > 6);
            Books(2, 6.45f, k => k <= 6 || k > 13);
            Books(2, 6.81f, k => k > 4);
            if (ys.Count > 3) Books(3, 6.09f, k => k <= 9);
            ModelosReales.Place("ceramic_vase_01", "1k", lv, new Vector3(sx - 0.19f, Y(0), 6.2f), 0, Vector3.one * 0.7f);
            Tuck(Standing(lv, 1, new Vector3(sx - 0.2f, Y(1), 6.81f), 260, 0.9f), sx - 0.2f, Y(1), 6.81f, depth, 0.28f, 0.26f);
            ModelosReales.Place("potted_plant_04", "1k", lv, new Vector3(sx - 0.19f, Y(0), 6.72f), 120, Vector3.one);

            // Cajonera del otro lado, con velador y foto
            ModelosReales.Place("vintage_wooden_drawer_01", "1k", lv, new Vector3(9.68f, 0, 8.3f), 270, new Vector3(0.66f, 0.75f, 0.6f));
            Solid(lv, new Vector3(9.68f, 0.41f, 8.3f), new Vector3(0.6f, 0.82f, 1.14f));
            Standing(lv, 2, new Vector3(9.72f, 0.818f, 8.5f), 255, 0.9f);
            Picture(lv, 2, new Vector3(9.998f, 1.65f, 8.3f), 270, 1.1f);
            ModelosReales.Place("potted_plant_01", "1k", lv, new Vector3(0.42f, 0, 5.5f), 130, Vector3.one * 1.1f);
            Solid(lv, new Vector3(0.42f, 0.3f, 5.5f), new Vector3(0.5f, 0.6f, 0.5f));

            // Entrada: perchero con un abrigo, felpudo y mesita con las llaves
            var rack = Placed("Perchero_Entrada", lv, new Vector3(9.55f, 0, 10.55f), 0);
            Shape("Palo", rack, Vector3.zero, Formas.Lathe(new(0.001f, 0f), new(0.05f, 0f), new(0.03f, 0.08f), new(0.022f, 0.2f), new(0.02f, 1.6f), new(0.028f, 1.68f), new(0.016f, 1.74f), new(0.03f, 1.78f), new(0.001f, 1.82f)), m.DarkWood);
            for (int i = 0; i < 4; i++)
            {
                var rot = new Vector3(0, i * 90 + 20, 0);
                Shape("Pie", rack, Vector3.zero, Formas.Tube(0.016f, new(0, 0.16f, 0), new(0, 0.12f, 0.1f), new(0, 0.03f, 0.2f), new(0, 0.016f, 0.25f)), m.DarkWood, rot);
                Shape("Gancho", rack, Vector3.zero, Formas.Tube(0.01f, new(0, 1.62f, 0), new(0, 1.6f, 0.07f), new(0, 1.66f, 0.13f), new(0, 1.72f, 0.135f)), m.DarkWood, rot);
            }
            float Coat(Vector3 p)
            {
                float k = Mathf.Clamp01((1.62f - p.y) / 0.9f);
                float d = Ellipsoid(new Vector3(p.x, 0, p.z), Vector3.zero, new Vector3(0.05f + k * 0.15f, 1f, 0.035f + k * 0.055f)) * 0.8f;
                d = Mathf.Max(d, Mathf.Max(0.72f - p.y + 0.02f * Mathf.Sin(p.x * 30f), p.y - 1.64f));
                return d + 0.011f * Mathf.Sin(Mathf.Atan2(p.x, p.z * 2f) * 9f + p.y * 3f) * k;
            }
            Shape("Abrigo_Mama", rack, new Vector3(-0.06f, 0.02f, -0.14f), Save("Abrigo_Perchero", new Vector3(-0.26f, 0.66f, -0.16f), new Vector3(0.26f, 1.68f, 0.16f), 0.012f, Coat, (p, nn) => new Vector2(Mathf.Atan2(p.x, p.z) * 0.6f, p.y * 2.2f)), m.Clothes, new Vector3(0, 30, 0));
            Solid(rack, new Vector3(0, 0.9f, -0.04f), new Vector3(0.34f, 1.8f, 0.34f));
            Block("Felpudo", lv, new Vector3(7.05f, 0, 10.2f), new Vector3(7.95f, 0.012f, 10.78f), m.Backpack, false);
            ModelosReales.Place("side_table_tall_01", "1k", lv, new Vector3(8.45f, 0, 10.76f), 0, Vector3.one);
            Solid(lv, new Vector3(8.45f, 0.4f, 10.78f), new Vector3(0.34f, 0.8f, 0.34f));
            Shape("Platito_Llaves", lv, new Vector3(8.45f, 0.761f, 10.74f), PlateMesh(), loza).transform.localScale = Vector3.one * 0.6f;
            foreach (float kr in new[] { 10f, 60f, 115f }) Shape("Llave", lv, new Vector3(8.45f, 0.772f, 10.74f), Formas.Rounded(new Vector3(0.012f, 0.002f, 0.055f), 0.0009f), chrome, new Vector3(0, kr, 0));

            Window(lv, true, 11f, -1f, 2.0f, 3.6f, 0.9f, 2.1f);
            Drapes(lv, true, 11f, -1f, 2.0f, 3.6f, 2.3f, 0.06f, m.Curtain);
            Frame(lv, true, 11f + w0, 7.0f, 8.0f, 0, 2.1f);
            Skirting(lv, true, 11f, -1f, 0, 0f, 6.93f, 8.07f, 10f);
            Skirting(lv, false, 0f, 1f, 0, 5f + w0, 11f);
            Skirting(lv, false, 10f, -1f, 0, 5f + w0, 11f);
            Skirting(lv, true, 5f + w0, 1f, 0, 0f, 0.93f, 2.27f, 6f - T, 7.2f + T, 7.93f, 9.67f, 10f);
            Skirting(lv, false, 6f - T, -1f, 0, 5f + w0, 7.29f, 8.91f, 9f);
            Skirting(lv, false, 7.2f + T, 1f, 0, 5.4f, 9f);
        }

        // =====================================================================
        // Guitarra eléctrica (Strato blanca y negra) en su stand
        // =====================================================================

        static float Ellipse2(Vector2 p, Vector2 c, Vector2 r) => Ellipsoid(new Vector3(p.x, p.y, 0), new Vector3(c.x, c.y, 0), new Vector3(r.x, r.y, 1f));
        static float Line2(Vector2 p, Vector2 a, Vector2 b, float ra, float rb) => Capsule(new Vector3(p.x, p.y, 0), new Vector3(a.x, a.y, 0), new Vector3(b.x, b.y, 0), ra, rb);

        /// <summary>Silueta del cuerpo: x = a lo ancho (positivo = cuerno largo), y = desde la base.</summary>
        static float StratShape(Vector2 p)
        {
            float d = Ellipse2(p, new Vector2(-0.004f, 0.112f), new Vector2(0.163f, 0.112f));
            d = Union(d, Ellipse2(p, new Vector2(0.004f, 0.29f), new Vector2(0.128f, 0.095f)), 0.09f);
            d = Union(d, Line2(p, new Vector2(0.088f, 0.32f), new Vector2(0.117f, 0.425f), 0.047f, 0.018f), 0.04f);  // cuerno largo
            d = Union(d, Line2(p, new Vector2(-0.084f, 0.31f), new Vector2(-0.113f, 0.368f), 0.044f, 0.019f), 0.035f); // cuerno corto
            d = Cut(d, Ellipse2(p, new Vector2(0.046f, 0.445f), new Vector2(0.034f, 0.085f)), 0.02f);
            return Cut(d, Ellipse2(p, new Vector2(-0.055f, 0.43f), new Vector2(0.034f, 0.1f)), 0.02f);
        }

        /// <summary>El golpeador sigue la silueta, del lado de las perillas y alrededor de los micrófonos.</summary>
        static float StratGuard(Vector2 p)
        {
            float keep = Ellipse2(p, new Vector2(-0.018f, 0.272f), new Vector2(0.115f, 0.112f));
            keep = Union(keep, Line2(p, new Vector2(-0.06f, 0.21f), new Vector2(-0.092f, 0.105f), 0.06f, 0.036f), 0.04f);
            keep = Union(keep, Line2(p, new Vector2(0.06f, 0.31f), new Vector2(0.1f, 0.385f), 0.04f, 0.018f), 0.03f);
            return Mathf.Max(Mathf.Max(StratShape(p) + 0.022f, keep), p.y - 0.392f);
        }

        static void BuildGuitar(Transform g, Vector3 pos)
        {
            var root = Placed("Guitarra", g, pos, 18f); // un poco girada hacia la pieza
            var strings = Group("Cuerdas", root);
            strings.localPosition = new Vector3(0f, 0.2f, 0);
            strings.localRotation = Quaternion.Euler(0f, 0f, -13f);
            var strum = Group("Tocar_Guitarra", root);
            strum.localPosition = new Vector3(0.02f, 0.62f, 0);
            var gc = strum.gameObject.AddComponent<BoxCollider>();
            gc.isTrigger = true; gc.size = new Vector3(0.3f, 0.95f, 0.34f);
            var play = strum.gameObject.AddComponent<SoundProp>();
            play.prompt = "Rasguear la guitarra"; play.clip = "acorde"; play.volume = 0.45f; play.wait = 2f;
            play.comment = "Despacito, que a esta hora me matan.";
            play.part = strings; play.push = new Vector3(0, 0, 0.0012f); play.vibrate = 1.8f;
            var t = Group("Strato", root);
            t.localPosition = new Vector3(0f, 0.2f, 0);
            t.localRotation = Quaternion.Euler(0f, 0f, -13f); // recostada hacia atrás (la guitarra mira hacia -X)
            var white = Mats.Make("Strato_Blanco", new Color(0.84f, 0.83f, 0.79f), 0.9f);
            var black = Mats.Make("Strato_Negro", new Color(0.015f, 0.015f, 0.017f), 0.82f);
            var maple = Mats.Make("Strato_Mastil", new Color(0.7f, 0.5f, 0.27f), 0.62f);

            Shape("Cuerpo", t, Vector3.zero, Save("Strato_Cuerpo", new Vector3(-0.03f, -0.01f, -0.18f), new Vector3(0.03f, 0.46f, 0.18f), 0.004f, p =>
            {
                float side = StratShape(new Vector2(p.z, p.y)) + 0.011f, th = Mathf.Abs(p.x) - 0.0225f + 0.011f;
                return Mathf.Min(Mathf.Max(side, th), 0f) + new Vector2(Mathf.Max(side, 0), Mathf.Max(th, 0)).magnitude - 0.011f;
            }), white);
            Shape("Golpeador", t, Vector3.zero, Save("Strato_Golpeador", new Vector3(-0.0275f, 0.05f, -0.17f), new Vector3(-0.0185f, 0.41f, 0.17f), 0.0018f, p =>
                Mathf.Max(StratGuard(new Vector2(p.z, p.y)), Mathf.Abs(p.x + 0.0228f) - 0.0017f)), black);
            // Micrófonos (el del puente, en diagonal), perillas, llave y puente
            foreach (var (py, tilt) in new[] { (0.335f, 0f), (0.272f, 0f), (0.205f, 13f) })
            {
                var pick = Group("Microfono", t);
                pick.localPosition = new Vector3(-0.0275f, py, 0.002f);
                pick.localRotation = Quaternion.Euler(tilt, 0, 0);
                Shape("Tapa", pick, Vector3.zero, Formas.Rounded(new Vector3(0.008f, 0.019f, 0.083f), 0.0038f), bone);
                for (int i = 0; i < 6; i++)
                    Cyl("Iman", pick, new Vector3(-0.004f, 0, -0.026f + i * 0.0105f), 0.0046f, 0.0016f, chrome).transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            foreach (var (ky, kz) in new[] { (0.176f, -0.078f), (0.133f, -0.093f), (0.09f, -0.1f) })
                Shape("Perilla", t, new Vector3(-0.0245f, ky, kz), Cup(new(0.001f, 0.013f), new(0.0075f, 0.013f), new(0.0085f, 0.006f), new(0.0125f, 0.001f), new(0.001f, 0f)), bone, new Vector3(0, 0, 90));
            Shape("Llave_Micros", t, new Vector3(-0.0245f, 0.205f, -0.094f), Formas.Tube(0.0022f, new(0, 0, 0), new(-0.008f, 0.002f, 0), new(-0.015f, 0.004f, 0)), chrome);
            Sphere("Llave_Tapa", t, new Vector3(-0.041f, 0.2095f, -0.094f), Vector3.one * 0.008f, bone);
            Shape("Puente", t, new Vector3(-0.0265f, 0.148f, 0.002f), Formas.Rounded(new Vector3(0.008f, 0.036f, 0.082f), 0.003f), chrome);
            for (int i = 0; i < 6; i++) Shape("Silleta", t, new Vector3(-0.0318f, 0.15f, -0.024f + i * 0.0105f), Formas.Rounded(new Vector3(0.005f, 0.02f, 0.0092f), 0.0018f), chrome);
            Shape("Palanca", t, new Vector3(-0.03f, 0.14f, -0.035f), Formas.Tube(0.0024f, new(0, 0, 0), new(-0.022f, 0.004f, -0.004f), new(-0.028f, 0.03f, -0.02f), new(-0.03f, 0.11f, -0.034f)), chrome);
            Sphere("Palanca_Punta", t, new Vector3(-0.06f, 0.255f, -0.0695f), new Vector3(0.008f, 0.022f, 0.008f), bone);
            Shape("Ficha", t, new Vector3(-0.0235f, 0.055f, -0.092f), Formas.Rounded(new Vector3(0.005f, 0.028f, 0.05f), 0.0022f), chrome, new Vector3(-35, 0, 0));
            // Mástil de arce, diapasón oscuro, trastes y clavijero
            const float neckTop = 0.825f, scale = neckTop - 0.15f;
            Shape("Mastil", t, new Vector3(-0.0215f, (0.36f + neckTop) / 2, 0.002f), Formas.Rounded(new Vector3(0.021f, neckTop - 0.36f, 0.049f), 0.009f, 1.2f), maple);
            Shape("Diapason", t, new Vector3(-0.0335f, (0.352f + neckTop) / 2, 0.002f), Formas.Rounded(new Vector3(0.005f, neckTop - 0.352f, 0.0495f), 0.0018f, 1.2f), m.DarkWood);
            for (int i = 1; i <= 21; i++)
            {
                float y = neckTop - scale * (1f - Mathf.Pow(2f, -i / 12f));
                Shape("Traste", t, new Vector3(-0.0362f, y, 0.002f), Formas.Rounded(new Vector3(0.0016f, 0.0017f, 0.048f), 0.0007f, 1f, 1), chrome);
                if (i == 3 || i == 5 || i == 7 || i == 9 || i == 12 || i == 15 || i == 17 || i == 19)
                    Cyl("Punto", t, new Vector3(-0.0358f, y + scale * Mathf.Pow(2f, -i / 12f) * 0.029f, 0.002f), 0.0065f, 0.0012f, bone).transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            Shape("Cejuela", t, new Vector3(-0.0355f, neckTop, 0.002f), Formas.Rounded(new Vector3(0.006f, 0.004f, 0.044f), 0.0015f), bone);
            Shape("Clavijero", t, new Vector3(0, neckTop, 0), Save("Strato_Clavijero", new Vector3(-0.035f, -0.02f, -0.07f), new Vector3(-0.008f, 0.2f, 0.07f), 0.0025f, p =>
            {
                var q = new Vector2(p.z, p.y);
                float d = Line2(q, new Vector2(0.002f, -0.01f), new Vector2(0.002f, 0.03f), 0.0235f, 0.026f);
                d = Union(d, Line2(q, new Vector2(0.002f, 0.04f), new Vector2(0.022f, 0.145f), 0.029f, 0.03f), 0.03f);
                d = Union(d, Ellipse2(q, new Vector2(-0.018f, 0.142f), new Vector2(0.03f, 0.032f)), 0.02f);
                d = Cut(d, Ellipse2(q, new Vector2(-0.047f, 0.082f), new Vector2(0.026f, 0.032f)), 0.008f);
                return Mathf.Max(d, Mathf.Abs(p.x + 0.0215f) - 0.0065f);
            }, (p, nn) => new Vector2(p.z * 1.5f, p.y * 1.5f)), maple);
            for (int i = 0; i < 6; i++)
            {
                float y = neckTop + 0.03f + i * 0.0225f, z0 = 0.012f + i * 0.0035f;
                Cyl("Poste", t, new Vector3(-0.031f, y, z0), 0.0062f, 0.009f, chrome).transform.localRotation = Quaternion.Euler(0, 0, 90);
                Shape("Clavija", t, new Vector3(-0.0215f, y, 0.041f + i * 0.0045f), Formas.Rounded(new Vector3(0.009f, 0.015f, 0.016f), 0.0043f), chrome);
                Cyl("Eje", t, new Vector3(-0.0215f, y, 0.031f + i * 0.0045f), 0.004f, 0.012f, chrome).transform.localRotation = Quaternion.Euler(90, 0, 0);
                // Cada cuerda va del puente a la cejuela y de ahí a su clavija
                Shape("Cuerda", strings, Vector3.zero, Formas.Tube(i < 3 ? 0.0009f : 0.0006f, new(-0.0345f, 0.152f, 0.028f - i * 0.0105f), new(-0.0375f, neckTop, 0.0198f - i * 0.0071f), new(-0.0335f, y, z0)), chrome);
            }
            Shape("Boton_Correa", t, new Vector3(0, 0.43f, 0.118f), Cup(new(0.001f, 0.014f), new(0.0065f, 0.013f), new(0.0035f, 0.006f), new(0.005f, 0f), new(0.001f, 0f)), chrome);

            // Stand de metal negro: trípode, caño, apoyos de goma abajo y traba arriba
            var st = Group("Stand", root);
            Vector3 hub = new(0.12f, 0.3f, 0), top = hub + new Vector3(0.083f, 0.45f, 0);
            Shape("Cano", st, Vector3.zero, Formas.Tube(0.0105f, hub, Vector3.Lerp(hub, top, 0.5f), top), rubber);
            foreach (float an in new[] { 90f, 215f, 325f })
            {
                var dir = Quaternion.Euler(0, an, 0) * Vector3.forward;
                var foot = new Vector3(hub.x, 0.012f, 0);
                Shape("Pata", st, Vector3.zero, Formas.Tube(0.0095f, hub, hub + dir * 0.1f + Vector3.down * 0.1f, foot + dir * 0.26f, foot + dir * 0.28f), rubber);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                Shape("Apoyo", st, Vector3.zero, Formas.Tube(0.0115f, hub + new Vector3(0, -0.06f, 0), new(0.07f, 0.2f, s * 0.07f), new(0.05f, 0.178f, s * 0.085f), new(-0.035f, 0.176f, s * 0.088f), new(-0.05f, 0.2f, s * 0.09f)), rubber);
                Shape("Traba", st, top, Formas.Tube(0.0085f, new(0, 0, 0), new(0, 0.004f, s * 0.03f), new(-0.02f, 0.006f, s * 0.04f), new(-0.052f, 0.006f, s * 0.036f)), rubber);
            }
            Solid(root, new Vector3(0.06f, 0.45f, 0), new Vector3(0.3f, 0.9f, 0.36f));
        }
    }
}
