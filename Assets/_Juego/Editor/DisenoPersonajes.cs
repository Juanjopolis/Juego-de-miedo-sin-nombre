using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// Fotos de los personajes para aprobarlos antes de meterlos al juego: arma cada uno con sus partes .obj
    /// (salen de Herramientas/personajes) en un estudio gris y en la cocina, y saca varias vistas.
    /// Carpeta de las partes: Assets/_Juego/Disenos/&lt;Nombre&gt;. Fotos: CAPTURAS_DIR.
    /// </summary>
    public static class DisenoPersonajes
    {
        const string Dir = "Assets/_Juego/Disenos/";

        public static void Mariana() => Fotos("Mariana");

        public static Material Mat(string personaje, string parte)
        {
            var path = Dir + personaje + "/" + personaje + "_" + parte + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            string tex = parte switch { "Cuerpo" => "Piel", _ => parte };
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + personaje + "/" + personaje + "_" + tex + ".png");
            m.SetTexture("_BaseMap", t);
            m.SetColor("_BaseColor", Color.white);
            bool alpha = parte is "Pelo" or "Cejas" or "Pestanas" or "Ojos"; // los ojos traen la córnea transparente
            m.SetFloat("_AlphaClip", alpha ? 1f : 0f);
            m.SetFloat("_Cutoff", 0.45f);
            if (alpha) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", alpha ? 0f : 2f);
            m.SetFloat("_Smoothness", parte switch { "Cuerpo" => 0.38f, "Ojos" => 0.7f, "Pelo" => 0.42f, _ => 0.15f });
            m.SetFloat("_Metallic", 0f);
            // La ropa y el cuerpo de Mariana no reciben sombras: en el juego se le marcaban manchas en el pecho
            bool sinSombra = personaje == "Mariana" && parte is "Ropa" or "Cuerpo";
            m.SetFloat("_ReceiveShadows", sinSombra ? 0f : 1f);
            if (sinSombra) m.EnableKeyword("_RECEIVE_SHADOWS_OFF"); else m.DisableKeyword("_RECEIVE_SHADOWS_OFF");
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Armar(string personaje)
        {
            var root = new GameObject(personaje);
            foreach (var parte in new[] { "Cuerpo", "Ropa", "Pelo", "Cejas", "Pestanas", "Ojos" })
            {
                var path = Dir + personaje + "/" + personaje + "_" + parte + ".obj";
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                if (imp.importNormals != ModelImporterNormals.Calculate || imp.normalSmoothingAngle < 179f)
                {
                    imp.importNormals = ModelImporterNormals.Calculate;
                    imp.normalSmoothingAngle = 180f;
                    imp.materialImportMode = ModelImporterMaterialImportMode.None;
                    imp.SaveAndReimport();
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                go.transform.SetParent(root.transform, false);
                var mat = Mat(personaje, parte);
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                {
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = parte is "Pestanas" or "Cejas" ? ShadowCastingMode.Off : ShadowCastingMode.On;
                }
            }
            return root;
        }

        static Light Luz(LightType type, Vector3 pos, Vector3 look, Color c, float intensity, float range = 8f)
        {
            var l = new GameObject("Luz_Foto").AddComponent<Light>();
            l.type = type; l.color = c; l.intensity = intensity; l.range = range; l.spotAngle = 60f;
            l.shadows = LightShadows.Soft;
            l.transform.position = pos;
            l.transform.LookAt(look);
            return l;
        }

        static void Fotos(string personaje)
        {
            string dir = System.Environment.GetEnvironmentVariable("CAPTURAS_DIR");
            if (string.IsNullOrEmpty(dir)) dir = "Capturas";
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();

            // --- Estudio: fondo gris, luz principal, de relleno y de contorno ---
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.32f, 0.34f);
            var piso = GameObject.CreatePrimitive(PrimitiveType.Plane); piso.transform.localScale = Vector3.one * 3f;
            var fondo = GameObject.CreatePrimitive(PrimitiveType.Quad); fondo.transform.position = new Vector3(0, 2, -3); fondo.transform.localScale = new Vector3(12, 6, 1); fondo.transform.rotation = Quaternion.Euler(0, 180, 0);
            var gris = new Material(Shader.Find("Universal Render Pipeline/Lit")); gris.SetColor("_BaseColor", new Color(0.42f, 0.42f, 0.43f)); gris.SetFloat("_Smoothness", 0.1f);
            piso.GetComponent<Renderer>().sharedMaterial = gris; fondo.GetComponent<Renderer>().sharedMaterial = gris;
            var p = Armar(personaje);
            var sun = Luz(LightType.Directional, new Vector3(2, 3, 3), new Vector3(0, 1, 0), new Color(1f, 0.95f, 0.88f), 1.6f);
            Luz(LightType.Point, new Vector3(-2.2f, 1.6f, 2.2f), Vector3.up, new Color(0.75f, 0.82f, 1f), 1.6f, 7f);
            Luz(LightType.Point, new Vector3(0.8f, 2.4f, -1.8f), Vector3.up, Color.white, 2.4f, 6f);
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.4f, 0.4f, 0.41f);
            cam.nearClipPlane = 0.02f;
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = false;
            void Vista(string name, float yaw, float dist, float height, float lookY, float fov)
            {
                p.transform.rotation = Quaternion.Euler(0, yaw, 0);
                cam.fieldOfView = fov;
                cam.transform.position = new Vector3(0, height, dist);
                cam.transform.LookAt(new Vector3(0, lookY, 0));
                Shot(cam, dir, personaje + "_" + name, 900, 1200);
            }
            Vista("0", 0, 3.2f, 1.0f, 0.85f, 38f); // la primera sale sin texturas cargadas
            Vista("1_frente", 0, 3.2f, 1.0f, 0.85f, 38f);
            Vista("2_tres_cuartos", 35, 3.2f, 1.0f, 0.85f, 38f);
            Vista("3_costado", 90, 3.2f, 1.0f, 0.85f, 38f);
            Vista("4_espalda", 180, 3.2f, 1.0f, 0.85f, 38f);
            Vista("5_cara", 15, 0.75f, 1.5f, 1.48f, 30f);

            // --- En la cocina, con la luz de la casa ---
            EditorSceneManager.OpenScene("Assets/_Juego/Escenas/Casa.unity", OpenSceneMode.Single);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.name.StartsWith("Luz_") && l.type == LightType.Point && !l.name.Contains("Tele")) l.enabled = true;
            p = Armar(personaje);
            p.transform.SetPositionAndRotation(new Vector3(3.0f, 0.0f, 0.9f), Quaternion.Euler(0, 20, 0));
            cam = new GameObject("Cam").AddComponent<Camera>();
            cam.nearClipPlane = 0.03f; cam.fieldOfView = 62f;
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.transform.position = new Vector3(3.2f, 1.55f, 3.3f);
            cam.transform.LookAt(new Vector3(3.0f, 1.1f, 0.9f));
            Shot(cam, dir, personaje + "_6_cocina", 1280, 720);
            Shot(cam, dir, personaje + "_6_cocina", 1280, 720);
            EditorSceneManager.OpenScene("Assets/_Juego/Escenas/Casa.unity", OpenSceneMode.Single);
            Debug.Log("[Modelo] fotos de " + personaje + " listas");
        }

        static void Shot(Camera cam, string dir, string name, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
