using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// Arma la casa entera en bloques grises (escena "Casa") y el menú principal (escena "MenuPrincipal").
    /// Menú: Juego → Reconstruir la casa y el menú.
    ///
    /// Plano (metros, x = este, z = norte):
    ///   Planta baja (y 0): cocina x0-5 z0-5 · comedor x5-10 z0-5 · living x0-10 z5-11 · entrada al norte.
    ///   Escalera: x6-7.2, sube desde z9 (abajo) hasta z5.4 (arriba).
    ///   Planta alta (y 3): pieza de Luis x0-3.6 z0-4 · baño x3.6-5.6 · pieza de mamá x5.6-10 (baño en suite)
    ///                      · pasillo x0-10 z4-5.4.
    /// </summary>
    public static partial class CasaBuilder
    {
        const string Root = "Assets/_Juego";
        const string CasaPath = Root + "/Escenas/Casa.unity";
        const string MenuPath = Root + "/Escenas/MenuPrincipal.unity";
        const string MatDir = Root + "/Materiales/Greybox";

        const float T = 0.12f;  // grosor de paredes
        const float UP = 3.0f;  // piso de la planta alta
        const float CH = 2.7f;  // alto de cada planta

        static Transform world;
        static Mats m;

        [MenuItem("Juego/Reconstruir la casa y el menú")]
        public static void BuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Reconstruir la casa",
                    "Esto borra las escenas Casa y MenuPrincipal y las arma de nuevo desde cero. ¿Seguimos?",
                    "Sí, reconstruir", "Cancelar")) return;
            BuildAll();
        }

        public static void BuildAll()
        {
            BuildMenuScene();
            BuildHouseScene();
            var scenes = new List<EditorBuildSettingsScene>
            {
                new(MenuPath, true),
                new(CasaPath, true),
                new(Root + "/Escenas/Prototipo_Pieza.unity", false),
            };
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MenuPath);
            Debug.Log("[Casa] Listo: escenas Casa y MenuPrincipal.");
        }

        // =====================================================================
        // Menú principal
        // =====================================================================

        static void BuildMenuScene()
        {
            Directory.CreateDirectory(Root + "/Escenas");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            var cam = new GameObject("Camara_Menu").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.gameObject.AddComponent<AudioListener>();
            new GameObject("Menu").AddComponent<MainMenu>();
            EditorSceneManager.SaveScene(scene, MenuPath);
        }

        // =====================================================================
        // La casa
        // =====================================================================

        static void BuildHouseScene()
        {
            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            m = new Mats();
            FurnitureMats();
            DetailMats();
            SetupLighting();

            world = new GameObject("Casa").transform;
            var systems = new GameObject("Sistemas");
            var refs = systems.AddComponent<CasaRefs>();

            BuildStructure();
            BuildStairs();
            BuildFinishes();
            BuildLuisRoom(refs);
            BuildUpstairs(refs);
            BuildKitchen(refs);
            BuildDiningAndLiving(refs);
            BuildOutside(refs);
            BuildCharacters(refs);
            BuildZones(refs);
            BuildRoomLights(refs);
            BuildTouchables();

            var ui = BuildUI();
            BuildPlayer(refs, ui);
            CuerpoLuis.Build(refs);

            refs.clock = systems.AddComponent<NightClock>();
            refs.clock.startHour = 22;
            refs.clock.startMinute = 30;
            refs.clock.secondsPerGameMinute = 10f;
            systems.AddComponent<PauseMenu>();
            refs.sleep = systems.AddComponent<SleepEffects>();
            BuildVolume();
            systems.AddComponent<NightDirector>().refs = refs;
            HideFromBounce();
            TinyThingsCastNoShadow(); // después: la anterior mira quién no hace sombra

            EditorSceneManager.SaveScene(scene, CasaPath);
        }

        // ---------- Materiales ----------

        class Mats
        {
            public readonly Material Wall, WallDark, Floor, Tile, Ceiling, Wood, DarkWood, Fabric, Sheet, Pillow, Metal, Black,
                Mirror, Curtain, Bark, Leaves, Monitor, LampShade, Grass, Phone, PhoneScreen, Orange, Guitar, Backpack,
                Towel, White, Bulb, Tv, Sofa, Counter, Glass, Jacket, Skin, Dress, Hair, Guard, Shadow, Ghost, Puddle, Cardboard, Pee, Socks, Stone, Clothes, Plastic, Led, Ceramic, Pajama;

            public Mats()
            {
                Wall = Make("Pared", new Color(0.78f, 0.76f, 0.72f), 0.15f);
                WallDark = Make("Pared_Oscura", new Color(0.55f, 0.53f, 0.5f), 0.15f);
                Floor = Make("Piso_Madera", new Color(0.42f, 0.30f, 0.20f), 0.35f);
                Tile = Make("Piso_Ceramica", new Color(0.62f, 0.6f, 0.56f), 0.55f);
                Ceiling = Make("Techo", new Color(0.82f, 0.82f, 0.80f), 0.05f);
                Wood = Make("Madera_Clara", new Color(0.55f, 0.42f, 0.30f), 0.3f);
                DarkWood = Make("Madera_Oscura", new Color(0.25f, 0.17f, 0.11f), 0.3f);
                Fabric = Make("Tela_Frazada", new Color(0.18f, 0.24f, 0.36f), 0.05f);
                Sheet = Make("Sabana", new Color(0.80f, 0.80f, 0.78f), 0.05f);
                Pillow = Make("Almohada", new Color(0.86f, 0.86f, 0.84f), 0.05f);
                Metal = Make("Metal", new Color(0.55f, 0.55f, 0.56f), 0.6f, 0.9f);
                Black = Make("Negro", new Color(0.03f, 0.03f, 0.03f), 0.4f);
                Mirror = Make("Espejo", new Color(0.85f, 0.88f, 0.9f), 0.97f, 1f);
                Curtain = Make("Cortina", new Color(0.30f, 0.12f, 0.12f), 0.05f);
                Bark = Make("Corteza", new Color(0.18f, 0.14f, 0.11f), 0.1f);
                Leaves = Make("Hojas", new Color(0.08f, 0.14f, 0.07f), 0.1f);
                Grass = Make("Pasto", new Color(0.07f, 0.11f, 0.06f), 0.05f);
                Guitar = Make("Guitarra", new Color(0.45f, 0.22f, 0.08f), 0.7f);
                Backpack = Make("Mochila", new Color(0.12f, 0.12f, 0.15f), 0.1f);
                Orange = Make("Naranja_Claude", new Color(0.85f, 0.47f, 0.34f), 0.3f);
                Phone = Make("Celular", new Color(0.05f, 0.05f, 0.06f), 0.8f, 0.3f);
                Towel = Make("Toalla", new Color(0.55f, 0.7f, 0.78f), 0.05f);
                White = Make("Blanco", new Color(0.9f, 0.9f, 0.88f), 0.4f);
                Tv = Make("Tele", new Color(0.02f, 0.02f, 0.02f), 0.8f);
                Sofa = Make("Sillon", new Color(0.32f, 0.3f, 0.27f), 0.05f);
                Counter = Make("Mesada", new Color(0.2f, 0.2f, 0.21f), 0.7f);
                Glass = Make("Vidrio_Roto", new Color(0.8f, 0.85f, 0.9f), 0.95f, 0.2f);
                Jacket = Make("Campera_Cuero", new Color(0.1f, 0.07f, 0.05f), 0.6f);
                Skin = Make("Piel", new Color(0.72f, 0.56f, 0.46f), 0.3f);
                Dress = Make("Ropa_Mariana", new Color(0.45f, 0.38f, 0.42f), 0.1f);
                Hair = Make("Pelo", new Color(0.12f, 0.08f, 0.06f), 0.2f);
                Guard = Make("Uniforme", new Color(0.1f, 0.13f, 0.2f), 0.2f);
                Shadow = Make("Sombra", new Color(0.005f, 0.005f, 0.006f), 0f);
                Ghost = Make("Camison", new Color(0.85f, 0.84f, 0.8f), 0.1f);
                Puddle = Make("Charco", new Color(0.05f, 0.06f, 0.07f), 0.95f);
                Pee = Make("Pis", new Color(0.22f, 0.2f, 0.08f), 0.95f);
                Cardboard = Make("Carton", new Color(0.6f, 0.45f, 0.28f), 0.1f);
                Socks = Make("Medias", new Color(0.85f, 0.85f, 0.85f), 0.05f);
                Stone = Make("Vereda", new Color(0.35f, 0.35f, 0.34f), 0.2f);
                Monitor = MakeEmissive("Monitor_Pantalla", new Color(0.02f, 0.03f, 0.05f), new Color(0.05f, 0.09f, 0.16f) * 0.6f);
                LampShade = MakeEmissive("Lamparita_Pantalla", new Color(0.9f, 0.8f, 0.6f), new Color(1f, 0.62f, 0.3f) * 1.2f);
                Bulb = MakeEmissive("Foco_Techo", new Color(0.9f, 0.9f, 0.85f), new Color(1f, 0.9f, 0.75f) * 1.5f);
                PhoneScreen = MakeUnlit("Celular_Pantalla", new Color(0.03f, 0.04f, 0.08f));
                Clothes = Make("Ropa_Luis", new Color(0.3f, 0.36f, 0.3f), 0.05f);
                Plastic = Make("Plastico_Gris", new Color(0.13f, 0.13f, 0.14f), 0.45f);
                Led = MakeEmissive("Led_Verde", new Color(0.02f, 0.1f, 0.03f), new Color(0.1f, 0.9f, 0.25f) * 1.2f);
                Pajama = Make("Pijama", new Color(0.16f, 0.18f, 0.26f), 0.05f);
                Ceramic = Make("Ceramica_Lampara", new Color(0.32f, 0.4f, 0.38f), 0.75f);

                // Texturas reales (ambientCG): cuántos metros mide cada imagen y hacia dónde va la veta
                void D(Material mat, string asset, Color tint, float meters, int grain, float normal = 1f, float smooth = 1f)
                {
                    ModelosReales.Dress(mat, asset, tint, normal, smooth);
                    Tiled[mat] = (meters, grain);
                }
                D(Wall, "PaintedPlaster017", new Color(1f, 0.95f, 0.86f), 2.5f, 0, 0.3f, 0.8f);
                D(WallDark, "PaintedPlaster017", new Color(0.7f, 0.67f, 0.62f), 2.5f, 0, 0.3f, 0.8f);
                D(Ceiling, "PaintedPlaster017", new Color(1f, 0.98f, 0.94f), 2.5f, 0, 0.25f, 0.4f);
                D(Floor, "WoodFloor070", Color.white, 1.8f, 0);
                D(Wood, "Wood092", new Color(0.72f, 0.62f, 0.55f), 1.2f, 2);
                D(DarkWood, "Wood051", Color.white, 1.2f, 1);
                D(Fabric, "Fabric030", new Color(0.62f, 0.78f, 1f), 0.5f, 0);
                D(Sheet, "Fabric032", new Color(0.9f, 0.88f, 0.84f), 0.25f, 0, 0.5f);
                D(Pillow, "Fabric032", new Color(0.97f, 0.95f, 0.92f), 0.25f, 0, 0.5f);
                D(Curtain, "Fabric061", new Color(0.62f, 0.24f, 0.22f), 0.4f, 0);
                D(Towel, "Fabric084", new Color(1f, 0.82f, 0.66f), 0.4f, 0);
                D(Clothes, "Fabric061", new Color(0.4f, 0.52f, 0.42f), 0.3f, 0);
                D(Pajama, "Fabric030", new Color(0.55f, 0.62f, 0.9f), 0.2f, 0);
                D(Backpack, "Fabric030", new Color(0.5f, 0.5f, 0.6f), 0.3f, 0);
                D(Grass, "Grass003", new Color(0.42f, 0.5f, 0.42f), 2.5f, 0, 1f, 0.5f);
                D(Bark, "Bark012", new Color(0.75f, 0.7f, 0.66f), 0.8f, 0, 1f, 0.6f);
                D(Tile, "Tiles139", new Color(0.86f, 0.8f, 0.72f), 1.8f, 0);
                D(Guitar, "Wood092", new Color(0.85f, 0.6f, 0.42f), 0.6f, 2, 0.5f, 1f);
                // Los charcos dejan ver el piso
                foreach (var (wet, c) in new[] { (Puddle, new Color(0.3f, 0.36f, 0.42f, 0.34f)), (Pee, new Color(0.78f, 0.58f, 0.08f, 0.5f)) })
                {
                    wet.SetColor("_BaseColor", c);
                    wet.SetFloat("_Surface", 1f); wet.SetFloat("_Blend", 0f); wet.SetFloat("_ZWrite", 0f);
                    wet.SetFloat("_SrcBlend", (float)BlendMode.One); wet.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    wet.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); wet.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                    wet.SetOverrideTag("RenderType", "Transparent");
                    wet.renderQueue = (int)RenderQueue.Transparent - 10;
                }
                // El espejo muestra lo que ve su cámara (MirrorView), apenas más apagado y verdoso que la pieza
                Mirror.shader = Shader.Find("Universal Render Pipeline/Unlit");
                Mirror.SetColor("_BaseColor", new Color(0.74f, 0.8f, 0.78f));
                Mirror.SetFloat("_Cull", 0f);
                // Las telas se ven de los dos lados
                foreach (var cloth in new[] { Fabric, Sheet, Curtain, Towel, Clothes, Pajama, LampShade }) cloth.SetFloat("_Cull", 0f);
            }

            /// <summary>Materiales con textura de tamaño real: metros por imagen y sentido de la veta.</summary>
            public readonly Dictionary<Material, (float meters, int grain)> Tiled = new();

            public static Material Make(string name, Color color, float smoothness, float metallic = 0f)
            {
                string path = MatDir + "/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = Shader.Find("Universal Render Pipeline/Lit");
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_Metallic", metallic);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            static Material MakeEmissive(string name, Color color, Color emission)
            {
                var mat = Make(name, color, 0.5f);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                mat.SetColor("_EmissionColor", emission);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            static Material MakeUnlit(string name, Color color)
            {
                string path = MatDir + "/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = Shader.Find("Universal Render Pipeline/Unlit");
                mat.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(mat);
                return mat;
            }
        }

        /// <summary>Para los otros archivos que arman piezas de la casa.</summary>
        internal static Material MakeMat(string name, Color color, float smoothness) => Mats.Make(name, color, smoothness);

        // ---------- Helpers ----------

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material mat, bool collider = true, bool isStatic = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : world, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (m.Tiled.TryGetValue(mat, out var tile))
                go.GetComponent<MeshFilter>().sharedMesh = Formas.TiledCube(center, size, tile.meters, tile.grain);
            go.isStatic = isStatic;
            return go;
        }

        /// <summary>Un objeto con una forma propia (tela, pieza torneada...). Sin colisión.</summary>
        static GameObject Shape(string name, Transform parent, Vector3 pos, Mesh mesh, Material mat, Vector3 euler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : world, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Caja invisible para chocar y para tapar el rayo de mirar.</summary>
        static void Solid(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("Colision");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Caja definida por sus dos esquinas (más fácil para paredes y pisos).</summary>
        static GameObject Block(string name, Transform parent, Vector3 min, Vector3 max, Material mat, bool collider = true)
            => Box(name, parent, (min + max) * 0.5f, max - min, mat, collider);

        static GameObject Cyl(string name, Transform parent, Vector3 center, float diameter, float height, Material mat, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : world, false);
            go.transform.localPosition = center;
            go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Sphere(string name, Transform parent, Vector3 center, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : world, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static Transform Group(string name, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent != null ? parent : world, false);
            return t;
        }

        static Transform Point(string name, Vector3 pos, float yaw = 0f, Transform parent = null)
        {
            var t = Group(name, parent);
            t.position = pos;
            t.rotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        /// <summary>Un hueco en una pared: de "a" a "b" a lo largo de la pared, de "bottom" a "top" de alto (relativo al piso).</summary>
        struct Hole
        {
            public float a, b, bottom, top;
            public Hole(float a, float b, float bottom, float top) { this.a = a; this.b = b; this.bottom = bottom; this.top = top; }
        }

        /// <summary>Pared a lo largo de X (fija en z), con huecos para puertas y ventanas.</summary>
        static void WallX(string name, float z, float x0, float x1, float y0, float h, Material mat, params Hole[] holes)
            => WallAlong(name, true, z, x0, x1, y0, h, mat, holes);

        /// <summary>Pared a lo largo de Z (fija en x).</summary>
        static void WallZ(string name, float x, float z0, float z1, float y0, float h, Material mat, params Hole[] holes)
            => WallAlong(name, false, x, z0, z1, y0, h, mat, holes);

        static void WallAlong(string name, bool alongX, float fixedCoord, float s0, float s1, float y0, float h, Material mat, Hole[] holes)
        {
            var g = Group(name);
            var list = new List<Hole>(holes);
            list.Sort((p, q) => p.a.CompareTo(q.a));
            float cursor = s0;
            int i = 0;
            void Piece(float a, float b, float yb, float yt)
            {
                if (b - a < 0.01f || yt - yb < 0.01f) return;
                Vector3 min = alongX ? new Vector3(a, yb, fixedCoord - T / 2) : new Vector3(fixedCoord - T / 2, yb, a);
                Vector3 max = alongX ? new Vector3(b, yt, fixedCoord + T / 2) : new Vector3(fixedCoord + T / 2, yt, b);
                Block("Tramo_" + (i++), g, min, max, mat);
            }
            foreach (var hole in list)
            {
                Piece(cursor, hole.a, y0, y0 + h);
                Piece(hole.a, hole.b, y0, y0 + hole.bottom);         // antepecho
                Piece(hole.a, hole.b, y0 + hole.top, y0 + h);        // dintel
                cursor = hole.b;
            }
            Piece(cursor, s1, y0, y0 + h);
        }

        static Door MakeDoor(string name, Vector3 hinge, float width, float openSign, float startAngle, bool locked = false, string lockedThought = "", float height = 2.045f)
        {
            var pivot = Group(name);
            pivot.position = hinge;
            var leaf = Box("Hoja", pivot, new Vector3(-width / 2, height / 2 + 0.004f, 0f), new Vector3(width - 0.02f, height - 0.008f, 0.04f), m.Wood, true, false);
            // Picaportes con su chapa y la cerradura; giran al usarlos
            var handles = new List<Transform>();
            foreach (float side in new[] { -1f, 1f })
            {
                var at = new Vector3(-width + 0.085f, 1.0f, side * 0.02f);
                Shape("Chapa", pivot, at + new Vector3(0, -0.035f, side * 0.003f), Formas.Rounded(new Vector3(0.042f, 0.2f, 0.007f), 0.003f), brass);
                Box("Cerradura", pivot, at + new Vector3(0, -0.095f, side * 0.0068f), new Vector3(0.006f, 0.018f, 0.001f), m.Black, false, false);
                var h = Group("Picaporte", pivot);
                h.localPosition = at;
                Shape("Manija", h, Vector3.zero, Formas.Tube(0.0085f, new(0, 0, side * 0.004f), new(0, 0, side * 0.03f), new(0.006f, 0, side * 0.046f), new(0.03f, -0.001f, side * 0.052f), new(0.075f, 0.001f, side * 0.052f), new(0.115f, -0.004f, side * 0.05f)), brass);
                Shape("Roseta", h, Vector3.zero, Formas.Lathe(new(0.011f, 0.022f), new(0.014f, 0.012f), new(0.02f, 0.006f), new(0.02f, 0f)), brass, new Vector3(side * 90f, 0, 0));
                handles.Add(h);
            }
            // Tableros en relieve, de los dos lados
            foreach (float side in new[] { -1f, 1f })
                foreach (var (py, ph) in new[] { (0.5f, 0.72f), (1.46f, 0.9f) })
                    Shape("Tablero", pivot, new Vector3(-width / 2, py, side * 0.018f), Formas.Rounded(new Vector3(width - 0.24f, ph, 0.02f), 0.008f, 1.2f), m.Wood);
            var door = pivot.gameObject.AddComponent<Door>();
            door.handles = handles.ToArray();
            door.openAngle = 95f * openSign;
            door.startAngle = startAngle * openSign;
            door.locked = locked;
            door.lockedThought = lockedThought;
            return door;
        }

        /// <summary>Hoja de ventana con vidrio: "dir" dice para qué lado del eje Z crece desde la bisagra. Se abre para adentro.</summary>
        static Door Sash(string name, Transform parent, Vector3 hinge, float width, float height, float dir)
        {
            var pivot = Group(name, parent);
            pivot.position = hinge;
            const float f = 0.032f;
            Vector3 C(float y, float z) => new Vector3(0, y, z * dir);
            Box("Liston", pivot, C(f / 2, width / 2), new Vector3(0.03f, f, width), m.Wood, false, false);
            Box("Liston", pivot, C(height - f / 2, width / 2), new Vector3(0.03f, f, width), m.Wood, false, false);
            Box("Liston", pivot, C(height / 2, f / 2), new Vector3(0.03f, height, f), m.Wood, false, false);
            Box("Liston", pivot, C(height / 2, width - f / 2), new Vector3(0.03f, height, f), m.Wood, false, false);
            var g = Box("Vidrio_Hoja", pivot, C(height / 2, width / 2), new Vector3(0.004f, height - f, width - f), ModelosReales.Glass(), false, false);
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var d = pivot.gameObject.AddComponent<Door>();
            d.openAngle = 100f * dir;
            d.speed = 160f;
            return d;
        }

        static InteractableHook Hook(string name, Vector3 center, Vector3 size, string prompt, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : world, false);
            go.transform.position = center;
            var col = go.AddComponent<BoxCollider>();
            var ls = go.transform.lossyScale;
            col.size = new Vector3(size.x / ls.x, size.y / ls.y, size.z / ls.z);
            col.isTrigger = true;
            var hook = go.AddComponent<InteractableHook>();
            hook.prompt = prompt;
            return hook;
        }

        static Light PointLight(string name, Vector3 pos, Color color, float intensity, float range, bool shadows, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : world, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowNearPlane = 0.15f;
            return l;
        }

        /// <summary>
        /// La poca luz que deja ver con todo apagado. Va de arriba hacia abajo: si alumbra el techo,
        /// parece que la lámpara estuviera prendida.
        /// </summary>
        static Light FillLight(string name, Vector3 pos, Color color, float intensity, float range, Transform parent)
        {
            var l = PointLight(name, pos, color, intensity * 3.2f, range * 1.2f, false, parent);
            l.type = LightType.Spot;
            l.spotAngle = 168f;
            l.innerSpotAngle = 70f;
            l.transform.rotation = Quaternion.Euler(90, 0, 0);
            return l;
        }

        static ZoneTrigger Zone(string name, Vector3 min, Vector3 max)
        {
            var go = new GameObject("Zona_" + name);
            go.transform.SetParent(world, false);
            go.transform.position = (min + max) / 2;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = max - min;
            var z = go.AddComponent<ZoneTrigger>();
            z.zoneName = name;
            return z;
        }

        // ---------- Iluminación ----------

        static void SetupLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.155f, 0.165f, 0.22f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.15f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.025f, 0.032f, 0.06f);
            RenderSettings.fogDensity = 0.03f;

            const string lightingPath = Root + "/Escenas/Casa_Lighting.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(lightingPath);
            if (settings == null)
            {
                settings = new LightingSettings { name = "Casa_Lighting" };
                AssetDatabase.CreateAsset(settings, lightingPath);
            }
            settings.bakedGI = false;
            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;
        }

        /// <summary>
        /// La luz que rebota sale del centro de cada lámpara: el globo, las pantallas y los vidrios la taparían.
        /// Se los pone en otra capa de dibujo para que los rayos los atraviesen.
        /// </summary>
        static void HideFromBounce()
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                if (r.shadowCastingMode == ShadowCastingMode.Off) r.renderingLayerMask = 2u;
        }

        static void BuildVolume()
        {
            const string path = Root + "/Escenas/Casa_Volume.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(1.1f);
            color.contrast.Override(12f);
            color.saturation.Override(-25f);
            profile.Add<LiftGammaGain>(false).gamma.Override(new Vector4(1f, 1f, 1f, 0.2f)); // aclara las sombras: de noche se tiene que ver algo
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.45f);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.25f);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(0.9f);
            var gi = profile.Add<SurfaceCacheGIVolumeOverride>(false);
            gi.ApplyPreset(SurfaceCacheGIVolumeOverride.PresetQuality.High);
            gi.enabled.Override(true);
            gi.intensity.Override(1.5f);
            gi.volumeSize.Override(48f);
            gi.lightTransportRenderingLayerMask.Override(1u);
            var ssr = profile.Add<ScreenSpaceReflectionVolumeSettings>(false);
            ssr.mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesOnly);
            profile.Add<ChromaticAberration>(true).intensity.Override(0.08f);
            profile.Add<LensDistortion>(true).intensity.Override(0f); // la usan los sustos
            // Desenfoque apagado (lo usa el sueño); está acá para que no se quite del .exe
            var dof = profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(500f);
            dof.gaussianEnd.Override(600f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Postprocesado_Global");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            go.AddComponent<LightBounceGuard>();
            go.AddComponent<Brightness>();
        }

        // ---------- Estructura (pisos, paredes, techos) ----------

        static void BuildStructure()
        {
            var s = Group("Estructura");
            // Planta baja: piso (madera en living, cerámica en cocina y comedor)
            Block("Piso_Cocina_Comedor", s, new Vector3(-T, -0.1f, -T), new Vector3(10 + T, 0, 5), m.Tile);
            Block("Piso_Living", s, new Vector3(-T, -0.1f, 5), new Vector3(10 + T, 0, 11 + T), m.Floor);

            // Losa entre plantas (techo de abajo + piso de arriba), sobre cocina/comedor y el pasillo
            Block("Losa_Alta", s, new Vector3(-T, CH, -T), new Vector3(10 + T, UP - 0.004f, 5.4f), m.Ceiling); // apenas más baja que el piso: si no, se pisan y el parquet desaparece
            Block("Piso_Alto", s, new Vector3(-T, UP - 0.03f, -T), new Vector3(10 + T, UP, 5.4f), m.Floor);

            // Techo del living (con el hueco de la escalera x6-7.2, z5.4-8.4)
            Block("Techo_Living_Oeste", s, new Vector3(-T, CH, 5.4f), new Vector3(6, UP, 11 + T), m.Ceiling);
            Block("Techo_Living_Este", s, new Vector3(7.2f, CH, 5.4f), new Vector3(10 + T, UP, 11 + T), m.Ceiling);
            Block("Techo_Living_Medio", s, new Vector3(6, CH, 8.4f), new Vector3(7.2f, UP, 11 + T), m.Ceiling);

            // Techo de la planta alta
            Block("Techo_Alto", s, new Vector3(-T, UP + CH, -T), new Vector3(10 + T, UP + CH + 0.2f, 5.4f + T), m.Ceiling);

            // --- Paredes planta baja ---
            WallX("Pared_Sur_PB", -T / 2, -T, 10 + T, 0, CH, m.Wall, new Hole(6.8f, 8.4f, 0.9f, 2.1f));
            WallZ("Pared_Oeste_PB", -T / 2, 0, 11, 0, CH, m.Wall, new Hole(2.0f, 3.4f, 1.0f, 2.1f));
            WallX("Pared_Norte_PB", 11 + T / 2, -T, 10 + T, 0, CH, m.Wall, new Hole(7.0f, 8.0f, 0, 2.1f), new Hole(2.0f, 3.6f, 0.9f, 2.1f));
            WallZ("Pared_Este_PB", 10 + T / 2, 0, 11, 0, CH, m.Wall, new Hole(1.5f, 3.3f, 0.9f, 2.1f));
            WallX("Pared_Cocina_Living", 5, 0, 6, 0, CH, m.Wall, new Hole(1.0f, 2.2f, 0, 2.1f));
            WallX("Pared_Comedor_Escalera", 5, 6, 7.2f, 0, CH, m.Wall);
            WallX("Pared_Comedor_Living", 5, 7.2f, 10, 0, CH, m.Wall, new Hole(8.0f, 9.6f, 0, 2.2f));
            WallZ("Pared_Cocina_Comedor", 5, 0, 5, 0, CH, m.Wall, new Hole(3.6f, 4.7f, 0, 2.1f));

            // --- Paredes planta alta ---
            WallX("Pared_Sur_PA", -T / 2, -T, 10 + T, UP, CH, m.Wall, new Hole(6.6f, 8.0f, 0.9f, 2.1f));
            WallZ("Pared_Oeste_PA", -T / 2, 0, 5.4f, UP, CH, m.Wall, new Hole(1.8f, 3.0f, 0.9f, 2.1f));
            WallX("Pared_Norte_PA", 5.4f + T / 2, -T, 10 + T, UP, CH, m.Wall, new Hole(6.0f, 7.2f, 0, CH));
            WallZ("Pared_Este_PA", 10 + T / 2, 0, 5.4f, UP, CH, m.Wall);
            WallX("Pared_Pasillo", 4f, 0, 10, UP, CH, m.Wall,
                new Hole(2.35f, 3.2f, 0, 2.05f),   // pieza de Luis
                new Hole(4.2f, 5.0f, 0, 2.05f),    // baño
                new Hole(9.0f, 9.8f, 0, 2.05f));   // pieza de mamá
            WallZ("Pared_Luis_Bano", 3.6f, 0, 4, UP, CH, m.Wall);
            WallZ("Pared_Bano_Mama", 5.6f, 0, 4, UP, CH, m.Wall);
            WallX("Pared_Suite", 1.8f, 8.2f, 10, UP, CH, m.Wall, new Hole(8.4f, 9.2f, 0, 2.05f));
            WallZ("Pared_Suite_Oeste", 8.2f, 0, 1.8f, UP, CH, m.Wall);

            // --- Hueco de la escalera ---
            WallZ("Escalera_Pared_Oeste", 6 - T / 2, 5.4f, 9.0f, 0, UP + CH, m.Wall);
            WallZ("Escalera_Pared_Este", 7.2f + T / 2, 5.4f, 9.0f, 0, UP + CH, m.Wall);
            Block("Escalera_Fondo_Alto", s, new Vector3(6, CH, 8.4f), new Vector3(7.2f, UP + CH, 8.4f + T), m.Wall);
            Block("Escalera_Techo", s, new Vector3(6 - T, UP + CH, 5.4f), new Vector3(7.2f + T, UP + CH + 0.2f, 8.4f + T), m.Ceiling);
        }

        static void BuildStairs()
        {
            var g = Group("Escalera");
            // Rampa invisible para caminar suave
            float run = 3.6f, rise = UP;
            float len = Mathf.Sqrt(run * run + rise * rise);
            float ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            var ramp = new GameObject("Rampa");
            ramp.transform.SetParent(g, false);
            ramp.transform.position = new Vector3(6.6f, rise / 2 - 0.06f, 9.0f - run / 2);
            ramp.transform.rotation = Quaternion.Euler(ang, 0, 0);
            var col = ramp.AddComponent<BoxCollider>();
            col.size = new Vector3(1.2f, 0.1f, len);
            // Escalones visibles
            int n = 16;
            for (int i = 0; i < n; i++)
            {
                float top = (i + 1) * rise / n;
                float zFar = 9.0f - (i + 1) * run / n;
                float zNear = 9.0f - i * run / n;
                Block("Escalon_" + i, g, new Vector3(6, 0, zFar), new Vector3(7.2f, top, zNear), m.Wood, false);
            }
            StairRail(g);
            DetailStairs(g);
        }

        // ---------- Pieza de Luis (x0-3.6, z0-4, planta alta) ----------

        static void BuildLuisRoom(CasaRefs r)
        {
            var g = Group("Pieza_Luis");
            Vector3 o = new Vector3(1.8f, UP, 2.0f); // centro de la pieza (mismo plano que el prototipo)
            Vector3 P(float x, float y, float z) => o + new Vector3(x, y, z);

            // Ventana (marco) y cortina
            var win = Group("Ventana", g);
            Block("Marco_Abajo", win, new Vector3(-T, UP + 0.9f, 1.8f), new Vector3(0.02f, UP + 0.94f, 3.0f), m.Wood, false);
            Block("Marco_Arriba", win, new Vector3(-T, UP + 2.06f, 1.8f), new Vector3(0.02f, UP + 2.1f, 3.0f), m.Wood, false);
            Block("Marco_Medio", win, new Vector3(-0.08f, UP + 0.9f, 2.38f), new Vector3(0.0f, UP + 2.1f, 2.42f), m.Wood, false);
            Block("Barral", win, new Vector3(0.06f, UP + 2.28f, 1.6f), new Vector3(0.09f, UP + 2.31f, 3.4f), m.Metal, false);
            // Dos hojas con vidrio; la del lado de la cama (sur) es la que se abre
            r.luisSash = Sash("Hoja_Sur", win, new Vector3(-0.045f, UP + 0.94f, 1.8f), 0.58f, 1.12f, 1f);
            Sash("Hoja_Norte", win, new Vector3(-0.045f, UP + 0.94f, 3.0f), 0.58f, 1.12f, -1f);
            r.luisWindow = Hook("Ventana_Luis", new Vector3(0.12f, UP + 1.5f, 2.4f), new Vector3(0.2f, 1.2f, 1.2f), "Abrir la ventana", win);
            r.luisWindowOutside = Point("Afuera_Ventana_Luis", new Vector3(-0.7f, UP + 0.9f, 2.4f), 90f, win);

            var curtainGo = Group("Cortina", g);
            curtainGo.position = new Vector3(0.1f, UP, 2.4f);
            var cloth = Box("Tela", curtainGo, Vector3.zero, Vector3.one, m.Curtain, true, false).transform;
            cloth.GetComponent<MeshFilter>().sharedMesh = Formas.HangingCloth(9, 5f, 5.5f);
            var curtain = curtainGo.gameObject.AddComponent<Curtain>();
            curtain.cloth = cloth;
            curtain.openLocalPos = new Vector3(-0.02f, 1.25f, 0.85f);
            curtain.openLocalScale = new Vector3(0.12f, 2.2f, 0.35f);
            curtain.closedLocalPos = new Vector3(-0.02f, 1.25f, 0.35f);   // deja una rendija del lado sur (z 1.8-2.16)
            curtain.closedLocalScale = new Vector3(0.1f, 2.2f, 1.18f);
            curtain.isClosed = false;
            r.curtain = curtain;

            // Cama mirando a la puerta
            var bedRoot = Group("Cama", g);
            bedRoot.position = P(-0.75f, 0, -1.0f);
            foreach (float sx in new[] { -0.455f, 0.455f })
            {
                Box("Larguero", bedRoot, new Vector3(sx, 0.33f, 0), new Vector3(0.035f, 0.16f, 1.95f), m.DarkWood, false);
                foreach (float sz in new[] { -0.97f, 0.97f })
                    Box("Pata", bedRoot, new Vector3(sx, 0.2f, sz), new Vector3(0.06f, 0.4f, 0.06f), m.DarkWood, false);
            }
            Shape("Colchon", bedRoot, new Vector3(0, 0.49f, 0), Formas.Rounded(new Vector3(0.88f, 0.21f, 1.92f), 0.05f, 0.5f), m.Sheet);
            Shape("Frazada", bedRoot, Vector3.zero, Formas.Blanket(0.482f, -0.42f, 0.955f, 0.602f, 0.24f, 0.5f), m.Fabric);
            Shape("Sabana_Doblada", bedRoot, Vector3.zero, Formas.Blanket(0.482f, -0.46f, -0.24f, 0.602f, 0.2f, 0.25f, 0.022f), m.Sheet);
            Shape("Almohada", bedRoot, new Vector3(0.01f, 0.665f, -0.74f), Formas.Pillow(new Vector3(0.64f, 0.17f, 0.4f), 0.25f), m.Pillow, new Vector3(-4f, 3f, 0));
            Box("Respaldo", bedRoot, new Vector3(0, 0.6f, -0.985f), new Vector3(0.95f, 1.0f, 0.035f), m.DarkWood, false);
            Shape("Respaldo_Borde", bedRoot, new Vector3(0, 1.11f, -0.97f), Formas.Rounded(new Vector3(1.0f, 0.06f, 0.07f), 0.025f, 1.2f), m.DarkWood);
            Box("Piecero", bedRoot, new Vector3(0, 0.38f, 0.985f), new Vector3(0.95f, 0.36f, 0.03f), m.DarkWood, false);
            Shape("Piecero_Borde", bedRoot, new Vector3(0, 0.57f, 0.985f), Formas.Rounded(new Vector3(0.98f, 0.045f, 0.055f), 0.02f, 1.2f), m.DarkWood);
            Solid(bedRoot, new Vector3(0, 0.31f, 0), new Vector3(0.95f, 0.62f, 2.0f));
            Solid(bedRoot, new Vector3(0, 0.6f, -0.98f), new Vector3(0.95f, 1.2f, 0.05f));
            var head = Group("Cabeza_Acostado", bedRoot);
            head.localPosition = new Vector3(0f, 0.85f, -0.72f);
            var stand = Group("Punto_Levantarse", bedRoot);
            stand.localPosition = new Vector3(0.85f, 0f, -0.2f);
            r.bed = bedRoot.gameObject.AddComponent<Bed>();
            r.bed.headPoint = head;
            r.bed.standPoint = stand;

            // Mesa de luz + lamparita (con una hitbox simple que abarca toda la lámpara)
            var ns = Group("Mesa_de_Luz", g);
            ns.position = P(0, 0, -1.7f);
            ModelosReales.Place("painted_wooden_nightstand", "2k", ns, new Vector3(0, 0, 0.02f), 0, new Vector3(0.88f, 0.974f, 0.88f));
            Solid(ns, new Vector3(0, 0.3f, 0), new Vector3(0.45f, 0.6f, 0.4f));
            var lampRoot = Group("Lamparita", ns);
            lampRoot.localPosition = new Vector3(0.08f, 0.6f, 0.02f);
            Shape("Base", lampRoot, Vector3.zero, Formas.Lathe(new(0.001f, 0f), new(0.065f, 0f), new(0.068f, 0.008f), new(0.06f, 0.018f), new(0.03f, 0.028f), new(0.028f, 0.04f),
                new(0.046f, 0.07f), new(0.058f, 0.105f), new(0.057f, 0.135f), new(0.042f, 0.175f), new(0.022f, 0.205f), new(0.015f, 0.225f), new(0.018f, 0.235f), new(0.001f, 0.24f)), m.Ceramic);
            Shape("Cano", lampRoot, Vector3.zero, Formas.Lathe(new(0.006f, 0.23f), new(0.006f, 0.3f), new(0.006f, 0.45f), new(0.001f, 0.455f)), m.Metal);
            var shade = Shape("Pantalla", lampRoot, Vector3.zero, Formas.Lathe(new(0.115f, 0.285f), new(0.117f, 0.29f), new(0.098f, 0.365f), new(0.08f, 0.44f), new(0.078f, 0.445f)), m.LampShade);
            shade.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var lampCol = lampRoot.gameObject.AddComponent<BoxCollider>();
            lampCol.center = new Vector3(0, 0.25f, 0);
            lampCol.size = new Vector3(0.3f, 0.52f, 0.3f);
            var lampLight = PointLight("Luz_Lamparita", Vector3.zero, new Color(1f, 0.66f, 0.38f), 1.7f, 5f, true, lampRoot);
            lampLight.transform.localPosition = new Vector3(0, 0.36f, 0);
            var lamp = lampRoot.gameObject.AddComponent<LampSwitch>();
            lamp.lampLight = lampLight;
            var chain = Group("Cadenita", lampRoot);
            chain.localPosition = new Vector3(0.045f, 0.3f, 0.055f);
            for (int i = 0; i < 9; i++) Sphere("Eslabon", chain, new Vector3(0, -0.004f - i * 0.008f, 0), Vector3.one * 0.0048f, brass);
            Shape("Pomo", chain, new Vector3(0, -0.092f, 0), Formas.Lathe(new(0.001f, 0f), new(0.006f, 0.002f), new(0.0075f, 0.008f), new(0.004f, 0.016f), new(0.001f, 0.018f)), brass);
            lamp.chain = chain;
            lamp.bulbRenderer = shade.GetComponent<Renderer>();
            lamp.isOn = false;
            r.lamp = lamp;

            // Celular arriba de la mesa de luz (cuando lo deja cargando)
            var phoneProp = Box("Celular_Mesa", ns, new Vector3(-0.1f, 0.605f, -0.05f), new Vector3(0.075f, 0.01f, 0.15f), m.Phone, false, false);
            r.phoneOnNightstand = Hook("Agarrar_Celular", phoneProp.transform.position + Vector3.up * 0.05f, new Vector3(0.22f, 0.15f, 0.25f), "Agarrar el celular", phoneProp.transform);
            phoneProp.SetActive(false);

            // Escritorio con la PC
            var desk = Group("Escritorio", g);
            desk.position = P(1.8f - 0.32f, 0, -0.55f);
            ModelosReales.Place("wooden_table_02", "2k", desk, new Vector3(-0.05f, 0, 0), 90, new Vector3(1.06f, 0.95f, 0.88f));
            Solid(desk, new Vector3(-0.05f, 0.72f, 0), new Vector3(0.62f, 0.08f, 1.2f));
            Solid(desk, new Vector3(0.1f, 0.36f, 0), new Vector3(0.3f, 0.7f, 1.2f));
            Shape("Monitor_Base", desk, new Vector3(0.12f, 0.767f, 0), Formas.Rounded(new Vector3(0.17f, 0.014f, 0.24f), 0.006f), m.Plastic);
            Shape("Monitor_Cuello", desk, new Vector3(0.165f, 0.87f, 0), Formas.Rounded(new Vector3(0.025f, 0.2f, 0.06f), 0.008f), m.Plastic);
            Shape("Monitor_Cuerpo", desk, new Vector3(0.14f, 1.06f, 0), Formas.Rounded(new Vector3(0.035f, 0.34f, 0.58f), 0.01f), m.Plastic);
            Solid(desk, new Vector3(0.14f, 1.03f, 0), new Vector3(0.05f, 0.36f, 0.58f));
            var screen = Box("Monitor_Pantalla", desk, new Vector3(0.1208f, 1.065f, 0), new Vector3(0.002f, 0.30f, 0.54f), m.Monitor, false);
            screen.AddComponent<PoweredGlow>();
            screen.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Shape("Teclado", desk, new Vector3(-0.12f, 0.77f, 0), Formas.Rounded(new Vector3(0.15f, 0.018f, 0.44f), 0.006f), m.Plastic);
            var keys = new List<Mesh>();
            void Key(int row, float z, float width) => keys.Add(Formas.Moved(Formas.Rounded(new Vector3(0.019f, 0.009f, width), 0.003f, 1f, 2), new Vector3(-0.052f + row * 0.0255f, 0, z)));
            for (int row = 0; row < 5; row++)
                for (int col = 0; col < 18; col++)
                    if (row != 0 || col < 4 || col > 9) Key(row, 0.2f - col * 0.0235f, 0.019f);
            Key(0, 0.2f - 6.5f * 0.0235f, 0.136f); // barra espaciadora
            Shape("Teclas", desk, new Vector3(-0.12f, 0.782f, 0), Formas.Join("Teclas", keys.ToArray()), m.Black);
            Shape("Mouse", desk, new Vector3(-0.12f, 0.777f, -0.3f), Formas.Rounded(new Vector3(0.105f, 0.034f, 0.06f), 0.0165f), m.Plastic);
            Shape("Gabinete", desk, new Vector3(0.02f, 0.225f, 0.36f), Formas.Rounded(new Vector3(0.42f, 0.44f, 0.19f), 0.008f), m.Plastic);
            Shape("Gabinete_Frente", desk, new Vector3(-0.192f, 0.225f, 0.36f), Formas.Rounded(new Vector3(0.012f, 0.4f, 0.16f), 0.005f), m.Black);
            Shape("Gabinete_Led", desk, new Vector3(-0.199f, 0.39f, 0.31f), Formas.Rounded(new Vector3(0.004f, 0.006f, 0.014f), 0.0015f), m.Led);
            Solid(desk, new Vector3(0.02f, 0.225f, 0.36f), new Vector3(0.42f, 0.44f, 0.19f));
            var notebook = ModelosReales.Place("binder_notebook", "1k", desk, new Vector3(-0.17f, 0.762f, 0.42f), 82, Vector3.one);
            ModelosReales.Remove(notebook, n => n.EndsWith("_closed"));
            var claude = Group("Figurita_Claude", desk);
            claude.localPosition = new Vector3(0.05f, 0.76f, -0.45f);
            Box("Cuerpo", claude, new Vector3(0, 0.035f, 0), new Vector3(0.05f, 0.05f, 0.06f), m.Orange, false);
            foreach (var p in new[] { new Vector3(0.012f, 0.005f, 0.018f), new Vector3(0.012f, 0.005f, -0.018f), new Vector3(-0.012f, 0.005f, 0.018f), new Vector3(-0.012f, 0.005f, -0.018f) })
                Box("Pata", claude, p, new Vector3(0.01f, 0.012f, 0.01f), m.Orange, false);

            // Silla (ritual: no puede quedar vacía)
            var chair = Group("Silla", g);
            chair.position = P(1.8f - 0.95f, 0, -0.45f);
            chair.rotation = Quaternion.Euler(0f, 80f, 0f);
            ModelosReales.Place("SchoolChair_01", "2k", chair, Vector3.zero, 0, Vector3.one * 0.92f);
            Solid(chair, new Vector3(0, 0.22f, 0), new Vector3(0.42f, 0.44f, 0.42f));
            Solid(chair, new Vector3(0, 0.68f, -0.21f), new Vector3(0.42f, 0.46f, 0.06f));
            var chairSpotGo = new GameObject("Lugar_Silla");
            chairSpotGo.transform.SetParent(chair, false);
            chairSpotGo.transform.localPosition = new Vector3(0, 0.6f, 0);
            var chairCol = chairSpotGo.AddComponent<BoxCollider>();
            chairCol.isTrigger = true;
            chairCol.size = new Vector3(0.5f, 0.4f, 0.5f);
            var chairSpot = chairSpotGo.AddComponent<CarrySpot>();
            chairSpot.acceptsItemId = "ropa";
            chairSpot.placePrompt = "Dejar la ropa en la silla";
            var chairAnchor = Group("Ancla", chairSpotGo.transform);
            chairAnchor.localPosition = new Vector3(0, -0.08f, 0.02f);
            chairSpot.anchor = chairAnchor;
            r.chairSpot = chairSpot;

            // Espejo (ritual de la toalla)
            var mirror = Group("Espejo", g);
            mirror.position = P(1.8f - T / 2 - 0.016f, 0, 0.62f); // apoyado en la pared, donde no lo tapa la puerta
            Box("Fondo", mirror, new Vector3(0, 1.25f, 0), new Vector3(0.03f, 1.3f, 0.6f), m.DarkWood);
            foreach (float s in new[] { -1f, 1f })
            {
                Shape("Marco", mirror, new Vector3(-0.012f, 1.25f, s * 0.275f), Formas.Rounded(new Vector3(0.035f, 1.3f, 0.05f), 0.01f, 1.2f), m.DarkWood);
                Shape("Marco", mirror, new Vector3(-0.012f, 1.25f + s * 0.625f, 0), Formas.Rounded(new Vector3(0.035f, 0.05f, 0.6f), 0.01f, 1.2f), m.DarkWood);
            }
            // El vidrio: un plano que mira a la pieza; lo que se ve lo dibuja MirrorView
            var glassMesh = new Mesh { name = "Vidrio_Espejo" };
            glassMesh.vertices = new[] { new Vector3(0, -0.6f, -0.25f), new Vector3(0, -0.6f, 0.25f), new Vector3(0, 0.6f, 0.25f), new Vector3(0, 0.6f, -0.25f) };
            glassMesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            glassMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            glassMesh.RecalculateNormals();
            glassMesh.RecalculateBounds();
            var glassGo = new GameObject("Vidrio");
            glassGo.transform.SetParent(mirror, false);
            glassGo.transform.localPosition = new Vector3(-0.02f, 1.25f, 0);
            glassGo.AddComponent<MeshFilter>().sharedMesh = glassMesh;
            glassGo.AddComponent<MeshRenderer>().sharedMaterial = m.Mirror;
            glassGo.AddComponent<MirrorView>();
            var mirrorSpotGo = new GameObject("Lugar_Espejo");
            mirrorSpotGo.transform.SetParent(mirror, false);
            mirrorSpotGo.transform.localPosition = new Vector3(-0.1f, 1.25f, 0);
            var mcol = mirrorSpotGo.AddComponent<BoxCollider>();
            mcol.isTrigger = true;
            mcol.size = new Vector3(0.2f, 1.3f, 0.65f);
            var mirrorSpot = mirrorSpotGo.AddComponent<CarrySpot>();
            mirrorSpot.acceptsItemId = "toalla";
            mirrorSpot.placePrompt = "Tapar el espejo con la toalla";
            var mirrorAnchor = Group("Ancla", mirrorSpotGo.transform);
            mirrorAnchor.localPosition = new Vector3(0.04f, 0.2f, 0);
            mirrorSpot.anchor = mirrorAnchor;
            r.mirrorSpot = mirrorSpot;
            var mirrorTop = Group("Borde_Espejo", mirror);
            mirrorTop.localPosition = new Vector3(-0.015f, 1.9f, 0);
            mirrorTop.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up); // mira a la pieza

            // Toalla (empieza sobre los pies de la cama) y ropa (tirada en el piso)
            var towel = Box("Toalla", g, P(-0.75f, 0.655f, -0.32f), new Vector3(0.04f, 0.9f, 0.55f), m.Towel, true, false);
            towel.GetComponent<MeshFilter>().sharedMesh = Formas.HangingCloth(3, 1.4f, 2.2f, 0.45f);
            towel.transform.rotation = Quaternion.Euler(0, 0, 90);
            var towelItem = towel.AddComponent<CarryItem>();
            towelItem.itemId = "toalla";
            towelItem.displayName = "la toalla";
            towelItem.holdOffset = new Vector3(-0.25f, -0.3f, 0.5f);
            towelItem.floorEuler = new Vector3(0, 20, 90);
            towelItem.floorLift = 0.02f;
            towelItem.holdEuler = new Vector3(0, 0, 70);
            towelItem.holdScale = new Vector3(1f, 0.5f, 0.6f);
            r.towel = towelItem;
            var towelCloth = towel.AddComponent<TelaEnMano>();
            towelCloth.kind = TelaEnMano.Kind.Toalla;
            towelCloth.cloth = m.Towel;
            towelCloth.mirrorTop = mirrorTop;
            towelCloth.bed = r.bed.transform;
            r.towelFloorPoint = Point("Toalla_Piso", P(1.4f, 0.02f, 0.66f), 0, g);
            r.towelFloorPoint.rotation = Quaternion.Euler(0, 20, 90);

            var clothes = Box("Ropa", g, P(0.2f, 0.06f, 0.6f), new Vector3(0.42f, 0.12f, 0.38f), m.Clothes, true, false);
            clothes.GetComponent<MeshFilter>().sharedMesh = Formas.Heap(0.9f);
            clothes.transform.rotation = Quaternion.Euler(0, -25, 0);
            var clothesItem = clothes.AddComponent<CarryItem>();
            clothesItem.itemId = "ropa";
            clothesItem.displayName = "la ropa";
            clothesItem.holdOffset = new Vector3(-0.2f, -0.32f, 0.45f);
            clothesItem.floorLift = 0.06f;
            clothesItem.holdScale = new Vector3(0.7f, 0.7f, 0.7f);
            r.clothes = clothesItem;
            var clothesCloth = clothes.AddComponent<TelaEnMano>();
            clothesCloth.kind = TelaEnMano.Kind.Ropa;
            clothesCloth.cloth = m.Clothes;
            clothesCloth.denim = denim;
            clothesCloth.chair = chair;
            clothesCloth.backCenter = new Vector3(0, 0.68f, -0.21f); clothesCloth.backSize = new Vector3(0.4f, 0.4f, 0.05f);
            clothesCloth.seatCenter = new Vector3(0, 0.22f, 0.01f); clothesCloth.seatSize = new Vector3(0.38f, 0.44f, 0.38f);
            // La ropa es chata: la zona para apuntarle es más grande que el bulto, así no hay que apuntar al milímetro
            var clothesCol = clothes.GetComponent<BoxCollider>();
            if (clothesCol != null) clothesCol.size = new Vector3(1.4f, 2.6f, 1.4f);
            r.clothesFloorPoint = Point("Ropa_Piso", P(0.9f, 0.06f, -0.7f), -40, g);

            // Repisa con la foto del abuelo
            var shelf = Group("Repisa", g);
            shelf.position = P(1.2f, 1.55f, -2.0f + 0.12f);
            Box("Tabla", shelf, Vector3.zero, new Vector3(0.9f, 0.03f, 0.22f), m.Wood);
            var photo = ModelosReales.Place("standing_picture_frame_02", "1k", shelf, new Vector3(-0.22f, 0.015f, 0.0f), 8, Vector3.one * 0.85f);
            photo.name = "Foto_Abuelo";
            ModelosReales.Swap(photo, "standing_picture_frame_02_artwork", ModelosReales.GrandpaPhoto());
            ModelosReales.Swap(photo, "standing_picture_frame_02_glass", ModelosReales.Glass());
            var books = ModelosReales.Place("book_encyclopedia_set_01", "1k", shelf, new Vector3(0.36f, 0.015f, -0.02f), 0, Vector3.one * 0.95f);
            ModelosReales.Remove(books, n => int.Parse(n.Substring(n.Length - 2)) > 9);

            // Mueble con estantes y cajones contra la pared de la puerta
            var cab = ModelosReales.Place("drawer_cabinet", "2k", g, new Vector3(1.32f, UP, 3.69f), 180, new Vector3(1f, 1f, 0.95f));
            var levels = ModelosReales.Shelves(cab, new Vector3(1.1f, UP, 3.7f));
            Debug.Log("[Batch] Estantes: " + string.Join(" ", levels.ConvertAll(v => (v - UP).ToString("F2"))));
            var books2 = ModelosReales.Place("book_encyclopedia_set_01", "1k", g, new Vector3(0.62f, levels[1], 3.68f), 180, Vector3.one);
            ModelosReales.Remove(books2, n => int.Parse(n.Substring(n.Length - 2)) <= 9);
            var closedBook = ModelosReales.Place("binder_notebook", "1k", g, new Vector3(1.75f, levels[1], 3.66f), 12, Vector3.one);
            ModelosReales.Remove(closedBook, n => !n.EndsWith("_closed"));
            Shape("Caja_Zapatillas", g, new Vector3(1.6f, levels[0] + 0.06f, 3.7f), Formas.Rounded(new Vector3(0.33f, 0.12f, 0.2f), 0.004f), m.Cardboard, new Vector3(0, 6f, 0));
            Shape("Tapa_Zapatillas", g, new Vector3(1.6f, levels[0] + 0.115f, 3.7f), Formas.Rounded(new Vector3(0.34f, 0.03f, 0.21f), 0.004f), m.Cardboard, new Vector3(0, 6f, 0));
            Solid(g, new Vector3(1.32f, UP + 0.94f, 3.7f), new Vector3(1.12f, 1.88f, 0.46f));

            // Pelota abajo de la ventana
            var ball = ModelosReales.Place("dirty_football", "1k", g, new Vector3(0.22f, UP, 2.62f), 40, Vector3.one);
            ModelosReales.Remove(ball, n => !n.EndsWith("LOD0"));

            // Guitarra y mochila
            BuildGuitar(g, new Vector3(3.08f, UP, 0.42f));

            var pack = Group("Mochila", g);
            pack.position = P(-0.2f, 0, 0.95f);
            pack.rotation = Quaternion.Euler(-6f, 25f, 4f);
            Shape("Cuerpo", pack, new Vector3(0, 0.21f, 0), Formas.Rounded(new Vector3(0.31f, 0.42f, 0.17f), 0.075f, 0.3f, 6), m.Backpack);
            Shape("Bolsillo", pack, new Vector3(0, 0.14f, 0.1f), Formas.Rounded(new Vector3(0.24f, 0.22f, 0.09f), 0.04f, 0.3f, 6), m.Backpack);
            Shape("Cierre", pack, new Vector3(0, 0.235f, 0.142f), Formas.Rounded(new Vector3(0.19f, 0.006f, 0.006f), 0.0025f), m.Metal);
            Shape("Manija", pack, new Vector3(0, 0.43f, -0.03f), Formas.Rounded(new Vector3(0.09f, 0.03f, 0.014f), 0.006f), m.Black);
            foreach (float sx in new[] { -0.09f, 0.09f })
                Shape("Tira", pack, new Vector3(sx, 0.23f, -0.092f), Formas.Rounded(new Vector3(0.05f, 0.34f, 0.022f), 0.01f, 0.3f), m.Black);
            Solid(pack, new Vector3(0, 0.2f, 0.02f), new Vector3(0.31f, 0.4f, 0.22f));

            // Zócalos y marco de la puerta
            const float w0 = T / 2;
            Block("Zocalo_Sur", g, new Vector3(0, UP, 0), new Vector3(3.6f, UP + 0.08f, 0.014f), m.DarkWood, false);
            Block("Zocalo_Oeste", g, new Vector3(0, UP, 0), new Vector3(0.014f, UP + 0.08f, 4f - w0), m.DarkWood, false);
            Block("Zocalo_Este", g, new Vector3(3.6f - w0 - 0.014f, UP, 0), new Vector3(3.6f - w0, UP + 0.08f, 4f - w0), m.DarkWood, false);
            Block("Zocalo_Norte", g, new Vector3(0, UP, 4f - w0 - 0.014f), new Vector3(2.28f, UP + 0.08f, 4f - w0), m.DarkWood, false);
            foreach (float zz in new[] { 4f - w0 - 0.009f, 4f + w0 + 0.009f })
            {
                Box("Contramarco", g, new Vector3(2.315f, UP + 1.03f, zz), new Vector3(0.07f, 2.06f, 0.018f), m.Wood, false);
                Box("Contramarco", g, new Vector3(3.235f, UP + 1.03f, zz), new Vector3(0.07f, 2.06f, 0.018f), m.Wood, false);
                Box("Contramarco", g, new Vector3(2.775f, UP + 2.085f, zz), new Vector3(0.99f, 0.07f, 0.018f), m.Wood, false);
            }

            DetailLuis(g);

            // Puerta de la pieza (bisagra del lado este, abre para adentro)
            r.luisDoor = MakeDoor("Puerta_Luis", new Vector3(3.2f, UP, 4.02f), 0.85f, -1f, 85f);

            // Gotera (esquina noroeste) y charco de pis de Gordito
            var leak = Group("Gotera", g);
            leak.position = new Vector3(0.4f, UP, 3.55f);
            var drip = Group("Gota_y_Charco", leak);
            Cyl("Charco", drip, new Vector3(0, 0.003f, 0), 0.5f, 0.004f, m.Puddle);
            var dripSound = Group("Sonido_Gota", drip);
            dripSound.localPosition = new Vector3(0, 2.6f, 0);
            var ls = dripSound.gameObject.AddComponent<LoopSound>();
            ls.clipName = "gota"; ls.category = SoundCategory.Efectos; ls.volume = 0.6f; ls.minDistance = 1f;
            drip.gameObject.SetActive(false);
            r.leakDrip = drip.gameObject;
            var leakSpotGo = new GameObject("Lugar_Gotera");
            leakSpotGo.transform.SetParent(leak, false);
            leakSpotGo.transform.localPosition = new Vector3(0, 0.15f, 0);
            var lcol = leakSpotGo.AddComponent<BoxCollider>();
            lcol.isTrigger = true;
            lcol.size = new Vector3(0.6f, 0.3f, 0.6f);
            var leakSpot = leakSpotGo.AddComponent<CarrySpot>();
            leakSpot.acceptsItemId = "bowl";
            leakSpot.placePrompt = "Poner el bowl abajo de la gotera";
            var leakAnchor = Group("Ancla", leakSpotGo.transform);
            leakAnchor.localPosition = new Vector3(0, -0.1f, 0);
            leakSpot.anchor = leakAnchor;
            leakSpotGo.SetActive(false);
            r.leakSpot = leakSpot;

            CatStuffUpstairs(r, g);

            // Luz de techo y llave
            const float lampScale = 0.62f;
            var ceilingLamp = ModelosReales.Place("modern_ceiling_lamp_01", "1k", g, new Vector3(1.8f, UP + CH - 1.173f * lampScale, 2.0f), 0, Vector3.one * lampScale);
            ModelosReales.Swap(ceilingLamp, "modern_ceiling_globe", m.Bulb);
            ModelosReales.Swap(ceilingLamp, "modern_ceiling_lamp_01_glass", m.Bulb);
            var bulb = ceilingLamp.GetComponentInChildren<Renderer>();
            // El globo blanco deja pasar la luz: brilla donde su textura es clara, sólo con la luz prendida
            var globe = bulb.sharedMaterials[0];
            globe.SetTexture("_EmissionMap", globe.GetTexture("_BaseMap"));
            globe.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.75f));
            globe.EnableKeyword("_EMISSION");
            globe.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            EditorUtility.SetDirty(globe);
            bulb.shadowCastingMode = ShadowCastingMode.Off; // la luz está adentro del globo

            // Reloj de pared arriba del escritorio: da la hora de la noche y su tic tac se escucha en el silencio
            var clock = ModelosReales.Place("wall_clock", "1k", g, new Vector3(3.6f - T / 2 - 0.001f, UP + 1.8f, 1.45f), 270, Vector3.one * 0.9f);
            clock.name = "Reloj_Pared";
            ModelosReales.Swap(clock, "wall_clock_glass", ModelosReales.Glass());
            var wc = clock.AddComponent<WallClock>();
            (Transform, float) HandOf(string suffix)
            {
                foreach (var rr in clock.GetComponentsInChildren<Renderer>())
                    if (rr.name.EndsWith(suffix))
                    {
                        var c = clock.transform.InverseTransformPoint(rr.bounds.center);
                        return (rr.transform, Mathf.Atan2(-c.x, c.y) * Mathf.Rad2Deg);
                    }
                throw new System.Exception("Al reloj le falta una aguja: " + suffix);
            }
            (wc.hourHand, wc.hourStart) = HandOf("hours_hand");
            (wc.minuteHand, wc.minuteStart) = HandOf("minute_hand");
            (wc.secondHand, wc.secondStart) = HandOf("second_hand");
            var cls = clock.AddComponent<LoopSound>();
            cls.clipName = "reloj";
            cls.volume = 0.12f;
            cls.minDistance = 0.8f;

            // Reflejos de la pieza (parquet, espejo, metales)
            var probeGo = new GameObject("Reflejos_Luis");
            probeGo.transform.SetParent(g, false);
            probeGo.transform.position = new Vector3(1.9f, UP + 1.5f, 2.3f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.resolution = 128;
            probe.boxProjection = true;
            probe.size = new Vector3(3.6f, CH, 4f);
            probe.center = new Vector3(1.77f, UP + CH / 2, 1.97f) - probeGo.transform.position;
            probe.nearClipPlane = 0.05f;
            probe.farClipPlane = 12f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = Color.black;
            probeGo.AddComponent<LiveProbe>();

            var roomLight = PointLight("Luz_Techo_Luis", new Vector3(1.8f, UP + CH - 0.46f, 2.0f), new Color(1f, 0.92f, 0.8f), 2.4f, 7f, true, g);
            // El código que Luis está aprendiendo a escribir, abierto en la PC
            var codeGo = new GameObject("Pantalla_Codigo");
            codeGo.transform.SetParent(desk, false);
            codeGo.transform.localPosition = new Vector3(0.119f, 1.065f, 0);
            codeGo.transform.localRotation = Quaternion.Euler(0, 90, 0);
            codeGo.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            codeGo.GetComponent<RectTransform>().sizeDelta = new Vector2(1080, 600);
            codeGo.transform.localScale = Vector3.one * 0.0005f;
            var codeBg = new GameObject("Fondo").AddComponent<Image>();
            codeBg.transform.SetParent(codeGo.transform, false);
            codeBg.rectTransform.sizeDelta = new Vector2(1080, 600);
            codeBg.color = new Color(0.035f, 0.04f, 0.055f);
            var codeText = new GameObject("Codigo").AddComponent<Text>();
            codeText.transform.SetParent(codeGo.transform, false);
            codeText.rectTransform.sizeDelta = new Vector2(1000, 560);
            codeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            codeText.fontSize = 25;
            codeText.color = new Color(0.5f, 0.52f, 0.55f);
            codeText.supportRichText = true;
            const string K = "<color=#7a4f8c>", F = "<color=#4a7396>", C = "<color=#4c6b40>", N = "<color=#8c6a45>", X = "</color>";
            codeText.text = C + "# mi primer jueguito (no tocar)" + X + "\n" + K + "import" + X + " random\n\n" + K + "def" + X + " " + F + "saludar" + X + "(nombre):\n    " + F + "print" + X + "(" + N + "\"hola \"" + X + " + nombre)\n\n"
                + "vidas = " + N + "3" + X + "\nnumero = random." + F + "randint" + X + "(" + N + "1" + X + ", " + N + "10" + X + ")\n\n" + K + "while" + X + " vidas > " + N + "0" + X + ":\n    intento = " + F + "int" + X + "(" + F + "input" + X + "(" + N + "\"numero? \"" + X + "))\n    "
                + K + "if" + X + " intento == numero:\n        " + F + "print" + X + "(" + N + "\"ganaste!!\"" + X + ")\n        " + K + "break" + X + "\n    vidas = vidas - " + N + "1" + X + "\n    " + C + "# por que no anda esto???" + X;

            r.luisRoomSwitch = Switch("Llave_Luis", new Vector3(2.1f, UP + 1.3f, 4f - T / 2 - 0.02f), "tu pieza", new[] { roomLight }, new[] { bulb });
            var pc = desk.gameObject.AddComponent<MonitorPC>();
            pc.roomSwitch = r.luisRoomSwitch;
            pc.screen = codeGo;

            // Recorrido de la figura que pasa por el pasillo (de este a oeste)
            r.doorwayRunPathA = Point("Figura_Desde", new Vector3(5.5f, UP, 4.75f), 270f, g);
            r.doorwayRunPathB = Point("Figura_Hasta", new Vector3(0.6f, UP, 4.75f), 270f, g);
        }

        static LightSwitch Switch(string name, Vector3 pos, string roomName, Light[] lights, Renderer[] bulbs)
        {
            // Las llaves están siempre en paredes a lo largo de X: miran para el lado de la habitación
            bool south = Mathf.Abs(pos.z - (4f + T / 2 + 0.02f)) < 0.01f;
            var go = Group(name);
            go.position = pos + new Vector3(0, 0, south ? -0.0165f : 0.0165f);
            go.rotation = Quaternion.Euler(0, south ? 0 : 180, 0);
            var col = go.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.2f, 0.3f, 0.18f); // más fácil de apuntar
            col.isTrigger = true;
            var sw = go.gameObject.AddComponent<LightSwitch>();
            Shape("Tapa", go, new Vector3(0, 0, 0.005f), Formas.Rounded(new Vector3(0.08f, 0.122f, 0.011f), 0.004f), bone);
            Shape("Hueco", go, new Vector3(0, 0, 0.0108f), Formas.Rounded(new Vector3(0.042f, 0.07f, 0.001f), 0.0004f), m.Black);
            var rocker = Group("Tecla", go);
            rocker.localPosition = new Vector3(0, 0, 0.0105f);
            Shape("Tecla_Cuerpo", rocker, new Vector3(0, 0, 0.0035f), Formas.Rounded(new Vector3(0.038f, 0.066f, 0.013f), 0.004f), m.White);
            sw.rocker = rocker;
            var pilotMat = Mats.Make("Llave_Piloto", new Color(0.2f, 0.06f, 0.01f), 0.4f);
            pilotMat.EnableKeyword("_EMISSION"); pilotMat.SetColor("_EmissionColor", new Color(1f, 0.32f, 0.06f) * 1.6f);
            sw.pilot = Shape("Piloto", rocker, new Vector3(0, -0.02f, 0.0103f), Formas.Rounded(new Vector3(0.011f, 0.004f, 0.0012f), 0.0005f), pilotMat).GetComponent<Renderer>();
            sw.pilot.shadowCastingMode = ShadowCastingMode.Off;
            sw.roomName = roomName;
            sw.lights = lights;
            sw.bulbs = bulbs;
            return sw;
        }

        // ---------- Planta alta: pasillo, baño, pieza de mamá ----------

        static void BuildUpstairs(CasaRefs r)
        {
            var g = Group("Planta_Alta");
            r.bathDoor = MakeDoor("Puerta_Bano", new Vector3(5.0f, UP, 4.02f), 0.8f, -1f, 0f);
            r.momDoor = MakeDoor("Puerta_Mama", new Vector3(9.8f, UP, 4.02f), 0.8f, -1f, 0f);
            r.momBathDoor = MakeDoor("Puerta_Suite", new Vector3(9.2f, UP, 1.78f), 0.8f, 1f, 0f);

            // Pasillo
            Plafon("Foco_Pasillo", g, new Vector3(5f, UP + CH, 4.7f), out var hallBulb);
            var hallLight = PointLight("Luz_Pasillo", new Vector3(5f, UP + CH - 0.3f, 4.7f), new Color(1f, 0.9f, 0.75f), 2.5f, 7f, true, g);
            r.hallSwitch = Switch("Llave_Pasillo", new Vector3(3.45f, UP + 1.3f, 4f + T / 2 + 0.02f), "el pasillo", new[] { hallLight }, new[] { hallBulb });
            r.momDoorKnock = Hook("Tocar_Puerta_Mama", new Vector3(9.4f, UP + 1.1f, 4.2f), new Vector3(0.9f, 1.6f, 0.3f), "Tocar la puerta de mamá", g);
            r.stairsTopPoint = Point("Arriba_Escalera", new Vector3(6.6f, UP, 4.9f), 0, g);

            // Silueta al fondo del pasillo (sólo con la vista borrosa)
            var sil = Group("Silueta_Pasillo", g);
            sil.position = new Vector3(9.75f, UP, 4.75f);
            Cyl("Cuerpo", sil, new Vector3(0, 0.95f, 0), 0.4f, 1.6f, m.Shadow);
            Sphere("Cabeza", sil, new Vector3(0, 1.85f, 0), new Vector3(0.24f, 0.3f, 0.24f), m.Shadow);
            sil.gameObject.SetActive(false);
            r.hallSilhouette = sil.gameObject;

            BuildBathrooms(r, g);
            BuildMomRoom(r, g);
            FinishHallway(g);
        }

        // ---------- Cocina ----------

        static void BuildKitchen(CasaRefs r)
        {
            var g = Group("Cocina");
            FurnishKitchen(g);
            DetailKitchen(g);
            r.sinkTap = kitchenTap;
            r.waterGlass = waterGlass;
            r.shelfBowls = shelfBowls.ToArray();
            r.sinkHook = Hook("Canilla", new Vector3(3.4f, 1.0f, 0.35f), new Vector3(0.7f, 0.4f, 0.5f), "Servir un vaso de agua", g);

            r.sinkStand = Point("Frente_A_La_Bacha", new Vector3(3.4f, 0, 0.95f), 180, g);
            var dirty = Shape("Plato_Sucio", g, new Vector3(3.4f, 0.765f, 0.315f), PlateMesh(), loza, new Vector3(6, 0, 4));
            dirty.SetActive(false);
            SauceSmear(dirty.transform);
            r.dirtyPlate = dirty;

            r.bowlShelfHook = Hook("Agarrar_Bowl", new Vector3(4.7f, 1.45f, 1.8f), new Vector3(0.5f, 0.4f, 1.7f), "Agarrar un bowl", g);

            var bowl = Shape("Bowl_Caido", g, new Vector3(2.6f, 0.05f, 2.9f), Formas.Moved(BowlMesh(), new Vector3(0, -0.05f, 0)), chrome);
            bowl.AddComponent<BoxCollider>().size = new Vector3(0.25f, 0.1f, 0.25f);
            var bowlItem = bowl.AddComponent<CarryItem>();
            bowlItem.itemId = "bowl";
            bowlItem.displayName = "el bowl";
            bowlItem.holdOffset = new Vector3(-0.18f, -0.3f, 0.45f);
            bowlItem.floorLift = 0.05f;
            bowl.SetActive(false);
            r.bowl = bowlItem;
            r.bowlFallPoint = Point("Bowl_Rueda_Hasta", new Vector3(2.4f, 0.05f, 3.4f), 0, g);

            BrokenGlass(r, g);
            CatFlapAndBowls(r, g);

            // La campera del abuelo en el rincón del fondo (y el "hombre sonriendo" que parece de lejos)
            var corner = Group("Rincon_Campera", g);
            corner.position = new Vector3(0.35f, 0, 0.35f);
            Shape("Perchero", corner, Vector3.zero, Formas.Lathe(new(0.001f, 0f), new(0.17f, 0f), new(0.17f, 0.015f), new(0.05f, 0.035f), new(0.022f, 0.08f), new(0.02f, 1.62f), new(0.03f, 1.7f), new(0.014f, 1.75f), new(0.028f, 1.79f), new(0.001f, 1.82f)), m.DarkWood);
            Solid(corner, new Vector3(0, 0.9f, 0), new Vector3(0.34f, 1.8f, 0.34f));
            var real = Group("Campera", corner);
            BuildJacket(real);
            real.rotation = Quaternion.Euler(0, 45, 0);
            r.jacketReal = real.gameObject;
            var man = Group("Hombre_Sonriendo", corner);
            Block("Cuerpo", man, new Vector3(-0.22f, 0.0f, -0.14f), new Vector3(0.22f, 1.6f, 0.14f), m.Shadow, false);
            Sphere("Cabeza", man, new Vector3(0, 1.78f, 0), new Vector3(0.24f, 0.3f, 0.26f), m.Shadow);
            var smile = Block("Sonrisa", man, new Vector3(0.1f, 1.72f, -0.06f), new Vector3(0.13f, 1.74f, 0.06f), m.Ghost, false);
            smile.transform.localRotation = Quaternion.Euler(0, 0, 0);
            man.rotation = Quaternion.Euler(0, 45, 0); // mira hacia la entrada de la cocina
            man.gameObject.SetActive(false);
            r.jacketMan = man.gameObject;
            r.jacketPoint = corner;

            var bulb = HangingLamp(g, 2.5f, 2.5f, CH, 0.55f);
            var l = PointLight("Luz_Cocina", new Vector3(2.5f, CH - 0.3f, 2.5f), new Color(1f, 0.95f, 0.85f), 3.5f, 8f, true, g);
            r.kitchenSwitch = Switch("Llave_Cocina", new Vector3(2.4f, 1.3f, 5f - T / 2 - 0.02f), "la cocina", new[] { l }, new[] { bulb });
            FillLight("Relleno_Cocina", new Vector3(2.5f, 2.5f, 3.2f), new Color(0.5f, 0.55f, 0.75f), 1.05f, 6f, g);
            r.kitchenBehindPoint = Point("Mama_Atras", Vector3.zero, 0, g);
        }

        // ---------- Comedor y living ----------

        static void BuildDiningAndLiving(CasaRefs r)
        {
            var d = Group("Comedor");
            FurnishDining(d);
            DetailDining(d);
            var plate = Shape("Plato", d, new Vector3(7.5f, 0.757f, 1.92f), PlateMesh(), loza);
            Noodles(plate.transform, 1, 0.6f);
            r.dinnerSet = dinnerSet.gameObject;
            r.plateHook = Hook("Llevar_Plato", plate.transform.position, new Vector3(0.4f, 0.2f, 0.4f), "Llevar el plato a la cocina", plate.transform);
            var momPhone = Box("Celular_Mama", d, new Vector3(7.85f, 0.762f, 2.85f), new Vector3(0.075f, 0.01f, 0.15f), m.Phone, false, false);
            r.momPhoneHook = Hook("Celular_Mama_Hook", momPhone.transform.position, new Vector3(0.3f, 0.2f, 0.3f), "", momPhone.transform);
            momPhone.SetActive(false);
            r.dinnerSeat = Point("Asiento_Luis", new Vector3(7.5f, 0, 1.15f), 0, d);
            r.dinnerStand = Point("Luis_Se_Para", new Vector3(6.85f, 0, 0.9f), 0, d);
            r.momDinnerSeat = Point("Asiento_Mama", new Vector3(7.5f, -0.33f, 3.74f), 180, d);
            r.momStand = Point("Mama_Se_Para", new Vector3(6.2f, 0, 4.0f), 270, d);
            var dbulb = HangingLamp(d, 7.5f, 2.5f, CH, 0.72f);
            var dl = PointLight("Luz_Comedor", new Vector3(7.5f, CH - 0.3f, 2.5f), new Color(1f, 0.88f, 0.7f), 4.2f, 9f, true, d);
            r.diningSwitch = Switch("Llave_Comedor", new Vector3(9.8f, 1.3f, 5f - T / 2 - 0.02f), "el comedor", new[] { dl }, new[] { dbulb });
            FillLight("Relleno_Comedor", new Vector3(8.1f, 2.5f, 2.9f), new Color(0.55f, 0.6f, 0.8f), 1.35f, 6f, d);

            var lv = Group("Living");
            FurnishLiving(lv);
            var tableLamp = DetailLiving(lv);
            var tvScreen = Block("Tele_Pantalla", lv, new Vector3(0.099f, 0.8f, 7.22f), new Vector3(0.1025f, 1.65f, 8.78f), m.Black, false);
            r.tvScreen = tvScreen.GetComponent<Renderer>();
            var tvl = PointLight("Luz_Tele", new Vector3(0.9f, 1.2f, 8.0f), new Color(0.55f, 0.7f, 1f), 2.5f, 6f, true, lv);
            tvl.enabled = false;
            r.tvLight = tvl;
            var film = Print(lv, "Tele_1", new Vector3(0.1032f, 1.225f, 8.0f), new Vector3(0, 90, 0), 1.53f, 0.82f).GetComponent<Renderer>();
            var filmMat = Mats.Make("Tele_Imagen", Color.black, 0.5f);
            filmMat.EnableKeyword("_EMISSION"); filmMat.SetColor("_EmissionColor", Color.white);
            filmMat.SetTexture("_EmissionMap", OwnTex("Tele_1"));
            film.sharedMaterial = filmMat;
            film.shadowCastingMode = ShadowCastingMode.Off;
            film.name = "Tele_Imagen";
            r.tv = lv.gameObject.AddComponent<TvScreen>();
            r.tv.picture = film;
            r.tv.glow = r.tvLight;
            r.tv.frames = new[] { OwnTex("Tele_1"), OwnTex("Tele_2"), OwnTex("Tele_3"), OwnTex("Tele_4") };
            r.tvSpeaker = Point("Parlante_Tele", new Vector3(0.3f, 1.2f, 8.0f), 0, lv);
            Shape("Control_Remoto", lv, new Vector3(2.63f, sofaSeat + 0.008f, 8.29f), Formas.Rounded(new Vector3(0.048f, 0.018f, 0.17f), 0.006f), m.Black, new Vector3(0, 8, 0));
            r.tvHook = Hook("Apagar_Tele", new Vector3(0.3f, 1.2f, 8.0f), new Vector3(0.6f, 1.2f, 1.8f), "Apagar la tele", lv);
            r.catOnSofaPoint = Point("Gordito_En_El_Control", new Vector3(2.65f, sofaSeat + 0.02f, 8.3f), 270, lv);
            // Entrada
            r.frontDoor = MakeDoor("Puerta_Calle", new Vector3(8.0f, 0, 11.0f), 1.0f, -1f, 0f, true, "Es de noche. No voy a salir.", 2.092f);
            r.frontDoorHook = Hook("Atender_Puerta", new Vector3(7.5f, 1.1f, 10.75f), new Vector3(1.1f, 1.8f, 0.3f), "Abrir la puerta", lv);
            r.guardPoint = Point("Guardia_Afuera", new Vector3(7.5f, 0, 11.9f), 180, lv);
            var pkg = Block("Paquete_ML", lv, new Vector3(6.28f, 0, 10.62f), new Vector3(6.7f, 0.28f, 10.94f), m.Cardboard);
            Block("Cinta", lv, new Vector3(6.279f, 0.2f, 10.76f), new Vector3(6.701f, 0.2815f, 10.8f), MakeMat("Cinta_Paquete", new Color(0.75f, 0.66f, 0.45f), 0.7f), false).transform.SetParent(pkg.transform, true);
            Block("Etiqueta", lv, new Vector3(6.34f, 0.28f, 10.65f), new Vector3(6.46f, 0.282f, 10.74f), m.White, false).transform.SetParent(pkg.transform, true);
            foreach (var t in pkg.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            pkg.SetActive(false);
            r.package = pkg;
            r.livingStairsPoint = Point("Pie_Escalera", new Vector3(6.6f, 0, 9.8f), 180, lv);

            var lbulb = HangingLamp(lv, 4f, 9.5f, CH, 0.62f);
            var ll = PointLight("Luz_Living", new Vector3(4f, CH - 0.3f, 9.5f), new Color(1f, 0.9f, 0.75f), 6f, 11f, true, lv);
            Plafon("Foco_Entrada", lv, new Vector3(8.6f, CH, 9.4f), out var entryBulb);
            var entryLight = PointLight("Luz_Recibidor", new Vector3(8.6f, CH - 0.3f, 9.4f), new Color(1f, 0.88f, 0.7f), 2.2f, 6f, true, lv);
            var lampLight = PointLight("Luz_Velador_Living", new Vector3(9.72f, 1.2f, 7.95f), new Color(1f, 0.72f, 0.45f), 1.5f, 5f, true, lv);
            r.livingSwitch = Switch("Llave_Living", new Vector3(6.5f, 1.3f, 11f - T / 2 - 0.02f), "el living", new[] { ll, lampLight, entryLight }, new[] { lbulb, tableLamp, entryBulb });
            FillLight("Relleno_Living", new Vector3(4f, 2.5f, 8.2f), new Color(0.55f, 0.6f, 0.82f), 1.3f, 9f, lv);
            FillLight("Relleno_Recibidor", new Vector3(8.6f, 2.5f, 8.2f), new Color(0.55f, 0.6f, 0.82f), 0.85f, 6f, lv);
        }

        // ---------- Afuera, clima ----------

        static void BuildOutside(CasaRefs r)
        {
            var o = Group("Afuera");
            Block("Pasto", o, new Vector3(-40, -0.25f, -40), new Vector3(50, -0.12f, 50), m.Grass);
            Block("Vereda_Entrada", o, new Vector3(6.8f, -0.12f, 11.1f), new Vector3(8.2f, -0.05f, 16f), m.Stone);
            PointLight("Luz_Entrada", new Vector3(7.5f, 2.4f, 11.6f), new Color(1f, 0.8f, 0.5f), 1.2f, 5f, true, o);

            // Árbol junto a la ventana de Luis
            var tree = Group("Arbol", o);
            tree.position = new Vector3(-3.2f, -0.12f, 2.4f);
            Cyl("Tronco", tree, new Vector3(0, 3.5f, 0), 0.45f, 7f, m.Bark);
            Shape("Rama_Grande", tree, Vector3.zero, Formas.Branch(new Vector3(0.1f, 3.6f, -0.1f), new Vector3(1.3f, 4.15f, -0.45f), new Vector3(2.75f, 4.35f, -0.3f), 0.1f, 0.03f), m.Bark);
            Shape("Rama_2", tree, Vector3.zero, Formas.Branch(new Vector3(0f, 4.4f, 0f), new Vector3(0.9f, 5.4f, 0.9f), new Vector3(2.2f, 6.3f, 1.5f), 0.09f, 0.02f), m.Bark);
            Shape("Rama_3", tree, Vector3.zero, Formas.Branch(new Vector3(0f, 4.9f, 0f), new Vector3(0.8f, 6.1f, -0.9f), new Vector3(1.8f, 7.1f, -1.8f), 0.08f, 0.02f), m.Bark);
            r.windowBranch = FiguraVentana.Branch(o, m.Bark, m.Leaves);
            for (int k = 0; k < 2; k++)
                Shape("Copa", tree, new Vector3(0.2f, 7.2f, 0f), Leaves(2600, 5 + k, r =>
                {
                    // Varios montones de hojas, no una pelota
                    int b = r.Next(9);
                    var c = new Vector3(Mathf.Sin(b * 2.4f) * 1.5f, (b % 3) * 0.8f - 0.5f, Mathf.Cos(b * 2.4f) * 1.5f);
                    var d = new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1);
                    return c + d.normalized * Mathf.Sqrt((float)r.NextDouble()) * 1.15f;
                }, 0.17f), m.Leaves);
            BuildNeighbourhood(o);
            DetailOutside(o);

            // "Alguien asomado a la ventana": media cabeza y los deditos contra el vidrio. Está justo donde después se ve la rama
            r.windowHangingFigure = FiguraVentana.Figure(o);

            // Gordito empapado pegado al vidrio (se ve con el rayo)
            var cat = Group("Gordito_Ventana", o);
            cat.position = new Vector3(-0.35f, UP + 0.95f, 2.4f);
            Sphere("Cuerpo", cat, new Vector3(0, 0.25f, 0), new Vector3(0.35f, 0.5f, 0.45f), m.Shadow);
            Sphere("Cabeza", cat, new Vector3(0.05f, 0.6f, 0), new Vector3(0.22f, 0.2f, 0.24f), m.Shadow);
            Block("Oreja_1", cat, new Vector3(0.02f, 0.68f, -0.09f), new Vector3(0.08f, 0.78f, -0.04f), m.Shadow, false);
            Block("Oreja_2", cat, new Vector3(0.02f, 0.68f, 0.04f), new Vector3(0.08f, 0.78f, 0.09f), m.Shadow, false);
            cat.gameObject.SetActive(false);
            r.catSilhouette = cat.gameObject;

            // Luces de la noche
            var moonGo = new GameObject("Luz_Luna");
            moonGo.transform.rotation = Quaternion.Euler(28f, 75f, 0f);
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.45f, 0.55f, 0.85f);
            moon.intensity = 1.1f;
            moon.shadows = LightShadows.Soft;

            var boltGo = new GameObject("Luz_Rayo");
            boltGo.transform.rotation = Quaternion.Euler(35f, 80f, 0f);
            var bolt = boltGo.AddComponent<Light>();
            bolt.type = LightType.Directional;
            bolt.color = new Color(0.85f, 0.9f, 1f);
            bolt.intensity = 9f;
            bolt.shadows = LightShadows.Hard;
            bolt.enabled = false;

            var sunGo = new GameObject("Luz_Manana");
            sunGo.transform.rotation = Quaternion.Euler(25f, 60f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.92f, 0.8f);
            sun.intensity = 2.2f;
            sun.shadows = LightShadows.Soft;
            sun.enabled = false;
            r.morningSun = sun;

            // Grillos y lluvia
            var crickets = new GameObject("Ambiente_Grillos");
            crickets.transform.position = new Vector3(-5f, 1.5f, 3f);
            var cs = crickets.AddComponent<AudioSource>();
            cs.playOnAwake = false;
            cs.spatialBlend = 0.6f;
            cs.minDistance = 6f;
            cs.maxDistance = 40f;
            var cc = crickets.AddComponent<CategorizedSource>();
            cc.category = SoundCategory.Ambiente;
            cc.baseVolume = 1f;
            crickets.AddComponent<NightAmbience>();

            var rain = Group("Lluvia");
            var points = new[]
            {
                Point("Lluvia_Luis", new Vector3(-0.6f, UP + 1.5f, 2.4f), 0, rain),
                Point("Lluvia_Cocina", new Vector3(-0.6f, 1.5f, 2.7f), 0, rain),
                Point("Lluvia_Living", new Vector3(2.8f, 1.5f, 11.6f), 0, rain),
                Point("Lluvia_Comedor", new Vector3(10.6f, 1.5f, 2.4f), 0, rain),
                Point("Lluvia_Mama", new Vector3(7.3f, UP + 1.5f, -0.6f), 0, rain),
                Point("Lluvia_Techo", new Vector3(3f, UP + CH + 0.5f, 2.5f), 0, rain),
            };

            var weatherGo = new GameObject("Clima");
            var w = weatherGo.AddComponent<Weather>();
            w.moon = moon;
            w.lightning = bolt;
            w.rainPoints = points;
            w.crickets = crickets;
            r.weather = w;
            BuildSky(r);
        }

        // ---------- Personajes (bloques grises) ----------

        static void BuildCharacters(CasaRefs r)
        {
            var g = Group("Personajes");

            // Mariana
            var mar = Group("Mariana", g);
            var marBody = Cyl("Cuerpo", mar, new Vector3(0, 0.75f, 0), 0.42f, 1.4f, m.Dress, true);
            Sphere("Cabeza", mar, new Vector3(0, 1.55f, 0), new Vector3(0.22f, 0.27f, 0.24f), m.Skin);
            Block("Pelo", mar, new Vector3(-0.12f, 1.5f, -0.14f), new Vector3(0.12f, 1.72f, 0.06f), m.Hair, false);
            r.mariana = mar.gameObject.AddComponent<Npc>();
            r.mariana.displayName = "Mariana";
            r.mariana.voiceClip = "voz_mujer";
            mar.gameObject.SetActive(false);

            // Gordito
            var cat = Group("Gordito", g);
            Block("Cuerpo", cat, new Vector3(-0.14f, 0.08f, -0.25f), new Vector3(0.14f, 0.32f, 0.25f), m.Black, false);
            Block("Panza", cat, new Vector3(-0.1f, 0.07f, -0.15f), new Vector3(0.1f, 0.2f, 0.15f), m.White, false);
            Block("Cabeza", cat, new Vector3(-0.09f, 0.22f, 0.22f), new Vector3(0.09f, 0.38f, 0.38f), m.Black, false);
            Block("Hocico", cat, new Vector3(-0.05f, 0.23f, 0.37f), new Vector3(0.05f, 0.29f, 0.4f), m.White, false);
            Block("Cola", cat, new Vector3(-0.02f, 0.2f, -0.55f), new Vector3(0.02f, 0.24f, -0.25f), m.Black, false);
            r.gordito = cat.gameObject.AddComponent<Npc>();
            r.gordito.displayName = "Gordito";
            r.gordito.voiceClip = "";
            r.gordito.walkSpeed = 0.9f;
            r.gordito.footsteps = false;
            cat.gameObject.SetActive(false);

            // Guardia
            var gu = Group("Guardia", g);
            Cyl("Cuerpo", gu, new Vector3(0, 0.85f, 0), 0.5f, 1.6f, m.Guard, true);
            Sphere("Cabeza", gu, new Vector3(0, 1.78f, 0), new Vector3(0.24f, 0.28f, 0.26f), m.Skin);
            Block("Gorra", gu, new Vector3(-0.14f, 1.88f, -0.14f), new Vector3(0.14f, 1.96f, 0.22f), m.Guard, false);
            r.guardia = gu.gameObject.AddComponent<Npc>();
            r.guardia.displayName = "Guardia";
            r.guardia.voiceClip = "voz_grave";
            gu.gameObject.SetActive(false);

            // La figura negra que pasa corriendo
            var fig = Group("Figura_Negra", g);
            Cyl("Cuerpo", fig, new Vector3(0, 0.95f, 0), 0.45f, 1.7f, m.Shadow);
            Sphere("Cabeza", fig, new Vector3(0, 1.9f, 0), new Vector3(0.26f, 0.3f, 0.26f), m.Shadow);
            r.figura = fig.gameObject.AddComponent<Npc>();
            r.figura.displayName = "";
            r.figura.voiceClip = "";
            r.figura.footsteps = false;
            fig.gameObject.SetActive(false);

            // La mujer deformada (screamer): 2,5 m, encorvada, cuatro brazos, camisón blanco
            var w = Group("Mujer_Deformada", g);
            var body = Group("Cuerpo", w);
            body.localRotation = Quaternion.Euler(18f, 0, 0);
            Cyl("Camison", body, new Vector3(0, 1.0f, 0), 0.55f, 2.0f, m.Ghost);
            Sphere("Cabeza", body, new Vector3(0, 2.15f, 0.12f), new Vector3(0.3f, 0.42f, 0.32f), m.Skin);
            Block("Mandibula", body, new Vector3(-0.09f, 1.82f, 0.12f), new Vector3(0.09f, 2.0f, 0.3f), m.Skin, false);
            Block("Boca", body, new Vector3(-0.07f, 1.88f, 0.29f), new Vector3(0.07f, 2.02f, 0.31f), m.Shadow, false);
            Block("Ojo_1", body, new Vector3(-0.1f, 2.2f, 0.27f), new Vector3(-0.03f, 2.25f, 0.29f), m.Shadow, false);
            Block("Ojo_2", body, new Vector3(0.03f, 2.2f, 0.27f), new Vector3(0.1f, 2.25f, 0.29f), m.Shadow, false);
            Block("Pelo", body, new Vector3(-0.16f, 2.15f, -0.08f), new Vector3(0.16f, 2.4f, 0.12f), m.Hair, false);
            Block("Aro_1", body, new Vector3(-0.19f, 2.02f, 0.1f), new Vector3(-0.16f, 2.1f, 0.14f), m.Orange, false);
            Block("Aro_2", body, new Vector3(0.16f, 2.02f, 0.1f), new Vector3(0.19f, 2.1f, 0.14f), m.Orange, false);
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                float y = i < 2 ? 1.75f : 1.25f;
                var arm = Block("Brazo_" + i, body, new Vector3(-0.04f, -1.1f, -0.04f), new Vector3(0.04f, 0f, 0.04f), i < 2 ? m.Skin : m.Shadow, false);
                arm.transform.localPosition = new Vector3(side * 0.3f, y, 0.05f);
                arm.transform.localRotation = Quaternion.Euler(-25f, 0, side * (i < 2 ? 20f : 35f));
            }
            w.gameObject.SetActive(false);
            r.mujer = w.gameObject;
        }

        // ---------- Zonas ----------

        static void BuildZones(CasaRefs r)
        {
            r.luisRoomZone = Zone("Pieza_Luis", new Vector3(0, UP, 0), new Vector3(3.6f, UP + CH, 4));
            r.hallZone = Zone("Pasillo", new Vector3(0, UP, 4), new Vector3(10, UP + CH, 5.4f));
            r.momDoorZone = Zone("Puerta_Mama", new Vector3(8.4f, UP, 4), new Vector3(10, UP + CH, 5.4f));
            r.momRoomZone = Zone("Pieza_Mama", new Vector3(5.6f, UP, 0), new Vector3(10, UP + CH, 4));
            r.kitchenZone = Zone("Cocina", new Vector3(0, 0, 0), new Vector3(5, CH, 5));
            r.groundZone = Zone("Planta_Baja", new Vector3(0, -0.5f, 0), new Vector3(10, 1.4f, 11));
            r.peeZone = Zone("Pis", new Vector3(0.15f, UP, 2.0f), new Vector3(1.4f, UP + 1.5f, 3.1f));
        }

        static void BuildRoomLights(CasaRefs r)
        {
            var g = Group("Rellenos");
            var a = FillLight("Relleno_Luis", new Vector3(2.0f, UP + 2.5f, 2.9f), new Color(0.55f, 0.62f, 0.85f), 1.25f, 7f, g);
// Para que Luis se vea en el espejo: alumbra hacia la pieza, no a la pared
            var mirrorFill = FillLight("Relleno_Espejo", new Vector3(3.3f, UP + 1.9f, 2.62f), new Color(0.6f, 0.66f, 0.85f), 0.22f, 2.4f, g);
            mirrorFill.spotAngle = 120f;
            mirrorFill.transform.rotation = Quaternion.Euler(20, 270, 0);
            var b = FillLight("Relleno_Pasillo", new Vector3(5f, UP + 2.4f, 4.7f), new Color(0.55f, 0.6f, 0.82f), 0.8f, 7f, g);
            FillLight("Relleno_Pasillo_Oeste", new Vector3(1.6f, UP + 2.4f, 4.7f), new Color(0.55f, 0.6f, 0.82f), 0.4f, 4.5f, g);
            FillLight("Relleno_Pasillo_Este", new Vector3(8.4f, UP + 2.4f, 4.7f), new Color(0.55f, 0.6f, 0.82f), 0.4f, 4.5f, g);
            WindowLights(g);
            NightLights(g);
            var c = PointLight("Relleno_Escalera", new Vector3(6.6f, 2.5f, 7.5f), new Color(0.55f, 0.6f, 0.82f), 0.4f, 5f, false, g);
            r.fillLights = new[] { a, b, c };
        }

        // ---------- UI de pantalla y jugador ----------

        struct UiRefs { public Image crosshair; public Text prompt; }

        static UiRefs BuildUI()
        {
            var canvasGo = new GameObject("UI_Pantalla");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var dotGo = new GameObject("Puntito");
            dotGo.transform.SetParent(canvasGo.transform, false);
            var dot = dotGo.AddComponent<Image>();
            dot.rectTransform.sizeDelta = new Vector2(4, 4);
            dot.color = new Color(1, 1, 1, 0.45f);
            dot.raycastTarget = false;

            var promptGo = new GameObject("Cartel_Interaccion");
            promptGo.transform.SetParent(canvasGo.transform, false);
            var prompt = promptGo.AddComponent<Text>();
            prompt.font = font;
            prompt.fontSize = 26;
            prompt.alignment = TextAnchor.UpperCenter;
            prompt.color = new Color(1, 1, 1, 0.8f);
            prompt.raycastTarget = false;
            prompt.rectTransform.sizeDelta = new Vector2(900, 60);
            prompt.rectTransform.anchoredPosition = new Vector2(0, -50);
            promptGo.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);

            return new UiRefs { crosshair = dot, prompt = prompt };
        }

        static void BuildPlayer(CasaRefs r, UiRefs ui)
        {
            var playerGo = new GameObject("Luis_Jugador");
            playerGo.transform.position = new Vector3(7.5f, 0.02f, 1.05f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.65f;
            cc.radius = 0.22f;
            cc.center = new Vector3(0, 0.83f, 0);
            cc.stepOffset = 0.3f;
            cc.slopeLimit = 50f;

            var camGo = new GameObject("Camara_Luis");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.55f, 0);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.05f, 0.065f, 0.11f);
            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camGo.AddComponent<AudioListener>();

            var hands = new GameObject("Manos").AddComponent<HandsClear>().transform;
            hands.SetParent(camGo.transform, false);
            var hand = new GameObject("Mano").transform;
            hand.SetParent(hands, false);

            r.player = playerGo.AddComponent<PlayerController>();
            r.player.playerCamera = cam;
            r.carry = playerGo.AddComponent<PlayerCarry>();
            r.carry.hand = hand;

            var interactor = playerGo.AddComponent<Interactor>();
            interactor.player = r.player;
            interactor.playerCamera = cam;
            interactor.crosshair = ui.crosshair;
            interactor.promptText = ui.prompt;

            // Celular
            var phone = new GameObject("Celular").transform;
            phone.SetParent(hands, false);
            var body = Shape("Cuerpo", phone, Vector3.zero, Formas.Rounded(new Vector3(0.073f, 0.151f, 0.0082f), 0.0038f), m.Phone);
            body.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var screen = Box("Pantalla", phone, new Vector3(0, 0, -0.0042f), new Vector3(0.066f, 0.142f, 0.0005f), m.PhoneScreen, false, false);
            screen.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var canvasGo = new GameObject("Pantalla_UI");
            canvasGo.transform.SetParent(phone, false);
            canvasGo.transform.localPosition = new Vector3(0, 0, -0.0046f);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(660, 1420);
            canvasGo.transform.localScale = Vector3.one * 0.0001f;

            var torchGo = new GameObject("Linterna");
            torchGo.transform.SetParent(phone, false);
            torchGo.transform.localPosition = new Vector3(0.02f, 0.06f, 0.006f);
            var flash = torchGo.AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.color = new Color(0.95f, 0.97f, 1f);
            flash.intensity = 2.6f;
            flash.range = 14f;
            flash.spotAngle = 60f;
            flash.innerSpotAngle = 25f;
            flash.shadows = LightShadows.Soft;
            flash.shadowNearPlane = 0.1f;
            flash.enabled = false;

            var glowGo = new GameObject("Brillo_Pantalla");
            glowGo.transform.SetParent(phone, false);
            glowGo.transform.localPosition = new Vector3(0, 0.03f, -0.2f); // lejos de los dedos: de cerca los quemaba
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.65f, 0.75f, 1f);
            glow.intensity = 0.07f;
            glow.range = 0.9f;
            glow.shadows = LightShadows.None;

            ManoLuis.Build(phone, m.Pajama);

            r.phone = playerGo.AddComponent<PhoneController>();
            r.phone.phone = phone;
            r.phone.flashlight = flash;
            r.phone.screenGlow = glow;
        }
    }
}
