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
            var data = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            foreach (var c in Object.FindObjectsByType<Curtain>(FindObjectsInactive.Include))
            {
                c.cloth.localPosition = c.isClosed ? c.closedLocalPos : c.openLocalPos;
                c.cloth.localScale = c.isClosed ? c.closedLocalScale : c.openLocalScale;
            }
            string only = System.Environment.GetEnvironmentVariable("CAPTURAS_SOLO") ?? "";
            void At(string name, Vector3 pos, Vector3 euler)
            {
                if (only != "" && !System.Text.RegularExpressions.Regex.IsMatch(name, only)) return;
                cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
                Shot(cam, dir, name);
            }
            At("luis_1_desde_puerta", new Vector3(2.8f, 4.6f, 3.6f), new Vector3(14, 205, 0)); // la primera sale con texturas sin cargar
            At("luis_1_desde_puerta", new Vector3(2.8f, 4.6f, 3.6f), new Vector3(14, 205, 0));
            At("luis_2_escritorio", new Vector3(1.6f, 4.6f, 2.3f), new Vector3(16, 110, 0));
            At("luis_3_puerta", new Vector3(1.5f, 4.6f, 0.9f), new Vector3(10, 10, 0));
            At("luis_4_cama", new Vector3(2.2f, 4.3f, 1.6f), new Vector3(25, 235, 0));
            At("luis_5_acostado", new Vector3(1.05f, 3.85f, 0.28f), new Vector3(4, 12, 0));
            At("luis_6_espejo", new Vector3(2.0f, 4.55f, 2.8f), new Vector3(5, 80, 0));
            At("luis_7_ventana", new Vector3(2.6f, 4.55f, 2.4f), new Vector3(12, 270, 0));
            At("luis_a_monitor", new Vector3(2.45f, 4.3f, 1.45f), new Vector3(12, 90, 0));
            At("g_1_guitarra", new Vector3(2.1f, 4.1f, 1.35f), new Vector3(16, 135, 0));
            At("g_2_guitarra_cerca", new Vector3(2.45f, 3.95f, 0.85f), new Vector3(18, 125, 0));
            At("p_1_cocina_puerta", new Vector3(1.6f, 1.55f, 4.6f), new Vector3(10, 165, 0));
            At("p_2_cocina_mesada", new Vector3(3.2f, 1.55f, 2.2f), new Vector3(16, 185, 0));
            At("p_3_cocina_oeste", new Vector3(3.9f, 1.55f, 2.4f), new Vector3(10, 285, 0));
            At("p_4_cocina_rincon", new Vector3(2.2f, 1.5f, 1.8f), new Vector3(6, 230, 0));
            At("p_5_cocina_estante", new Vector3(2.6f, 1.55f, 3.6f), new Vector3(8, 120, 0));
            At("q_1_comedor", new Vector3(5.5f, 1.6f, 4.5f), new Vector3(14, 125, 0));
            At("q_2_comedor_sentado", new Vector3(7.5f, 1.2f, 1.15f), new Vector3(14, 0, 0));
            At("q_3_comedor_este", new Vector3(9.4f, 1.6f, 1.0f), new Vector3(12, 300, 0));
            At("r_1_living_puerta", new Vector3(1.6f, 1.6f, 5.3f), new Vector3(10, 25, 0));
            At("r_2_living_tele", new Vector3(3.2f, 1.5f, 9.6f), new Vector3(10, 235, 0));
            At("r_3_living_este", new Vector3(5.0f, 1.6f, 9.8f), new Vector3(10, 120, 0));
            At("r_4_living_biblioteca", new Vector3(3.6f, 1.5f, 8.6f), new Vector3(6, 125, 0));
            At("r_5_entrada", new Vector3(6.6f, 1.6f, 9.4f), new Vector3(12, 45, 0));
            At("r_6_escalera", new Vector3(6.6f, 1.6f, 10.4f), new Vector3(-12, 180, 0));
            At("r_7_living_noroeste", new Vector3(5.2f, 1.6f, 6.2f), new Vector3(10, 315, 0));
            At("s_1_bano_puerta", new Vector3(4.6f, 4.6f, 3.8f), new Vector3(14, 180, 0));
            At("s_2_bano_bacha", new Vector3(5.1f, 4.55f, 2.7f), new Vector3(10, 235, 0));
            At("s_3_bano_inodoro", new Vector3(4.0f, 4.5f, 3.2f), new Vector3(22, 140, 0));
            At("s_4_bano_vuelta", new Vector3(4.7f, 4.6f, 1.1f), new Vector3(12, 350, 0));
            At("s_5_suite", new Vector3(8.9f, 4.6f, 1.65f), new Vector3(18, 165, 0));
            At("t_1_mama_cama", new Vector3(8.9f, 4.6f, 3.7f), new Vector3(14, 235, 0));
            At("t_2_mama_ventana", new Vector3(7.6f, 4.6f, 3.8f), new Vector3(10, 190, 0));
            At("t_3_mama_placard", new Vector3(7.8f, 4.6f, 3.6f), new Vector3(8, 115, 0));
            At("t_4_mama_comoda", new Vector3(7.9f, 4.5f, 1.8f), new Vector3(12, 240, 0));
            At("t_5_pasillo_oeste", new Vector3(5.6f, 4.6f, 4.75f), new Vector3(8, 270, 0));
            At("t_6_pasillo_este", new Vector3(1.2f, 4.6f, 4.75f), new Vector3(8, 90, 0));
            At("u_1_afuera_puerta", new Vector3(7.5f, 1.6f, 11.4f), new Vector3(4, 0, 0));
            At("u_2_afuera_izquierda", new Vector3(7.5f, 1.6f, 12.2f), new Vector3(2, 325, 0));
            At("u_3_ventana_comedor", new Vector3(7.6f, 1.6f, 0.35f), new Vector3(4, 180, 0));
            At("u_4_ventana_cocina", new Vector3(0.75f, 1.6f, 2.7f), new Vector3(2, 270, 0));
            At("u_5_ventana_luis", new Vector3(0.5f, 4.6f, 2.0f), new Vector3(8, 285, 0));
            At("u_6_fachada", new Vector3(5f, 1.7f, 23f), new Vector3(-4, 180, 0));
            At("luis_b_lampara", new Vector3(1.2f, 4.9f, 2.5f), new Vector3(-20, 130, 0));
            // Como se ve de noche: sólo la lamparita, o sólo la luna
            var off = new System.Collections.Generic.List<Light>();
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.enabled && l.name.StartsWith("Luz_") && l.type == LightType.Point && l.name != "Luz_Lamparita") { l.enabled = false; off.Add(l); }
            At("luis_8_lamparita", new Vector3(2.8f, 4.6f, 3.6f), new Vector3(14, 205, 0));
            At("luis_8_lamparita_acostado", new Vector3(1.05f, 3.85f, 0.28f), new Vector3(4, 12, 0));
            var lamp = GameObject.Find("Luz_Lamparita").GetComponent<Light>();
            lamp.enabled = false;
            At("luis_9_oscuro", new Vector3(1.05f, 3.85f, 0.28f), new Vector3(4, 12, 0));
            At("noche_0_carga", new Vector3(1.05f, 3.85f, 0.28f), new Vector3(-25, 12, 0));
            At("noche_1_acostado", new Vector3(1.05f, 3.85f, 0.28f), new Vector3(-25, 12, 0));
            At("noche_2_pieza", new Vector3(2.8f, 4.6f, 3.6f), new Vector3(8, 205, 0));
            At("noche_3_pasillo", new Vector3(1.2f, 4.6f, 4.75f), new Vector3(4, 90, 0));
            At("noche_4_cocina", new Vector3(4.4f, 1.6f, 4.3f), new Vector3(6, 230, 0));
            At("noche_5_comedor", new Vector3(9.3f, 1.6f, 4.4f), new Vector3(6, 215, 0));
            At("noche_6_living", new Vector3(8.6f, 1.6f, 9.2f), new Vector3(6, 262, 0));
            At("noche_7_mama", new Vector3(9.2f, 4.6f, 3.8f), new Vector3(8, 225, 0));
            At("noche_8_bano", new Vector3(5.1f, 4.55f, 3.3f), new Vector3(8, 205, 0));
            // La ventana desde la cama, con la cortina cerrada: la cara y después la rama
            var curtain = Object.FindAnyObjectByType<CasaRefs>().curtain;
            curtain.cloth.localPosition = curtain.closedLocalPos;
            curtain.cloth.localScale = curtain.closedLocalScale;
            var refs = Object.FindAnyObjectByType<CasaRefs>();
            var look = Quaternion.LookRotation(refs.windowHangingFigure.transform.position - new Vector3(1.05f, 3.85f, 0.28f)).eulerAngles;
            foreach (bool withLamp in new[] { true, false })
            {
                lamp.enabled = withLamp;
                string tail = withLamp ? "_lamp" : "_oscuro";
                refs.windowHangingFigure.SetActive(true); refs.windowBranch.SetActive(false);
                At("vent_1_cara" + tail, new Vector3(1.05f, 3.85f, 0.28f), look);
                cam.fieldOfView = 14f; At("vent_2_cara_cerca" + tail, new Vector3(1.05f, 3.85f, 0.28f), look); cam.fieldOfView = 70f;
                refs.windowHangingFigure.SetActive(false); refs.windowBranch.SetActive(true);
                At("vent_3_rama" + tail, new Vector3(1.05f, 3.85f, 0.28f), look);
                cam.fieldOfView = 14f; At("vent_4_rama_cerca" + tail, new Vector3(1.05f, 3.85f, 0.28f), look); cam.fieldOfView = 70f;
            }
            curtain.cloth.localPosition = curtain.openLocalPos;
            curtain.cloth.localScale = curtain.openLocalScale;
            lamp.enabled = true;
            foreach (var l in off) l.enabled = true;
            // Luis como sale en el espejo
            var luis = GameObject.Find("Luis_En_El_Espejo").transform;
            luis.SetPositionAndRotation(new Vector3(1.9f, 3f, 2.5f), Quaternion.Euler(0, 180, 0));
            At("cuerpo_1_frente", new Vector3(1.9f, 4.2f, 0.75f), new Vector3(8, 0, 0));
            At("cuerpo_2_cara", new Vector3(2.05f, 4.6f, 2.0f), new Vector3(2, 345, 0));
            At("cuerpo_3_costado", new Vector3(0.5f, 4.2f, 2.0f), new Vector3(6, 72, 0));
            luis.position = new Vector3(0, -50, 0);
            // Puerta de mamá abierta, desde el pasillo
            var momDoor = GameObject.Find("Puerta_Mama").transform;
            momDoor.localRotation = Quaternion.Euler(0, -95, 0);
            At("casa_1_puerta_mama", new Vector3(9.4f, 4.55f, 4.9f), new Vector3(10, 180, 0));
            At("casa_2_pieza_mama", new Vector3(9.4f, 4.55f, 3.6f), new Vector3(15, 230, 0));
            At("casa_3_escalera_arriba", new Vector3(5.2f, 4.55f, 4.8f), new Vector3(25, 70, 0));
            At("casa_4_pasillo", new Vector3(0.8f, 4.55f, 4.7f), new Vector3(5, 90, 0));
            // La mano con el celular, vista desde los ojos de Luis
            var phone = GameObject.Find("Celular")?.transform;
            if (phone != null)
            {
                var pc = phone.GetComponentInParent<Camera>(true);
                phone.gameObject.SetActive(true);
                phone.localPosition = new Vector3(0.11f, -0.09f, 0.3f);
                phone.localRotation = Quaternion.Euler(-8f, -6f, 0f);
                pc.transform.parent.SetPositionAndRotation(new Vector3(1.6f, 3.0f, 2.2f), Quaternion.Euler(0, 200, 0));
                pc.transform.localPosition = new Vector3(0, 1.55f, 0);
                pc.transform.localRotation = Quaternion.Euler(10, 0, 0);
                var glow = phone.Find("Brillo_Pantalla");
                Shot(pc, dir, "casa_5_mano");
                phone.localPosition = new Vector3(0.13f, -0.06f, 0.22f);
                phone.localRotation = Quaternion.Euler(-25f, -15f, 0f);
                Shot(pc, dir, "casa_6_mano_cerca");
            }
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
