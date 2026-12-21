using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// Arma a Mariana y al Gordito con huesos: lee las partes (.obj) y el esqueleto (.json que sacan los scripts de
    /// Herramientas/personajes), reparte el peso de cada vértice entre los huesos cercanos y guarda un prefab en
    /// Assets/_Juego/Personajes. Después saca una tira de fotos caminando para ver que se mueva bien.
    /// </summary>
    public static class ConstructorPersonajes
    {
        [System.Serializable] class Hueso { public string name, parent; public float[] head, tail; public float radius; }
        [System.Serializable] class Lista { public Hueso[] h; }

        const string Out = "Assets/_Juego/Personajes/";

        public static void Todo() { Mariana(); Gordito(); Tiras(); }

        public static void Mariana()
        {
            var d = "Assets/_Juego/Disenos/Mariana/";
            var partes = new List<(string obj, Material mat, bool cabeza)>();
            foreach (var p in new[] { "Cuerpo", "Ropa", "Pelo", "Cejas", "Pestanas", "Ojos" })
                partes.Add((d + "Mariana_" + p + ".obj", DisenoPersonajes.Mat("Mariana", p), p is "Pelo" or "Cejas" or "Pestanas" or "Ojos"));
            Armar("Mariana", partes, d + "Mariana_huesos.json", RigAnimador.Tipo.Humana);
        }

        public static void Gordito()
        {
            var d = "Assets/_Juego/Disenos/GatoMint/";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(d + "gato.mat");
            Armar("Gordito", new List<(string, Material, bool)> { (d + "gato.obj", mat, false) }, "Assets/_Juego/Disenos/Gordito2/Gordito_huesos.json", RigAnimador.Tipo.Gato);
        }

        static void Armar(string nombre, List<(string obj, Material mat, bool cabeza)> partes, string json, RigAnimador.Tipo tipo)
        {
            Directory.CreateDirectory(Out);
            var huesos = JsonUtility.FromJson<Lista>("{\"h\":" + File.ReadAllText(json) + "}").h;
            var root = new GameObject(nombre);
            var tr = new Dictionary<string, Transform>();
            Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);
            foreach (var h in huesos)
            {
                var g = new GameObject(h.name);
                g.transform.SetParent(string.IsNullOrEmpty(h.parent) ? root.transform : tr[h.parent], false);
                g.transform.position = V(h.head);
                tr[h.name] = g.transform;
            }
            var lista = huesos.Select(h => tr[h.name]).ToArray();
            var bind = lista.Select(t => t.worldToLocalMatrix * root.transform.localToWorldMatrix).ToArray();
            foreach (var (obj, mat, cabeza) in partes)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(obj);
                if (src == null) { Debug.LogWarning("[Modelo] falta " + obj); continue; }
                var original = src.GetComponentInChildren<MeshFilter>().sharedMesh;
                var mesh = Object.Instantiate(original);
                mesh.name = nombre + "_" + Path.GetFileNameWithoutExtension(obj);
                mesh.RecalculateNormals();
                SuavizarCosturas(mesh);
                var pos = mesh.vertices;
                var bw = new BoneWeight[pos.Length];
                int head = System.Array.FindIndex(huesos, h => h.name == "Head");
                for (int i = 0; i < pos.Length; i++)
                {
                    if (cabeza) { bw[i] = new BoneWeight { boneIndex0 = head, weight0 = 1f }; continue; }
                    var w = new List<(int i, float w)>();
                    float best = float.MaxValue; int bi = 0;
                    for (int b = 0; b < huesos.Length; b++)
                    {
                        float dist = DistSeg(pos[i], V(huesos[b].head), V(huesos[b].tail));
                        float rel = dist / huesos[b].radius;
                        if (dist < best) { best = dist; bi = b; }
                        float wt = Mathf.Max(0f, 1f - rel); wt *= wt;
                        if (wt > 0.001f) w.Add((b, wt));
                    }
                    if (w.Count == 0) w.Add((bi, 1f));
                    var top = w.OrderByDescending(x => x.w).Take(4).ToList();
                    float sum = top.Sum(x => x.w);
                    int[] idx = new int[4]; float[] wv = new float[4];
                    for (int k = 0; k < top.Count; k++) { idx[k] = top[k].i; wv[k] = top[k].w / sum; }
                    bw[i] = new BoneWeight { boneIndex0 = idx[0], weight0 = wv[0], boneIndex1 = idx[1], weight1 = wv[1], boneIndex2 = idx[2], weight2 = wv[2], boneIndex3 = idx[3], weight3 = wv[3] };
                }
                mesh.boneWeights = bw; mesh.bindposes = bind;
                var asset = Out + mesh.name + ".asset";
                AssetDatabase.DeleteAsset(asset);
                AssetDatabase.CreateAsset(mesh, asset);
                var go = new GameObject(Path.GetFileNameWithoutExtension(obj));
                go.transform.SetParent(root.transform, false);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = mesh; smr.sharedMaterial = mat; smr.bones = lista; smr.rootBone = lista[0];
                smr.localBounds = new Bounds(new Vector3(0, 0.8f, 0), new Vector3(2f, 2f, 2f));
                smr.updateWhenOffscreen = false;
                bool fino = obj.Contains("Pelo") || obj.Contains("Pestanas") || obj.Contains("Cejas");
                smr.shadowCastingMode = obj.Contains("Pestanas") || obj.Contains("Cejas") || obj.Contains("Mariana_Cuerpo") ? ShadowCastingMode.Off : ShadowCastingMode.On; // el cuerpo debajo de la ropa no tira sombra sobre ella (manchas)
                smr.receiveShadows = !(obj.Contains("Mariana_Ropa") || obj.Contains("Mariana_Cuerpo")); // sin sombras sobre sí misma: evita las manchas oscuras
            }
            var anim = root.AddComponent<RigAnimador>(); anim.tipo = tipo;
            string prefab = Out + nombre + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
            Object.DestroyImmediate(root);
            Debug.Log("[Modelo] prefab " + prefab);
        }

        static float DistSeg(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float t = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return (p - (a + ab * t)).magnitude;
        }

        // ------------------------------------------------------------------ fotos
        public static void Tiras()
        {
            string dir = System.Environment.GetEnvironmentVariable("CAPTURAS_DIR");
            if (string.IsNullOrEmpty(dir)) dir = "Capturas";
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.36f, 0.36f, 0.38f);
            var gris = new Material(Shader.Find("Universal Render Pipeline/Lit")); gris.SetColor("_BaseColor", new Color(0.42f, 0.42f, 0.43f));
            var piso = GameObject.CreatePrimitive(PrimitiveType.Plane); piso.transform.localScale = Vector3.one * 3f; piso.GetComponent<Renderer>().sharedMaterial = gris;
            var l = new GameObject("L").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.7f; l.transform.rotation = Quaternion.Euler(45, 150, 0); l.shadows = LightShadows.Soft;
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.4f, 0.4f, 0.41f); cam.nearClipPlane = 0.02f;
            cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            foreach (var (nombre, h, dist, poses) in new[] { ("Mariana", 0.85f, 4.2f, new[] { RigAnimador.Pose.Quieta, RigAnimador.Pose.Lavar, RigAnimador.Pose.Hablar }),
                                                              ("Gordito", 0.25f, 1.6f, new[] { RigAnimador.Pose.Quieta, RigAnimador.Pose.Sentado, RigAnimador.Pose.Pis, RigAnimador.Pose.Dormida }) })
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Out + nombre + ".prefab");
                if (pf == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                var an = go.GetComponent<RigAnimador>();
                go.transform.rotation = Quaternion.Euler(0, 90, 0); // de costado a la cámara
                cam.fieldOfView = 30f;
                cam.transform.position = new Vector3(dist, h + 0.1f, 0); cam.transform.LookAt(new Vector3(0, h, 0));
                cam.transform.position = new Vector3(0, h + 0.1f, 0) + cam.transform.forward * 0 + new Vector3(0, 0, 0);
                cam.transform.position = new Vector3(dist, h + 0.1f, 0);
                cam.transform.LookAt(new Vector3(0, h, 0));
                // la cámara mira desde +x: la figura mira a +x girada 90 => de costado
                go.transform.rotation = Quaternion.Euler(0, 0, 0);
                for (int p = 0; p < 8; p++)
                {
                    an.pose = RigAnimador.Pose.Quieta;
                    an.Evaluar(p / 8f * Mathf.PI * 2f, 0.3f, 1f);
                    Shot(cam, dir, nombre + "_camina_" + p);
                }
                foreach (var pose in poses)
                {
                    an.pose = pose; an.Evaluar(0.6f, 1.3f, 0f);
                    go.transform.rotation = Quaternion.Euler(0, 40, 0);
                    Shot(cam, dir, nombre + "_pose_" + pose);
                    go.transform.rotation = Quaternion.identity;
                }
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>Los vértices partidos por las costuras de la textura quedan con normales distintas: se promedian por posición.</summary>
        static void SuavizarCosturas(Mesh mesh)
        {
            var v = mesh.vertices; var n = mesh.normals;
            var suma = new Dictionary<Vector3Int, Vector3>();
            Vector3Int K(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f), Mathf.RoundToInt(p.z * 2000f));
            for (int i = 0; i < v.Length; i++) { var k = K(v[i]); suma[k] = suma.TryGetValue(k, out var s) ? s + n[i] : n[i]; }
            for (int i = 0; i < v.Length; i++) n[i] = suma[K(v[i])].normalized;
            mesh.normals = n;
        }

        static void Shot(Camera cam, string dir, string name)
        {
            // En el editor sin ventana la piel no se actualiza sola: se obliga a recalcularla
            foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude)) { smr.enabled = false; smr.enabled = true; }
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            EditorApplication.QueuePlayerLoopUpdate();
            var rt = new RenderTexture(500, 600, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(500, 600, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 500, 600), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }
    }
}
