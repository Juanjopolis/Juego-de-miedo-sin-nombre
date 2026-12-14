using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// Arma la escena del prototipo (la pieza de Luis de noche, en bloques grises).
    /// Menú: Juego → Reconstruir prototipo de la pieza.
    /// Ojo: borra y vuelve a crear la escena Prototipo_Pieza. Si moviste cosas a mano, se pierden.
    /// </summary>
    public static class PrototipoPiezaBuilder
    {
        const string Root = "Assets/_Juego";
        const string ScenePath = Root + "/Escenas/Prototipo_Pieza.unity";
        const string MatDir = Root + "/Materiales/Greybox";
        const string VolumePath = Root + "/Escenas/Prototipo_Pieza_Volume.asset";

        // Medidas de la pieza (metros). Centro de la pieza en el origen, piso en y = 0.
        const float W = 3.6f;   // ancho (x)
        const float D = 4.0f;   // largo (z)
        const float H = 2.6f;   // alto
        const float T = 0.12f;  // grosor de paredes

        [MenuItem("Juego/Reconstruir prototipo de la pieza")]
        public static void BuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Reconstruir prototipo",
                    "Esto borra la escena Prototipo_Pieza y la arma de nuevo desde cero. ¿Seguimos?",
                    "Sí, reconstruir", "Cancelar")) return;
            Build();
        }

        /// <summary>Se puede llamar desde la línea de comandos con -executeMethod.</summary>
        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Escenas");
            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var mats = new Mats();
            SetupLighting();

            var room = new GameObject("Pieza_Luis").transform;
            BuildShell(room, mats);
            BuildHallway(room, mats);
            var door = BuildDoor(room, mats);
            var bed = BuildBed(room, mats);
            var lamp = BuildNightstandAndLamp(room, mats);
            BuildFurniture(room, mats);
            BuildOutside(mats);

            var moon = BuildMoon();
            BuildFillLight();
            BuildVolume();
            var ui = BuildUI();
            var player = BuildPlayer(ui, mats);

            var clockGo = new GameObject("Reloj_Noche");
            var clock = clockGo.AddComponent<NightClock>();
            clock.startHour = 23;
            clock.startMinute = 0;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Prototipo] Escena creada en " + ScenePath);
        }

        // ---------- Materiales ----------

        class Mats
        {
            public readonly Material Wall, Floor, Ceiling, Wood, DarkWood, Fabric, Sheet, Pillow, Metal, Black,
                Mirror, Curtain, Bark, Leaves, Monitor, LampShade, Grass, Phone, PhoneScreen, Orange, Guitar, Backpack;

            public Mats()
            {
                Wall = Make("Pared", new Color(0.78f, 0.76f, 0.72f), 0.15f);
                Floor = Make("Piso_Madera", new Color(0.42f, 0.30f, 0.20f), 0.35f);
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
                Monitor = MakeEmissive("Monitor_Pantalla", new Color(0.02f, 0.03f, 0.05f), new Color(0.05f, 0.09f, 0.16f) * 0.6f);
                LampShade = MakeEmissive("Lamparita_Pantalla", new Color(0.9f, 0.8f, 0.6f), new Color(1f, 0.62f, 0.3f) * 1.2f);
                PhoneScreen = MakeUnlit("Celular_Pantalla", new Color(0.03f, 0.04f, 0.08f));
            }

            static Material Make(string name, Color color, float smoothness, float metallic = 0f)
            {
                string path = MatDir + "/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_Metallic", metallic);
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

            static Material MakeEmissive(string name, Color color, Color emission)
            {
                var mat = Make(name, color, 0.5f);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                mat.SetColor("_EmissionColor", emission);
                EditorUtility.SetDirty(mat);
                return mat;
            }
        }

        // ---------- Helpers ----------

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        static GameObject Cylinder(string name, Transform parent, Vector3 center, float diameter, float height, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        // ---------- Iluminación general ----------

        static void SetupLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.09f, 0.095f, 0.13f); // oscuro, pero se distinguen los muebles
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0.15f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.025f, 0.032f, 0.06f);
            RenderSettings.fogDensity = 0.04f;

            // Sin luces horneadas: todo en tiempo real.
            const string lightingPath = Root + "/Escenas/Prototipo_Pieza_Lighting.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(lightingPath);
            if (settings == null)
            {
                settings = new LightingSettings { name = "Prototipo_Pieza_Lighting" };
                AssetDatabase.CreateAsset(settings, lightingPath);
            }
            settings.bakedGI = false;
            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;
        }

        static Light BuildMoon()
        {
            // Luz de luna azulada que entra por la ventana (pared oeste, x negativo).
            var go = new GameObject("Luz_Luna");
            go.transform.rotation = Quaternion.Euler(28f, 75f, 0f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.45f, 0.55f, 0.85f);
            light.intensity = 1.6f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 1f;
            return light;
        }

        static void BuildFillLight()
        {
            // Luz de relleno muy suave (la luna que rebota en las paredes), para que con todo apagado
            // igual se distingan las formas de los muebles. No hace sombras.
            var go = new GameObject("Luz_Relleno_Noche");
            go.transform.position = new Vector3(0.1f, 1.4f, 0.3f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.55f, 0.62f, 0.85f);
            light.intensity = 1.1f;
            light.range = 7f;
            light.shadows = LightShadows.None;
        }

        static void BuildVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile != null) AssetDatabase.DeleteAsset(VolumePath);
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumePath);

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(1.1f);
            color.contrast.Override(12f);
            color.saturation.Override(-25f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.45f);

            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.25f);
            grain.response.Override(0.8f);

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(0.9f);

            var ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.Override(0.08f);

            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Postprocesado_Global");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // ---------- Pieza ----------

        static void BuildShell(Transform room, Mats m)
        {
            var shell = Group("Estructura", room);
            Box("Piso", shell, new Vector3(0, -0.05f, 0), new Vector3(W + 2 * T, 0.1f, D + 2 * T), m.Floor);
            Box("Techo", shell, new Vector3(0, H + 0.05f, 0), new Vector3(W + 2 * T, 0.1f, D + 2 * T), m.Ceiling);

            // Pared sur (atrás de la cabecera de la cama): entera.
            Box("Pared_Sur", shell, new Vector3(0, H / 2, -D / 2 - T / 2), new Vector3(W + 2 * T, H, T), m.Wall);

            // Pared este (escritorio y espejo): entera.
            Box("Pared_Este", shell, new Vector3(W / 2 + T / 2, H / 2, 0), new Vector3(T, H, D), m.Wall);

            // Pared norte con hueco de puerta: x de 0.55 a 1.40, alto 2.05.
            const float doorX0 = 0.55f, doorX1 = 1.40f, doorH = 2.05f;
            float zN = D / 2 + T / 2;
            float leftW = doorX0 - (-W / 2);
            Box("Pared_Norte_Izq", shell, new Vector3(-W / 2 + leftW / 2, H / 2, zN), new Vector3(leftW, H, T), m.Wall);
            float rightW = W / 2 - doorX1;
            Box("Pared_Norte_Der", shell, new Vector3(doorX1 + rightW / 2, H / 2, zN), new Vector3(rightW, H, T), m.Wall);
            Box("Pared_Norte_Dintel", shell, new Vector3((doorX0 + doorX1) / 2, (doorH + H) / 2, zN), new Vector3(doorX1 - doorX0, H - doorH, T), m.Wall);

            // Pared oeste con ventana: z de -0.2 a 1.0, de 0.9 a 2.1 de alto.
            const float winZ0 = -0.2f, winZ1 = 1.0f, winY0 = 0.9f, winY1 = 2.1f;
            float xW = -W / 2 - T / 2;
            float southLen = winZ0 - (-D / 2);
            Box("Pared_Oeste_Sur", shell, new Vector3(xW, H / 2, -D / 2 + southLen / 2), new Vector3(T, H, southLen), m.Wall);
            float northLen = D / 2 - winZ1;
            Box("Pared_Oeste_Norte", shell, new Vector3(xW, H / 2, winZ1 + northLen / 2), new Vector3(T, H, northLen), m.Wall);
            Box("Pared_Oeste_Bajo", shell, new Vector3(xW, winY0 / 2, (winZ0 + winZ1) / 2), new Vector3(T, winY0, winZ1 - winZ0), m.Wall);
            Box("Pared_Oeste_Alto", shell, new Vector3(xW, (winY1 + H) / 2, (winZ0 + winZ1) / 2), new Vector3(T, H - winY1, winZ1 - winZ0), m.Wall);

            // Marco y vidrio (el vidrio no frena la luz de luna: sin collider y sin sombra)
            var window = Group("Ventana", shell);
            Box("Marco_Abajo", window, new Vector3(xW, winY0 + 0.02f, (winZ0 + winZ1) / 2), new Vector3(T + 0.04f, 0.04f, winZ1 - winZ0), m.Wood);
            Box("Marco_Arriba", window, new Vector3(xW, winY1 - 0.02f, (winZ0 + winZ1) / 2), new Vector3(T + 0.04f, 0.04f, winZ1 - winZ0), m.Wood);
            Box("Marco_Medio", window, new Vector3(xW, (winY0 + winY1) / 2, (winZ0 + winZ1) / 2), new Vector3(T + 0.02f, winY1 - winY0, 0.04f), m.Wood);

            // Cortina abierta, juntada a un costado (el ritual de cerrarla llega en el hito 3).
            Box("Cortina_Abierta", window, new Vector3(-W / 2 + 0.06f, 1.25f, winZ1 + 0.12f), new Vector3(0.05f, 2.2f, 0.35f), m.Curtain);
            Box("Barral", window, new Vector3(-W / 2 + 0.08f, 2.3f, (winZ0 + winZ1) / 2), new Vector3(0.025f, 0.025f, 1.9f), m.Metal, false);

            // Zócalos
            Box("Zocalo_Sur", shell, new Vector3(0, 0.04f, -D / 2 + 0.01f), new Vector3(W, 0.08f, 0.02f), m.Wood, false);
            Box("Zocalo_Este", shell, new Vector3(W / 2 - 0.01f, 0.04f, 0), new Vector3(0.02f, 0.08f, D), m.Wood, false);
        }

        static void BuildHallway(Transform room, Mats m)
        {
            // Un pedacito de pasillo oscuro detrás de la puerta (para que se vea negro por la rendija).
            var hall = Group("Pasillo_Stub", room);
            float z0 = D / 2 + T;
            float len = 3.0f;
            float x0 = -0.3f, x1 = 2.3f;
            float cx = (x0 + x1) / 2, cz = z0 + len / 2;
            Box("Pasillo_Piso", hall, new Vector3(cx, -0.05f, cz), new Vector3(x1 - x0, 0.1f, len), m.Floor);
            Box("Pasillo_Techo", hall, new Vector3(cx, H + 0.05f, cz), new Vector3(x1 - x0, 0.1f, len), m.Ceiling);
            Box("Pasillo_Pared_Fondo", hall, new Vector3(cx, H / 2, z0 + len + T / 2), new Vector3(x1 - x0, H, T), m.Wall);
            Box("Pasillo_Pared_Oeste", hall, new Vector3(x0 - T / 2, H / 2, cz), new Vector3(T, H, len), m.Wall);
            Box("Pasillo_Pared_Este", hall, new Vector3(x1 + T / 2, H / 2, cz), new Vector3(T, H, len), m.Wall);
        }

        static Door BuildDoor(Transform room, Mats m)
        {
            // La bisagra está del lado este del hueco (x = 1.40) y la puerta abre hacia adentro.
            var pivot = new GameObject("Puerta").transform;
            pivot.SetParent(room, false);
            pivot.localPosition = new Vector3(1.40f, 0f, D / 2 + 0.02f);
            pivot.localRotation = Quaternion.identity;
            var leaf = Box("Hoja", pivot, new Vector3(-0.42f, 1.02f, 0f), new Vector3(0.84f, 2.03f, 0.04f), m.Wood);
            leaf.isStatic = false;
            var knob = Box("Picaporte", pivot, new Vector3(-0.75f, 1.0f, -0.04f), new Vector3(0.1f, 0.025f, 0.03f), m.Metal, false);
            knob.isStatic = false;
            var door = pivot.gameObject.AddComponent<Door>();
            door.startAngle = -25f;   // negativo = abre hacia adentro de la pieza
            door.openAngle = -95f;
            return door;
        }

        static Bed BuildBed(Transform room, Mats m)
        {
            // Cama contra la pared sur, mirando a la puerta (norte).
            var bedRoot = Group("Cama", room);
            bedRoot.localPosition = new Vector3(-0.75f, 0f, -D / 2 + 1.0f);

            Box("Base", bedRoot, new Vector3(0, 0.2f, 0), new Vector3(0.95f, 0.4f, 2.0f), m.DarkWood);
            Box("Colchon", bedRoot, new Vector3(0, 0.5f, 0), new Vector3(0.9f, 0.2f, 1.95f), m.Sheet);
            Box("Frazada", bedRoot, new Vector3(0, 0.615f, 0.3f), new Vector3(0.94f, 0.04f, 1.3f), m.Fabric);
            Box("Almohada", bedRoot, new Vector3(0, 0.66f, -0.78f), new Vector3(0.6f, 0.12f, 0.35f), m.Pillow);
            Box("Respaldo", bedRoot, new Vector3(0, 0.6f, -1.02f), new Vector3(0.95f, 1.2f, 0.05f), m.DarkWood);

            var head = new GameObject("Cabeza_Acostado").transform;
            head.SetParent(bedRoot, false);
            head.localPosition = new Vector3(0f, 0.85f, -0.72f);
            head.localRotation = Quaternion.identity; // mira hacia los pies (la puerta)

            var stand = new GameObject("Punto_Levantarse").transform;
            stand.SetParent(bedRoot, false);
            stand.localPosition = new Vector3(0.85f, 0f, -0.2f);
            stand.localRotation = Quaternion.Euler(0f, 0f, 0f);

            var bed = bedRoot.gameObject.AddComponent<Bed>();
            bed.headPoint = head;
            bed.standPoint = stand;
            return bed;
        }

        static LampSwitch BuildNightstandAndLamp(Transform room, Mats m)
        {
            var ns = Group("Mesa_de_Luz", room);
            ns.localPosition = new Vector3(0.0f, 0f, -D / 2 + 0.3f);
            Box("Mueble", ns, new Vector3(0, 0.3f, 0), new Vector3(0.45f, 0.6f, 0.4f), m.Wood);

            var lampRoot = Group("Lamparita", ns);
            lampRoot.localPosition = new Vector3(0.08f, 0.6f, 0.02f);
            Cylinder("Pie", lampRoot, new Vector3(0, 0.17f, 0), 0.03f, 0.34f, m.Metal, false);
            Cylinder("Base", lampRoot, new Vector3(0, 0.01f, 0), 0.12f, 0.02f, m.Metal, false);
            var shade = Cylinder("Pantalla", lampRoot, new Vector3(0, 0.38f, 0), 0.2f, 0.16f, m.LampShade, true);
            shade.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            shade.isStatic = false;

            var lightGo = new GameObject("Luz_Lamparita");
            lightGo.transform.SetParent(lampRoot, false);
            lightGo.transform.localPosition = new Vector3(0, 0.36f, 0);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.66f, 0.38f);
            light.intensity = 2.2f;
            light.range = 4.5f;
            light.shadows = LightShadows.Soft;
            light.shadowNearPlane = 0.12f;

            var lamp = lampRoot.gameObject.AddComponent<LampSwitch>();
            lamp.lampLight = light;
            lamp.bulbRenderer = shade.GetComponent<Renderer>();
            lamp.isOn = true; // en el prototipo arranca prendida para ubicarse

            // El celular "de verdad" en la mesa de luz queda para el hito siguiente.
            return lamp;
        }

        static void BuildFurniture(Transform room, Mats m)
        {
            var f = Group("Muebles", room);

            // Escritorio con la PC contra la pared este.
            var desk = Group("Escritorio", f);
            desk.localPosition = new Vector3(W / 2 - 0.32f, 0f, -0.55f);
            Box("Tabla", desk, new Vector3(0, 0.74f, 0), new Vector3(0.6f, 0.04f, 1.2f), m.Wood);
            foreach (var p in new[] { new Vector3(-0.27f, 0, -0.57f), new Vector3(0.27f, 0, -0.57f), new Vector3(-0.27f, 0, 0.57f), new Vector3(0.27f, 0, 0.57f) })
                Box("Pata", desk, p + new Vector3(0, 0.36f, 0), new Vector3(0.04f, 0.72f, 0.04f), m.Wood);
            Box("Monitor_Cuerpo", desk, new Vector3(0.14f, 1.03f, 0), new Vector3(0.04f, 0.34f, 0.58f), m.Black);
            var screen = Box("Monitor_Pantalla", desk, new Vector3(0.115f, 1.03f, 0), new Vector3(0.01f, 0.30f, 0.54f), m.Monitor, false);
            screen.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Box("Monitor_Pie", desk, new Vector3(0.16f, 0.82f, 0), new Vector3(0.12f, 0.12f, 0.04f), m.Black, false);
            Box("Teclado", desk, new Vector3(-0.08f, 0.77f, 0), new Vector3(0.15f, 0.02f, 0.42f), m.Black, false);
            Box("Gabinete", desk, new Vector3(0.05f, 0.24f, 0.4f), new Vector3(0.45f, 0.46f, 0.2f), m.Black);
            // Easter egg: figurita del muñequito naranja de Claude (placeholder).
            var claude = Group("Figurita_Claude", desk);
            claude.localPosition = new Vector3(0.05f, 0.76f, -0.45f);
            Box("Cuerpo", claude, new Vector3(0, 0.035f, 0), new Vector3(0.05f, 0.05f, 0.06f), m.Orange, false);
            Box("Pata_1", claude, new Vector3(0.012f, 0.005f, 0.018f), new Vector3(0.01f, 0.012f, 0.01f), m.Orange, false);
            Box("Pata_2", claude, new Vector3(0.012f, 0.005f, -0.018f), new Vector3(0.01f, 0.012f, 0.01f), m.Orange, false);
            Box("Pata_3", claude, new Vector3(-0.012f, 0.005f, 0.018f), new Vector3(0.01f, 0.012f, 0.01f), m.Orange, false);
            Box("Pata_4", claude, new Vector3(-0.012f, 0.005f, -0.018f), new Vector3(0.01f, 0.012f, 0.01f), m.Orange, false);

            // La silla (ritual: no puede quedar vacía; llega en el hito 3).
            var chair = Group("Silla", f);
            chair.localPosition = new Vector3(W / 2 - 0.95f, 0f, -0.45f);
            chair.localRotation = Quaternion.Euler(0f, 80f, 0f); // respaldo hacia la cama, asiento mirando al escritorio
            Box("Asiento", chair, new Vector3(0, 0.45f, 0), new Vector3(0.42f, 0.04f, 0.42f), m.DarkWood);
            Box("Respaldo", chair, new Vector3(0, 0.72f, -0.19f), new Vector3(0.42f, 0.5f, 0.04f), m.DarkWood);
            foreach (var p in new[] { new Vector3(-0.18f, 0, -0.18f), new Vector3(0.18f, 0, -0.18f), new Vector3(-0.18f, 0, 0.18f), new Vector3(0.18f, 0, 0.18f) })
                Box("Pata", chair, p + new Vector3(0, 0.22f, 0), new Vector3(0.035f, 0.44f, 0.035f), m.DarkWood);

            // Espejo en la pared este, cerca de la puerta (ritual de la toalla en el hito 3).
            var mirror = Group("Espejo", f);
            mirror.localPosition = new Vector3(W / 2 - 0.03f, 0f, 1.25f);
            Box("Marco", mirror, new Vector3(0, 1.25f, 0), new Vector3(0.03f, 1.3f, 0.6f), m.DarkWood);
            Box("Vidrio", mirror, new Vector3(-0.017f, 1.25f, 0), new Vector3(0.005f, 1.2f, 0.5f), m.Mirror, false);

            // Repisa con la foto del abuelo, pared sur arriba de la mesa de luz.
            var shelf = Group("Repisa", f);
            shelf.localPosition = new Vector3(1.2f, 1.55f, -D / 2 + 0.12f);
            Box("Tabla", shelf, Vector3.zero, new Vector3(0.9f, 0.03f, 0.22f), m.Wood);
            var photo = Box("Foto_Abuelo", shelf, new Vector3(-0.15f, 0.11f, 0.02f), new Vector3(0.14f, 0.18f, 0.015f), m.DarkWood, false);
            photo.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);

            // Guitarra apoyada en la pared, mochila y ropa tirada.
            var guitar = Group("Guitarra", f);
            guitar.localPosition = new Vector3(W / 2 - 0.15f, 0f, -1.55f);
            guitar.localRotation = Quaternion.Euler(0f, 0f, 12f);
            Box("Cuerpo", guitar, new Vector3(0, 0.3f, 0), new Vector3(0.1f, 0.48f, 0.38f), m.Guitar);
            Box("Mastil", guitar, new Vector3(0, 0.78f, 0), new Vector3(0.04f, 0.5f, 0.06f), m.DarkWood, false);

            Box("Mochila", f, new Vector3(-0.2f, 0.17f, 0.75f), new Vector3(0.32f, 0.34f, 0.2f), m.Backpack).transform.localRotation = Quaternion.Euler(0f, 25f, 8f);
            Box("Remera_Tirada", f, new Vector3(0.3f, 0.01f, 0.35f), new Vector3(0.45f, 0.02f, 0.35f), m.Fabric, false).transform.localRotation = Quaternion.Euler(0f, -30f, 0f);

            // Esquina de la gotera (hito 5): marca invisible para ubicarla después.
            var leak = new GameObject("Marca_Gotera").transform;
            leak.SetParent(f, false);
            leak.localPosition = new Vector3(-W / 2 + 0.35f, H, D / 2 - 0.35f);
        }

        static void BuildOutside(Mats m)
        {
            var outside = new GameObject("Afuera").transform;
            Box("Pasto", outside, new Vector3(-17f, -0.35f, 0f), new Vector3(30f, 0.1f, 30f), m.Grass);
            // Árbol cerca de la ventana: la rama que después va a parecer alguien colgado.
            var tree = Group("Arbol", outside);
            tree.localPosition = new Vector3(-4.2f, -0.3f, 0.6f);
            Cylinder("Tronco", tree, new Vector3(0, 2.2f, 0), 0.35f, 4.4f, m.Bark);
            var branch = Cylinder("Rama_Ventana", tree, new Vector3(1.0f, 3.1f, -0.1f), 0.12f, 2.2f, m.Bark, false);
            branch.transform.localRotation = Quaternion.Euler(0f, 0f, 62f);
            var copa = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            copa.name = "Copa";
            copa.transform.SetParent(tree, false);
            copa.transform.localPosition = new Vector3(0.2f, 4.9f, 0f);
            copa.transform.localScale = new Vector3(3.2f, 2.4f, 3.2f);
            copa.GetComponent<Renderer>().sharedMaterial = m.Leaves;
            Object.DestroyImmediate(copa.GetComponent<Collider>());

            // Paredón del vecino a lo lejos, para que no se vea vacío.
            Box("Medianera", outside, new Vector3(-16f, 0.2f, 0f), new Vector3(0.3f, 1.4f, 30f), m.Wall);

            // Grillos y viento: suenan desde afuera de la ventana.
            var amb = new GameObject("Ambiente_Grillos");
            amb.transform.position = new Vector3(-3.5f, 1.2f, 0.4f);
            var src = amb.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0.85f;
            src.minDistance = 2.5f;
            src.maxDistance = 25f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.volume = 1f;
            amb.AddComponent<NightAmbience>();
        }

        // ---------- UI (puntito y carteles) ----------

        struct UiRefs
        {
            public Image crosshair;
            public Text prompt;
        }

        static Font LegacyFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static UiRefs BuildUI()
        {
            var canvasGo = new GameObject("UI_Pantalla");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var dotGo = new GameObject("Puntito");
            dotGo.transform.SetParent(canvasGo.transform, false);
            var dot = dotGo.AddComponent<Image>();
            dot.rectTransform.sizeDelta = new Vector2(4, 4);
            dot.color = new Color(1, 1, 1, 0.45f);
            dot.raycastTarget = false;

            var promptGo = new GameObject("Cartel_Interaccion");
            promptGo.transform.SetParent(canvasGo.transform, false);
            var prompt = promptGo.AddComponent<Text>();
            prompt.font = LegacyFont;
            prompt.fontSize = 26;
            prompt.alignment = TextAnchor.UpperCenter;
            prompt.color = new Color(1, 1, 1, 0.8f);
            prompt.raycastTarget = false;
            prompt.rectTransform.sizeDelta = new Vector2(800, 60);
            prompt.rectTransform.anchoredPosition = new Vector2(0, -50);
            var shadow = promptGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.8f);

            var helpGo = new GameObject("Ayuda_Controles");
            helpGo.transform.SetParent(canvasGo.transform, false);
            var help = helpGo.AddComponent<Text>();
            help.font = LegacyFont;
            help.fontSize = 18;
            help.alignment = TextAnchor.LowerLeft;
            help.color = new Color(1, 1, 1, 0.35f);
            help.raycastTarget = false;
            help.text = "WASD caminar · Shift más rápido · Ctrl agacharse · E usar · Tab celular · F linterna · Esc soltar mouse";
            var rt = help.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0);
            rt.anchoredPosition = new Vector2(24, 18);
            rt.sizeDelta = new Vector2(1400, 40);

            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            return new UiRefs { crosshair = dot, prompt = prompt };
        }

        // ---------- Jugador y celular ----------

        static PlayerController BuildPlayer(UiRefs ui, Mats m)
        {
            var playerGo = new GameObject("Luis_Jugador");
            playerGo.transform.position = new Vector3(0.95f, 0.02f, 1.2f);
            playerGo.transform.rotation = Quaternion.Euler(0f, 200f, 0f); // mirando hacia la cama

            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.65f;
            cc.radius = 0.22f;
            cc.center = new Vector3(0, 0.83f, 0);
            cc.stepOffset = 0.25f;

            var camGo = new GameObject("Camara_Luis");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.55f, 0);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.065f, 0.11f); // cielo de noche, apenas más claro que las paredes
            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camGo.AddComponent<AudioListener>();

            var player = playerGo.AddComponent<PlayerController>();
            player.playerCamera = cam;

            var interactor = playerGo.AddComponent<Interactor>();
            interactor.player = player;
            interactor.playerCamera = cam;
            interactor.crosshair = ui.crosshair;
            interactor.promptText = ui.prompt;

            BuildPhone(playerGo, cam, m);
            return player;
        }

        static void BuildPhone(GameObject playerGo, Camera cam, Mats m)
        {
            var phone = new GameObject("Celular").transform;
            phone.SetParent(cam.transform, false);

            var body = Box("Cuerpo", phone, Vector3.zero, new Vector3(0.072f, 0.15f, 0.008f), m.Phone, false);
            body.isStatic = false;
            body.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var screen = Box("Pantalla", phone, new Vector3(0, 0, -0.0042f), new Vector3(0.066f, 0.142f, 0.0005f), m.PhoneScreen, false);
            screen.isStatic = false;
            screen.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Pantalla: canvas en el mundo, pegado al vidrio, mirando a la cámara.
            var canvasGo = new GameObject("Pantalla_UI");
            canvasGo.transform.SetParent(phone, false);
            canvasGo.transform.localPosition = new Vector3(0, 0, -0.0046f);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var crt = canvasGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(660, 1420);
            canvasGo.transform.localScale = Vector3.one * 0.0001f;

            Text MakeText(string name, int size, float y, FontStyle style = FontStyle.Normal)
            {
                var go = new GameObject(name);
                go.transform.SetParent(canvasGo.transform, false);
                var t = go.AddComponent<Text>();
                t.font = LegacyFont;
                t.fontSize = size;
                t.fontStyle = style;
                t.alignment = TextAnchor.MiddleCenter;
                t.color = Color.white;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                t.rectTransform.sizeDelta = new Vector2(640, size * 1.3f);
                t.rectTransform.anchoredPosition = new Vector2(0, y);
                return t;
            }

            var battery = MakeText("Bateria", 40, 660);
            battery.alignment = TextAnchor.MiddleRight;
            battery.rectTransform.anchoredPosition = new Vector2(-20, 650);
            var time = MakeText("Hora", 210, 380, FontStyle.Bold);
            var date = MakeText("Fecha", 44, 230);
            var torch = MakeText("Linterna", 40, -600);
            torch.color = new Color(1, 1, 1, 0.7f);

            // Linterna: sale de la parte de atrás del celular, hacia adelante.
            var torchGo = new GameObject("Linterna");
            torchGo.transform.SetParent(phone, false);
            torchGo.transform.localPosition = new Vector3(0.02f, 0.06f, 0.006f);
            var flash = torchGo.AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.color = new Color(0.95f, 0.97f, 1f);
            flash.intensity = 4f;
            flash.range = 14f;
            flash.spotAngle = 60f;
            flash.innerSpotAngle = 25f;
            flash.shadows = LightShadows.Soft;
            flash.shadowNearPlane = 0.1f;
            flash.enabled = false;

            // Brillito de la pantalla
            var glowGo = new GameObject("Brillo_Pantalla");
            glowGo.transform.SetParent(phone, false);
            glowGo.transform.localPosition = new Vector3(0, 0, -0.06f);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.65f, 0.75f, 1f);
            glow.intensity = 0.12f;
            glow.range = 0.9f;
            glow.shadows = LightShadows.None;

            var controller = playerGo.AddComponent<PhoneController>();
            controller.phone = phone;
            controller.flashlight = flash;
            controller.screenGlow = glow;
            controller.timeText = time;
            controller.dateText = date;
            controller.batteryText = battery;
            controller.flashlightText = torch;
        }

        static void AddSceneToBuild(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
