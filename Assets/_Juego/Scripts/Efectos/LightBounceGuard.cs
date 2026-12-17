using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace JuegoDeMiedo
{
    /// <summary>
    /// La luz que rebota deja de enterarse de los cambios si el juego pasa un rato sin dibujarse (ventana minimizada).
    /// Si pasó, la reinicia: la apaga un cuadro y la vuelve a prender.
    /// </summary>
    public class LightBounceGuard : MonoBehaviour
    {
        const int MaxGap = 30;
        SurfaceCacheGIVolumeOverride bounce;
        int lastFrame = -9999, restartFrame = -1;

        void OnEnable()
        {
            GetComponent<Volume>().profile.TryGet(out bounce);
            RenderPipelineManager.beginCameraRendering += OnCamera;
        }

        void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnCamera;

        void OnCamera(ScriptableRenderContext context, Camera cam)
        {
            if (bounce == null || cam.cameraType != CameraType.Game) return;
            int now = Time.frameCount;
            if (now - lastFrame > MaxGap) restartFrame = now;
            lastFrame = now;
            bounce.enabled.value = now != restartFrame;
        }
    }
}
