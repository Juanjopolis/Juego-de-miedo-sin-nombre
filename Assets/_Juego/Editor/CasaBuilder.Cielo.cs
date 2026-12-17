using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>Cielo, lluvia, la calle de noche (faroles, postes con cables, árboles y guirnalda del vecino).</summary>
    public static partial class CasaBuilder
    {
        static Material SkyMat(string name)
        {
            string png = Root + "/Texturas/Propias/" + name + ".png", path = Root + "/Materiales/" + name + ".mat";
            var imp = (TextureImporter)AssetImporter.GetAtPath(png);
            if (imp.maxTextureSize != 4096 || imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                imp.maxTextureSize = 4096; imp.mipmapEnabled = false; imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.SaveAndReimport();
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = Shader.Find("Skybox/Panoramic");
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(png));
            mat.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
            mat.SetFloat("_Exposure", 1f);
            mat.SetFloat("_Mapping", 1f);
            mat.SetFloat("_ImageType", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void BuildSky(CasaRefs r)
        {
            var sky = new GameObject("Cielo").AddComponent<Sky>();
            sky.night = SkyMat("Cielo_Noche");
            sky.storm = SkyMat("Cielo_Tormenta");
            RenderSettings.skybox = sky.night;
            r.weather.sky = sky;

            // Lluvia: una cortina afuera de cada ventana (adentro no llueve)
            string path = Root + "/Materiales/Lluvia.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_BaseColor", new Color(0.3f, 0.36f, 0.48f, 0.35f));
            EditorUtility.SetDirty(mat);
            var list = new List<ParticleSystem>();
            void Rain(string name, Vector3 c, Vector3 size)
            {
                var go = new GameObject("Lluvia_" + name);
                go.transform.SetParent(sky.transform, false);
                go.transform.position = c;
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = false; main.loop = true; main.prewarm = true;
                main.startLifetime = c.y / 10f; main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.012f);
                main.maxParticles = 900;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var vel = ps.velocityOverLifetime;
                vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(0.7f, 1.1f); vel.y = new ParticleSystem.MinMaxCurve(-10.5f, -9.5f); vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
                var em = ps.emission; em.rateOverTime = 620f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size;
                var rr = go.GetComponent<ParticleSystemRenderer>();
                rr.renderMode = ParticleSystemRenderMode.Stretch;
                rr.velocityScale = 0.035f; rr.lengthScale = 1f;
                rr.sharedMaterial = mat;
                rr.shadowCastingMode = ShadowCastingMode.Off;
                list.Add(ps);
            }
            Rain("Oeste", new Vector3(-3.2f, 8f, 2.6f), new Vector3(4f, 0.1f, 5f));
            Rain("Sur", new Vector3(7.4f, 8f, -2.6f), new Vector3(5f, 0.1f, 4f));
            Rain("Este", new Vector3(12.2f, 8f, 2.4f), new Vector3(3f, 0.1f, 5f));
            Rain("Norte", new Vector3(5f, 8f, 13.6f), new Vector3(9f, 0.1f, 4f));
            sky.rain = list.ToArray();
        }

        /// <summary>Las cositas (lápices, tornillos, perillas) no hacen sombra: no se nota y el juego va más rápido.</summary>
        static void TinyThingsCastNoShadow()
        {
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
                if (r.shadowCastingMode == ShadowCastingMode.On && r.bounds.size.magnitude < 0.22f) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>
        /// Recorta la luz con la forma de la ventana, vista desde el foco: sin esto, el foco de afuera
        /// dibuja un círculo en la pared de la casa.
        /// </summary>
        static Texture2D WindowCookie(Light l, string name, Vector3[] corners)
        {
            const int n = 128;
            float k = 1f / Mathf.Tan(l.spotAngle * 0.5f * Mathf.Deg2Rad);
            var p = corners.Select(c => { var q = l.transform.InverseTransformPoint(c); return new Vector2(q.x / q.z * k, q.y / q.z * k); }).ToArray();
            float area = 0f;
            for (int i = 0; i < 4; i++) area += p[i].x * p[(i + 1) % 4].y - p[(i + 1) % 4].x * p[i].y;
            string path = Root + "/Texturas/Propias/Recorte_" + name + ".png";
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var t = new Vector2((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1);
                    float d = 9f;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 a = p[i], e = p[(i + 1) % 4] - a, w = t - a;
                        d = Mathf.Min(d, (e.x * w.y - e.y * w.x) / e.magnitude * Mathf.Sign(area));
                    }
                    float v = Mathf.Clamp01(d * n / 2 / 2f);
                    tex.SetPixel(x, y, new Color(v, v, v, v));
                }
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = false; imp.sRGBTexture = false; imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void StreetTree(Transform o, Vector3 pos, float size, int seed)
        {
            var t = Placed("Arbol_Vereda", o, pos, seed * 40f);
            t.localScale = Vector3.one * size;
            Shape("Tronco", t, Vector3.zero, Formas.Branch(new Vector3(0, 0, 0), new Vector3(0.12f, 1.3f, 0.05f), new Vector3(0f, 2.7f, 0f), 0.16f, 0.09f), m.Bark);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f + seed;
                Shape("Rama", t, Vector3.zero, Formas.Branch(new Vector3(0, 2.3f, 0), new Vector3(Mathf.Sin(a) * 0.5f, 3.1f, Mathf.Cos(a) * 0.5f), new Vector3(Mathf.Sin(a) * 1.1f, 3.9f, Mathf.Cos(a) * 1.1f), 0.07f, 0.02f), m.Bark);
            }
            Shape("Copa", t, new Vector3(0, 4.1f, 0), Leaves(1500, 70 + seed, r =>
            {
                int b = r.Next(7);
                var c = new Vector3(Mathf.Sin(b * 2.4f) * 1f, (b % 3) * 0.55f - 0.4f, Mathf.Cos(b * 2.4f) * 1f);
                var d = new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1);
                return c + d.normalized * Mathf.Sqrt((float)r.NextDouble()) * 0.95f;
            }, 0.2f), m.Leaves);
        }

        static Material Glow(string name, Color c, float power)
        {
            var mat = MakeMat(name, c * 0.4f, 0.3f);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            mat.SetColor("_EmissionColor", c * power);
            return mat;
        }

        static void StreetAtNight(Transform o)
        {
            // Postes de luz de madera con los cables colgando, del lado de enfrente
            var posts = new[] { -22f, -6f, 10f, 26f };
            foreach (float x in posts)
            {
                Shape("Poste", o, new Vector3(x, -0.1f, 25.1f), Formas.Lathe(new(0.001f, 0f), new(0.14f, 0f), new(0.1f, 7.2f), new(0.001f, 7.22f)), m.Bark);
                Box("Cruceta", o, new Vector3(x, 6.7f, 25.1f), new Vector3(0.1f, 0.1f, 1.6f), m.DarkWood, false);
            }
            for (int i = 0; i + 1 < posts.Length; i++)
                foreach (var (z, sag) in new[] { (24.4f, 0.55f), (25.1f, 0.7f), (25.8f, 0.6f) })
                {
                    var pts = new Vector3[13];
                    for (int k = 0; k < 13; k++) { float t = k / 12f; pts[k] = new Vector3(Mathf.Lerp(posts[i], posts[i + 1], t), 6.8f - sag * 4f * t * (1 - t), z); }
                    Shape("Cable", o, Vector3.zero, Formas.Tube(0.012f, pts), m.Black).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            StreetTree(o, new Vector3(-4.2f, -0.12f, 16.6f), 0.9f, 1);
            StreetTree(o, new Vector3(13.6f, -0.12f, 16.6f), 1f, 2);
            StreetTree(o, new Vector3(-9.5f, -0.12f, 27.6f), 1.15f, 3);
            StreetTree(o, new Vector3(8.8f, -0.12f, 28.2f), 1.1f, 4);
            StreetTree(o, new Vector3(-13f, -0.12f, -1.5f), 1.3f, 5);
            StreetTree(o, new Vector3(12.6f, -0.12f, -6.4f), 1.1f, 6);
            ModelosReales.Place("covered_car", "1k", o, new Vector3(-3.5f, -0.11f, 23.4f), 90, Vector3.one);

            // La guirnalda de Navidad del vecino de enfrente (su casa arranca en z = 30)
            var colors = new[] { new Color(1f, 0.12f, 0.08f), new Color(0.15f, 1f, 0.25f), new Color(1f, 0.65f, 0.15f), new Color(0.2f, 0.4f, 1f) };
            for (int c = 0; c < colors.Length; c++)
            {
                var list = new List<(Vector3, Vector3)>();
                for (int i = c; i < 44; i += colors.Length)
                    list.Add((new Vector3(-4.1f + i * 0.255f, 2.86f - 0.12f * Mathf.Abs(Mathf.Sin(i * 0.52f)), 29.45f), Vector3.one * 0.06f));
                Shape("Guirnalda_Vecino", o, Vector3.zero, BoxesMesh("Guirnalda", 1f, 1, list), Glow("Guirnalda_" + c, colors[c], 2.2f)).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
