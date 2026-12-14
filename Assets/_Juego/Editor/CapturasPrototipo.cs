using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// Saca fotos de la escena del prototipo desde varios puntos de vista, sin darle Play.
    /// Sirve para revisar la luz rápido. Las guarda en la carpeta Capturas/ del proyecto (no se sube a GitHub).
    /// Menú: Juego → Sacar capturas del prototipo.
    /// </summary>
    public static class CapturasPrototipo
    {
        const string ScenePath = "Assets/_Juego/Escenas/Prototipo_Pieza.unity";

        [MenuItem("Juego/Sacar capturas del prototipo")]
        public static void Capture()
        {
            string outDir = System.Environment.GetEnvironmentVariable("CAPTURAS_DIR");
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Directory.GetCurrentDirectory(), "Capturas");
            Directory.CreateDirectory(outDir);

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var cam = GameObject.Find("Camara_Luis").GetComponent<Camera>();
            var player = GameObject.Find("Luis_Jugador").transform;
            var lamp = GameObject.Find("Luz_Lamparita").GetComponent<Light>();
            var phone = GameObject.Find("Luis_Jugador/Camara_Luis/Celular");
            var flash = phone.transform.Find("Linterna").GetComponent<Light>();
            var head = GameObject.Find("Cabeza_Acostado").transform;

            phone.SetActive(false);
            lamp.enabled = false;
            Shot(cam, outDir, "1_entrando_oscuro");

            lamp.enabled = true;
            Shot(cam, outDir, "2_entrando_lamparita");

            phone.SetActive(true);
            phone.transform.localPosition = new Vector3(0.11f, -0.09f, 0.3f);
            phone.transform.localRotation = Quaternion.Euler(-8f, -6f, 0f);
            flash.enabled = true;
            lamp.enabled = false;
            foreach (var t in phone.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                if (t.name == "Hora") t.text = "23:04";
                if (t.name == "Fecha") t.text = "domingo, 14 de diciembre";
                if (t.name == "Bateria") t.text = "64%";
                if (t.name == "Linterna") t.text = "Linterna: prendida";
            }
            cam.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
            Shot(cam, outDir, "3_celular_linterna");

            // Acostado mirando a la puerta, con la lamparita
            phone.SetActive(false);
            flash.enabled = false;
            lamp.enabled = true;
            cam.transform.SetPositionAndRotation(head.position, head.rotation * Quaternion.Euler(-12f, 8f, 0f));
            Shot(cam, outDir, "4_acostado_puerta");

            // Desde la puerta hacia la ventana
            player.position = new Vector3(0.95f, 0.02f, 1.6f);
            cam.transform.localPosition = new Vector3(0, 1.55f, 0);
            player.rotation = Quaternion.Euler(0, 245f, 0);
            cam.transform.localRotation = Quaternion.identity;
            lamp.enabled = false;
            Shot(cam, outDir, "5_ventana_luna");

            Debug.Log("[Capturas] Listo en " + outDir);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single); // descarta los cambios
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
