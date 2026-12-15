using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>Capturas de lugares de la casa (sin abrir el juego), para revisar errores visuales.</summary>
    public static class CapturasCasa
    {
        public static void Capture()
        {
            string dir = System.Environment.GetEnvironmentVariable("CAPTURAS_DIR");
            if (string.IsNullOrEmpty(dir)) dir = "Capturas";
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene("Assets/_Juego/Escenas/Casa.unity", OpenSceneMode.Single);
            // Luces de techo prendidas para ver bien la geometría
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.name.StartsWith("Luz_") && l.type == LightType.Point && !l.name.Contains("Tele")) l.enabled = true;
            var cam = new GameObject("CamCaptura").AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.03f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.065f, 0.11f);
            void At(string name, Vector3 pos, Vector3 euler)
            {
                cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
                Shot(cam, dir, name);
            }
            // Puerta de mamá abierta, desde el pasillo
            var momDoor = GameObject.Find("Puerta_Mama").transform;
            momDoor.localRotation = Quaternion.Euler(0, -95, 0);
            At("casa_1_puerta_mama", new Vector3(9.4f, 4.55f, 4.9f), new Vector3(10, 180, 0));
            At("casa_2_pieza_mama", new Vector3(9.4f, 4.55f, 3.6f), new Vector3(15, 230, 0));
            At("casa_3_escalera_arriba", new Vector3(5.2f, 4.55f, 4.8f), new Vector3(25, 70, 0));
            At("casa_4_pasillo", new Vector3(0.8f, 4.55f, 4.7f), new Vector3(5, 90, 0));
            Object.DestroyImmediate(cam.gameObject);
            EditorSceneManager.OpenScene("Assets/_Juego/Escenas/Casa.unity", OpenSceneMode.Single);
        }

        static void Shot(Camera cam, string dir, string name)
        {
            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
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
