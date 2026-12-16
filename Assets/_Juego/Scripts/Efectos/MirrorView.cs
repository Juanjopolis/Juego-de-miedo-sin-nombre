using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Espejo de verdad: una segunda cámara mira la pieza desde "adentro" del espejo y lo que ve se dibuja en el vidrio.
    /// También muestra a Luis (MirrorBody), que la cámara de Luis no dibuja.
    /// El vidrio mira hacia su -X y mide width x height.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class MirrorView : MonoBehaviour
    {
        const int HandLayer = 2;          // la mano con el celular no se refleja
        public const int BodyLayer = 8;   // el cuerpo de Luis: sólo existe para los espejos

        public float width = 0.5f, height = 1.2f;
        [Tooltip("Cuánto se empaña (0 = perfecto).")]
        public float blur = 0.6f;

        [Tooltip("Hasta dónde llega la pieza enfrente del espejo: más lejos hay una pared y no hace falta dibujarlo.")]
        public float depth = 7f;

        Camera cam;
        Renderer glass;
        RenderTexture rt;
        bool handHidden;

        public RenderTexture Picture => rt;
        /// <summary>¿Se dibujó en este cuadro?</summary>
        public bool Drawn { get; private set; }

        void Start()
        {
            glass = GetComponent<Renderer>();
            int h = 1024, w = Mathf.Max(256, Mathf.RoundToInt(h * width / height / 64f) * 64);
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR)
            {
                useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, mipMapBias = blur, wrapMode = TextureWrapMode.Clamp
            };
            glass.material.SetTexture("_BaseMap", rt);
            var go = new GameObject("Camara_Espejo");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.targetTexture = rt;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.cullingMask = ~(1 << HandLayer);
            cam.useOcclusionCulling = false;
            cam.enabled = false; // se dibuja a mano, siempre antes que la vista de Luis
        }

        void OnDestroy()
        {
            if (rt != null) rt.Release();
        }

        void LateUpdate()
        {
            Drawn = false;
            var main = Camera.main;
            if (main == null || !Aim(main)) return;
            if (!Application.isBatchMode) RenderNow();
        }

        /// <summary>El ojo reflejado del otro lado del vidrio, mirando la pieza justo a través del marco.</summary>
        bool Aim(Camera main)
        {
            HideHand();
            Vector3 normal = -transform.right;
            Vector3 eye = main.transform.position - transform.position;
            float dist = Vector3.Dot(eye, normal);
            if (dist < 0.02f || dist > depth || eye.sqrMagnitude > 49f) return false;
            // El control de "¿está a la vista?" va holgado: si se corta justo en el borde, queda un cuadro viejo
            var b = glass.bounds;
            b.Expand(0.3f);
            if (!GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(main), b)) return false;

            Vector3 up = Vector3.up, right = Vector3.Cross(up, normal);
            Vector3 mirrored = eye - 2f * dist * normal;
            float x = Vector3.Dot(mirrored, right), y = Vector3.Dot(mirrored, up);
            cam.transform.SetPositionAndRotation(transform.position + mirrored, Quaternion.LookRotation(normal, up));
            cam.backgroundColor = main.backgroundColor;
            // Unity reparte las luces en la pantalla según estas distancias: tienen que ser las mismas
            // que las de la proyección. Si no coinciden, el reflejo se queda sin luces (negro) según dónde esté parado.
            cam.nearClipPlane = dist;
            cam.farClipPlane = dist + 15f;
            cam.projectionMatrix = Matrix4x4.Frustum(-width / 2 - x, width / 2 - x, -height / 2 - y, height / 2 - y, dist, dist + 15f);
            Drawn = true;
            return true;
        }

        public void RenderNow()
        {
            if (cam == null || !Drawn) return;
            // El vidrio no se tiene que ver a sí mismo: tapaba la imagen con la del cuadro anterior,
            // cada vez más oscura, hasta quedar negro
            glass.forceRenderingOff = true;
            cam.Render();
            glass.forceRenderingOff = false;
        }

        void HideHand()
        {
            if (handHidden) return;
            var phone = FindAnyObjectByType<PhoneController>();
            if (phone == null) return;
            foreach (var t in phone.phone.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = HandLayer;
            handHidden = true;
        }
    }
}
