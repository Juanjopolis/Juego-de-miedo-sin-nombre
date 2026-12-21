using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>Fotos del gato CC0 de Mint para decidir si sirve de base del Gordito.</summary>
    public static class DisenoGatoMint
    {
        const string Dir = "Assets/_Juego/Disenos/GatoMint/";

        public static void Fotos()
        {
            string dir = System.Environment.GetEnvironmentVariable("CAPTURAS_DIR");
            if (string.IsNullOrEmpty(dir)) dir = "Capturas";
            Directory.CreateDirectory(dir);
            var imp = (TextureImporter)AssetImporter.GetAtPath(Dir + "gato_tex2.jpg");
            if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
            AssetDatabase.DeleteAsset(Dir + "gato.mat"); var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, Dir + "gato.mat");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "gato_tex0.jpg"));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "gato_tex2.jpg")); mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", 0.25f); mat.SetFloat("_Metallic", 0f);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "gato.obj");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.34f, 0.34f, 0.36f);
            var gris = new Material(Shader.Find("Universal Render Pipeline/Lit")); gris.SetColor("_BaseColor", new Color(0.42f, 0.42f, 0.43f));
            var piso = GameObject.CreatePrimitive(PrimitiveType.Plane); piso.transform.localScale = Vector3.one * 3f; piso.GetComponent<Renderer>().sharedMaterial = gris;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
            var b = new Bounds(); bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            Debug.Log("[Modelo] gato bounds " + b.center + " size " + b.size);
            var l = new GameObject("L").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.6f; l.transform.rotation = Quaternion.Euler(40, 150, 0); l.shadows = LightShadows.Soft;
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.4f, 0.4f, 0.41f);
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            float d = b.size.magnitude * 1.5f;
            int k = 0;
            foreach (var yaw in new[] { 0f, 60f, 120f, 180f, 240f, 300f })
            {
                cam.transform.position = b.center + Quaternion.Euler(10, yaw, 0) * Vector3.forward * d; cam.transform.LookAt(b.center); cam.fieldOfView = 35f;
                Shot(cam, dir, "Mint_" + (k++) + "_" + yaw);
            }
            // En la cocina, de costado y junto al plato
            EditorSceneManager.OpenScene("Assets/_Juego/Escenas/Casa.unity", OpenSceneMode.Single);
            foreach (var li in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (li.name.StartsWith("Luz_") && li.type == LightType.Point && !li.name.Contains("Tele")) li.enabled = true;
            go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = mat;
            go.transform.SetPositionAndRotation(new Vector3(2.4f, 0f, 1.7f), Quaternion.Euler(0, 250, 0));
            cam = new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = 0.03f; cam.fieldOfView = 60f;
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            cam.transform.position = new Vector3(3.3f, 0.9f, 2.9f); cam.transform.LookAt(new Vector3(2.4f, 0.25f, 1.7f));
            Shot(cam, dir, "Mint_9_cocina"); Shot(cam, dir, "Mint_9_cocina");
        }

        static void Shot(Camera cam, string dir, string name)
        {
            var rt = new RenderTexture(800, 800, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(800, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 800, 800), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }
    }
}
