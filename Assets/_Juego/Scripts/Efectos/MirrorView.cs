using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Espejo de verdad: una segunda cámara mira la pieza desde "adentro" del espejo y lo que ve se dibuja en el vidrio.
    /// Se ve un poco empañado a propósito, porque Luis todavía no tiene cuerpo.
    /// El vidrio mira hacia su -X y mide width x height.
    /// </summary>
    public class MirrorView : MonoBehaviour
    {
        const int HandLayer = 2; // la mano con el celular no se refleja

        public float width = 0.5f, height = 1.2f;
        [Tooltip("Cuánto se empaña (0 = perfecto).")]
        public float blur = 2.2f;

        Camera cam;
        Renderer glass;
        RenderTexture rt;
        bool handHidden;

        void Start()
        {
            glass = GetComponent<Renderer>();
            rt = new RenderTexture(512, 1024, 24, RenderTextureFormat.DefaultHDR)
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
            cam.depth = -10;
            cam.enabled = false;
        }

        void OnDestroy()
        {
            if (rt != null) rt.Release();
        }

        void LateUpdate()
        {
            var main = Camera.main;
            if (main == null) return;
            HideHand();
            Vector3 normal = -transform.right;
            Vector3 eye = main.transform.position - transform.position;
            float dist = Vector3.Dot(eye, normal);
            cam.enabled = dist > 0.05f && eye.sqrMagnitude < 49f && GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(main), glass.bounds);
            if (!cam.enabled) return;

            // El ojo reflejado del otro lado del vidrio, mirando la pieza justo a través del marco
            Vector3 up = Vector3.up, right = Vector3.Cross(up, normal);
            Vector3 mirrored = eye - 2f * dist * normal;
            float x = Vector3.Dot(mirrored, right), y = Vector3.Dot(mirrored, up);
            cam.transform.SetPositionAndRotation(transform.position + mirrored, Quaternion.LookRotation(normal, up));
            cam.backgroundColor = main.backgroundColor;
            cam.projectionMatrix = Matrix4x4.Frustum(-width / 2 - x, width / 2 - x, -height / 2 - y, height / 2 - y, dist, dist + 15f);
        }

        /// <summary>Dibuja el reflejo ahora mismo (para las fotos del robot, que corre sin pantalla).</summary>
        public void RenderNow()
        {
            if (cam != null && cam.enabled) cam.Render();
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
