using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>Configura la calidad gráfica del juego (luz que rebota, reflejos, sombras). Se corre una vez y queda guardado.</summary>
    public static class Graficos
    {
        const string RendererPath = "Assets/Settings/PC_Renderer.asset";
        const string PipelinePath = "Assets/Settings/PC_RPAsset.asset";

        public static void Setup()
        {
            var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
            Feature<SurfaceCacheGIRendererFeature>(data, "Luz_Que_Rebota");
            Feature<ScreenSpaceReflectionRendererFeature>(data, "Reflejos");
            var ao = new SerializedObject(data.rendererFeatures.First(f => f != null && f.name == "ScreenSpaceAmbientOcclusion"));
            ao.FindProperty("m_Settings.Intensity").floatValue = 0.9f;
            ao.FindProperty("m_Settings.Radius").floatValue = 0.28f;
            ao.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.35f;
            ao.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);

            var rp = new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath));
            rp.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;
            rp.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue = 1024;
            rp.FindProperty("m_AdditionalLightsShadowResolutionTierMedium").intValue = 512;
            // Sombras: suavizado medio y hasta la vereda de enfrente (más lejos no se nota y cuesta caro)
            rp.FindProperty("m_SoftShadowQuality").intValue = 2;
            rp.FindProperty("m_ShadowDistance").floatValue = 28f;
            rp.FindProperty("m_ShadowCascadeCount").intValue = 3;
            rp.ApplyModifiedPropertiesWithoutUndo();

            // La luz que rebota necesita leer las mallas de la placa y no anda con las mallas pegadas entre sí
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneWindows64, false);
            UnityEditor.Rendering.EditorGraphicsSettings.defaultMeshBufferTarget = UnityEditor.Rendering.DefaultMeshBufferTarget.Raw;
            AssetDatabase.SaveAssets();
            Debug.Log("[Batch] Graficos listos: " + string.Join(", ", data.rendererFeatures.Select(f => f.name)));
        }

        static T Feature<T>(ScriptableRendererData data, string name) where T : ScriptableRendererFeature
        {
            var old = data.rendererFeatures.OfType<T>().FirstOrDefault();
            if (old != null) return old;
            var f = ScriptableObject.CreateInstance<T>();
            f.name = name;
            AssetDatabase.AddObjectToAsset(f, data);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id);
            var so = new SerializedObject(data);
            var list = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = f;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            return f;
        }
    }
}
