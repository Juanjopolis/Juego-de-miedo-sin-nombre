using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace JuegoDeMiedo.EditorTools
{
    /// <summary>Atajos para correr cosas desde la línea de comandos (modo batch).</summary>
    public static class BatchTools
    {
        public static void BuildHouse()
        {
            CasaBuilder.BuildAll();
            AssetDatabase.SaveAssets();
            Debug.Log("[Batch] Casa armada.");
        }

        [MenuItem("Juego/Armar el .exe de la demo")]
        public static void BuildWindows()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Juego/Escenas/MenuPrincipal.unity", "Assets/_Juego/Escenas/Casa.unity" },
                locationPathName = "Build/Demo/NoApaguesLaLuz.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[Batch] Build: " + report.summary.result + " " + report.summary.totalSize / (1024 * 1024) + " MB");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
