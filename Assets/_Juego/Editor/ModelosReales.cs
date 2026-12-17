using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// Modelos de Poly Haven y texturas de ambientCG (los dos CC0: uso libre, sin créditos obligatorios).
    /// Acá se configuran los archivos bajados, se arman sus materiales y se colocan en la casa.
    /// </summary>
    public static class ModelosReales
    {
        public const string ModelDir = "Assets/_Juego/Modelos/PolyHaven";
        public const string TexDir = "Assets/_Juego/Texturas/AmbientCG";
        const string MatDir = "Assets/_Juego/Materiales/Reales";

        // ---------- Texturas ----------

        static Texture2D LoadTex(string path, bool normal = false, bool linear = false)
        {
            if (!File.Exists(path)) return null;
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) { AssetDatabase.ImportAsset(path); imp = (TextureImporter)AssetImporter.GetAtPath(path); }
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            bool srgb = !normal && !linear;
            // En los muebles alcanza con 1024 para el relieve y el brillo (el exe pesa la mitad)
            int max = path.Contains("/PolyHaven/") && (normal || linear) ? 1024 : 2048;
            if (imp.maxTextureSize != max || imp.textureType != type || imp.sRGBTexture != srgb || imp.anisoLevel != 8)
            {
                imp.textureType = type;
                imp.sRGBTexture = srgb;
                imp.anisoLevel = 8;
                imp.maxTextureSize = max;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// Unity quiere metal en el rojo, sombra de contacto en el verde y brillo (1 - rugosidad) en el alfa.
        /// Lo arma una sola vez a partir de los archivos bajados y lo guarda como PNG.
        /// </summary>
        static Texture2D Mask(string outPath, string armPath, string roughPath, string aoPath)
        {
            if (!File.Exists(outPath))
            {
                Texture2D Raw(string p)
                {
                    if (p == null || !File.Exists(p)) return null;
                    var t = new Texture2D(2, 2, TextureFormat.RGB24, false, true);
                    t.LoadImage(File.ReadAllBytes(p));
                    return t;
                }
                var arm = Raw(armPath);
                var rough = Raw(roughPath);
                var ao = Raw(aoPath);
                var src = arm != null ? arm : rough;
                if (src == null) return null;
                var a = src.GetPixels32();
                var b = ao != null && ao.width == src.width && ao.height == src.height ? ao.GetPixels32() : null;
                var px = new Color32[a.Length];
                for (int i = 0; i < a.Length; i++)
                    px[i] = arm != null
                        ? new Color32(a[i].b, a[i].r, 0, (byte)(255 - a[i].g))
                        : new Color32(0, b != null ? b[i].r : (byte)255, 0, (byte)(255 - a[i].r));
                var o = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false, true);
                o.SetPixels32(px);
                File.WriteAllBytes(outPath, o.EncodeToPNG());
                AssetDatabase.ImportAsset(outPath);
            }
            return LoadTex(outPath, false, true);
        }

        /// <summary>Le pone color, relieve y brillo reales a un material.</summary>
        static void Fill(Material mat, Texture2D color, Texture2D normal, Texture2D mask, Color tint, float normalScale, float smoothScale)
        {
            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            mat.SetTexture("_BaseMap", color);
            mat.SetColor("_BaseColor", tint);
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", normalScale);
            if (normal != null) mat.EnableKeyword("_NORMALMAP"); else mat.DisableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap", mask);
            mat.SetTexture("_OcclusionMap", mask);
            mat.SetFloat("_Smoothness", smoothScale);
            if (mask != null) { mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.EnableKeyword("_OCCLUSIONMAP"); }
            EditorUtility.SetDirty(mat);
        }

        /// <summary>Viste un material que ya usa la casa (piso, pared, madera...) con una textura de ambientCG.</summary>
        public static void Dress(Material mat, string asset, Color tint, float normalScale = 1f, float smoothScale = 1f)
        {
            string p = TexDir + "/" + asset + "/" + asset + "_";
            if (!File.Exists(p + "Color.jpg")) p = p.Replace("AmbientCG", "PolyHaven");
            Fill(mat, LoadTex(p + "Color.jpg"), LoadTex(p + "NormalGL.jpg", true),
                Mask(p + "Mask.png", null, p + "Roughness.jpg", p + "AmbientOcclusion.jpg"), tint, normalScale, smoothScale);
        }

        static Material ModelMat(string name, string prefix, string res, Color tint)
        {
            Directory.CreateDirectory(MatDir);
            string path = MatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            Fill(mat, LoadTex(prefix + "_diff_" + res + ".jpg"), LoadTex(prefix + "_nor_gl_" + res + ".jpg", true),
                Mask(prefix + "_mask_" + res + ".png", prefix + "_arm_" + res + ".jpg", null, null), tint, 1f, 1f);
            // Hojas de plantas: la silueta viene en una imagen aparte
            var cut = CutOut(prefix, res);
            if (cut != null)
            {
                mat.SetTexture("_BaseMap", cut);
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.45f);
                mat.SetFloat("_Cull", 0f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue = (int)RenderQueue.AlphaTest;
            }
            return mat;
        }

        static Texture2D CutOut(string prefix, string res)
        {
            string a = prefix + "_alpha_" + res + ".jpg", outPath = prefix + "_recorte_" + res + ".png";
            if (!File.Exists(a) || !File.Exists(prefix + "_diff_" + res + ".jpg")) return null;
            if (!File.Exists(outPath))
            {
                var c = new Texture2D(2, 2, TextureFormat.RGB24, false); c.LoadImage(File.ReadAllBytes(prefix + "_diff_" + res + ".jpg"));
                var m = new Texture2D(2, 2, TextureFormat.RGB24, false); m.LoadImage(File.ReadAllBytes(a));
                var cp = c.GetPixels32(); var mp = m.GetPixels32();
                int holes = 0;
                foreach (var p in mp) if (p.r < 100) holes++;
                if (holes < mp.Length / 50 || cp.Length != mp.Length) return null;
                for (int i = 0; i < cp.Length; i++) cp[i].a = mp[i].r;
                var o = new Texture2D(c.width, c.height, TextureFormat.RGBA32, false);
                o.SetPixels32(cp);
                File.WriteAllBytes(outPath, o.EncodeToPNG());
                AssetDatabase.ImportAsset(outPath);
            }
            return LoadTex(outPath);
        }

        // ---------- Colocar ----------

        /// <summary>
        /// Pone un modelo en la casa, apoyado en "localPos", con su material. Sin colisión propia:
        /// la agrega quien lo coloca, con cajas simples.
        /// </summary>
        public static GameObject Place(string model, string res, Transform parent, Vector3 localPos, float yaw, Vector3 scale)
        {
            string dir = ModelDir + "/" + model + "/";
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(dir + model + ".fbx"));
            go.name = model;
            var holder = new GameObject("Modelo_" + model).transform;
            holder.SetParent(parent, false);
            holder.localPosition = localPos;
            holder.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.SetParent(holder, false);
            holder.localScale = scale;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var l in go.GetComponentsInChildren<LODGroup>()) Object.DestroyImmediate(l);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    // Los que no tienen textura propia (vidrios, globo) los viste quien lo coloca
                    string n = mats[i] != null ? mats[i].name : model;
                    if (File.Exists(dir + n + "_diff_" + res + ".jpg")) mats[i] = ModelMat(n, dir + n, res, Color.white);
                    else if (n.EndsWith("_glass") && !n.Contains("ceiling")) mats[i] = Glass();
                }
                r.sharedMaterials = mats;
            }
            return holder.gameObject;
        }

        /// <summary>Cambia un material de un modelo (por nombre).</summary>
        public static void Swap(GameObject model, string matName, Material mat)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(x => x != null && x.name == matName ? mat : x).ToArray();
        }

        public static void Remove(GameObject model, System.Func<string, bool> which)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>().ToArray())
                if (which(r.name)) Object.DestroyImmediate(r.gameObject);
        }

        /// <summary>Alturas de los estantes de un modelo en un punto (tirando un rayo desde arriba).</summary>
        public static List<float> Shelves(GameObject model, Vector3 worldXZ)
        {
            var temp = new List<MeshCollider>();
            foreach (var f in model.GetComponentsInChildren<MeshFilter>())
            {
                var c = f.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh = f.sharedMesh;
                temp.Add(c);
            }
            Physics.SyncTransforms();
            var ys = new List<float>();
            foreach (var c in temp)
            {
                float y = worldXZ.y + 4f;
                while (c.Raycast(new Ray(new Vector3(worldXZ.x, y, worldXZ.z), Vector3.down), out var hit, 8f))
                {
                    if (hit.normal.y > 0.9f) ys.Add(hit.point.y);
                    y = hit.point.y - 0.005f;
                }
            }
            foreach (var c in temp) Object.DestroyImmediate(c);
            ys.Sort((a, b) => b.CompareTo(a));
            return ys;
        }

        static Material Own(string name)
        {
            Directory.CreateDirectory(MatDir);
            string path = MatDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        /// <summary>Vidrio casi invisible.</summary>
        public static Material Glass()
        {
            var mat = Own("Vidrio");
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_BaseColor", new Color(0.6f, 0.7f, 0.75f, 0.06f));
            mat.SetFloat("_Smoothness", 0.95f);
            mat.SetFloat("_SpecularHighlights", 0f); // sin la mancha blanca de cada foco
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Foto vieja del abuelo: una silueta en sepia, fuera de foco (hasta tener la foto final).</summary>
        public static Material GrandpaPhoto()
        {
            var mat = Own("Foto_Abuelo");
            const string png = MatDir + "/Foto_Abuelo.png";
            const int w = 256, h = 320;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h * 2f - 1f;
                    float E(float cx, float cy, float rx, float ry, float soft)
                    {
                        float d = Mathf.Sqrt((u - cx) * (u - cx) / (rx * rx) + (v - cy) * (v - cy) / (ry * ry));
                        return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f - soft, 1f + soft, d));
                    }
                    float g = 0.62f - 0.18f * (u * u + v * v) + 0.05f * Mathf.PerlinNoise(x * 0.02f, y * 0.02f);
                    g = Mathf.Lerp(g, 0.16f, E(0, -1.05f, 0.78f, 0.75f, 0.08f));   // saco
                    g = Mathf.Lerp(g, 0.66f, E(0, -0.52f, 0.13f, 0.28f, 0.2f));    // camisa
                    g = Mathf.Lerp(g, 0.50f, E(0, -0.22f, 0.15f, 0.22f, 0.2f));    // cuello
                    g = Mathf.Lerp(g, 0.57f - 0.16f * Mathf.Clamp01(u * 2.2f + 0.2f), E(0, 0.16f, 0.29f, 0.36f, 0.08f)); // cara
                    g = Mathf.Lerp(g, 0.75f, E(0, 0.46f, 0.3f, 0.13f, 0.3f) * 0.8f); // canas
                    g = Mathf.Lerp(g, 0.28f, Mathf.Max(E(-0.11f, 0.2f, 0.06f, 0.03f, 0.5f), E(0.11f, 0.2f, 0.06f, 0.03f, 0.5f)) * 0.8f); // ojos
                    g = Mathf.Lerp(g, 0.70f, E(0, 0.0f, 0.12f, 0.035f, 0.5f) * 0.8f); // bigote
                    g += (Mathf.PerlinNoise(x * 0.9f, y * 0.9f) - 0.5f) * 0.05f;
                    t.SetPixel(x, y, new Color(g, g * 0.84f, g * 0.62f));
                }
            File.WriteAllBytes(png, t.EncodeToPNG());
            AssetDatabase.ImportAsset(png);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
            mat.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Revisión ----------

        /// <summary>Anota medidas, materiales y piezas de cada modelo (modo batch).</summary>
        public static void Report()
        {
            AssetDatabase.Refresh();
            foreach (var fbx in Directory.GetFiles(ModelDir, "*.fbx", SearchOption.AllDirectories))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbx.Replace('\\', '/'));
                var go = Object.Instantiate(prefab);
                var rs = go.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                Debug.Log("[Modelo] " + prefab.name + " min " + b.min.ToString("F3") + " max " + b.max.ToString("F3"));
                foreach (var r in rs)
                    Debug.Log("[Modelo]    " + r.name + " size " + r.bounds.size.ToString("F3") + " centro " + r.bounds.center.ToString("F3") + " mats " + string.Join(",", r.sharedMaterials.Select(x => x != null ? x.name : "null")));
                Object.DestroyImmediate(go);
            }
        }
    }
}
