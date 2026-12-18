using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>
    /// La mano derecha de Luis agarrando el celular. El modelo sale de Herramientas/mano/mano.py (cuerpo base de MakeHuman, CC0):
    /// ya viene con la pose, en coordenadas del celular (pantalla hacia -Z). Acá se arma la malla, la piel y la manga.
    /// </summary>
    public static class ManoLuis
    {
        const string MeshPath = "Assets/_Juego/Modelos/Generados/Mano_Luis.asset";
        const string Src = "Assets/_Juego/Modelos/Mano/";
        const string MatDir = "Assets/_Juego/Materiales/Reales";

        static Vector3 Wrist, Elbow;

        static Mesh Skin()
        {
            using var r = new BinaryReader(File.OpenRead(Src + "mano_celular.bytes"));
            Vector3 V3() => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            int n = r.ReadInt32(), tris = r.ReadInt32();
            Wrist = V3(); Elbow = V3();
            var v = new Vector3[n]; var nor = new Vector3[n]; var uv = new Vector2[n]; var t = new int[tris * 3];
            for (int i = 0; i < n; i++) v[i] = V3();
            for (int i = 0; i < n; i++) nor[i] = V3();
            for (int i = 0; i < n; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            for (int i = 0; i < t.Length; i++) t[i] = r.ReadInt32();
            // Unity dibuja la cara que se ve en sentido horario
            if (Vector3.Dot(Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]), nor[t[0]]) < 0f) System.Array.Reverse(t);
            var m = new Mesh { name = "Mano_Luis", indexFormat = IndexFormat.UInt32, vertices = v, normals = nor, uv = uv, triangles = t };
            m.RecalculateTangents();
            m.RecalculateBounds();
            MeshUtility.Optimize(m);
            return m;
        }

        static Mesh Sleeve()
        {
            Vector3 dir = (Elbow - Wrist).normalized;
            Vector3 side = Vector3.Cross(dir, Vector3.forward).normalized, up = Vector3.Cross(side, dir);
            return Formas.Surface("Manga", 56, 60, (a, b) =>
            {
                // b: 0 = adentro del puño, sale, dobla y sube hacia el codo
                float an = a * Mathf.PI * 2f;
                float s, r;
                if (b < 0.1f) { s = Mathf.Lerp(0.06f, 0.034f, b / 0.1f); r = 0.0325f; }
                else if (b < 0.16f) { float k = (b - 0.1f) / 0.06f; s = 0.034f - 0.003f * Mathf.Sin(k * Mathf.PI); r = Mathf.Lerp(0.0325f, 0.0365f, k); }
                else if (b < 0.4f) { float k = (b - 0.16f) / 0.24f; s = Mathf.Lerp(0.034f, 0.062f, k); r = 0.0365f + 0.0006f * Mathf.Cos(an * 28f); }
                else
                {
                    float k = (b - 0.4f) / 0.6f;
                    s = Mathf.Lerp(0.062f, 0.3f, k);
                    float fold = Mathf.Sin(s * 170f + Mathf.Sin(an * 2f + 1f) * 1.6f + Mathf.Sin(an * 3f) * 0.8f);
                    r = Mathf.Lerp(0.037f, 0.052f, Mathf.Sqrt(k)) + 0.0028f * fold * Mathf.Clamp01(k * 8f) * (1f - 0.5f * k);
                }
                return Wrist + dir * s + (side * Mathf.Cos(an) + up * Mathf.Sin(an)) * r;
            }, (a, b) => new Vector2(a * 0.8f, b * 1.1f), (side * -1f));
        }

        static Material SkinMat()
        {
            Directory.CreateDirectory(MatDir);
            Texture2D Tex(string file, bool normal)
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(Src + file);
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (imp.textureType != type || imp.anisoLevel != 4) { imp.textureType = type; imp.anisoLevel = 4; imp.SaveAndReimport(); }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(Src + file);
            }
            const string path = MatDir + "/Piel_Mano_Luis.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetTexture("_BaseMap", Tex("Mano_Color.png", false));
            mat.SetTexture("_BumpMap", Tex("Mano_Normal.png", true));
            mat.SetFloat("_BumpScale", 0.8f);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetColor("_BaseColor", new Color(0.72f, 0.7f, 0.7f));
            mat.SetFloat("_Smoothness", 0.4f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Agrega la mano y la manga como hijas del celular.</summary>
        public static void Build(Transform phone, Material sleeveMat)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MeshPath));
            AssetDatabase.DeleteAsset(MeshPath);
            var skin = Skin();
            AssetDatabase.CreateAsset(skin, MeshPath);
            var root = new GameObject("Mano_Derecha").transform;
            root.SetParent(phone, false);
            void Part(string name, Mesh mesh, Material mat)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Part("Piel", skin, SkinMat());
            root.Find("Piel").gameObject.AddComponent<PulgarMano>(); // el pulgar toca la pantalla
            Part("Manga", Sleeve(), sleeveMat);
        }
    }
}
