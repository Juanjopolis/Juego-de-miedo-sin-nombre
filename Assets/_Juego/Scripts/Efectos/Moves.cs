using System.Collections;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Movimientos cortos para que las cosas viajen a la mano (o a su lugar) en vez de aparecer de golpe.</summary>
    public static class Moves
    {
        /// <summary>Con la pantalla en negro (al cargar) todo se acomoda de golpe.</summary>
        public static bool Instant => ScreenFader.Instance == null || ScreenFader.Instance.Alpha > 0.9f;

        /// <summary>Copia sólo lo que se ve de un objeto (sin choques ni scripts), para animarla sin tocar el original.</summary>
        public static Transform Copy(Transform source)
        {
            var root = new GameObject("Copia_" + source.name).transform;
            root.SetPositionAndRotation(source.position, source.rotation);
            foreach (var r in source.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.TryGetComponent<MeshFilter>(out var f)) continue;
                var part = new GameObject(r.name).transform;
                part.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                part.localScale = r.transform.lossyScale;
                part.SetParent(root, true);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                var copy = part.gameObject.AddComponent<MeshRenderer>();
                copy.sharedMaterials = r.sharedMaterials;
                copy.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }

        /// <summary>Lleva algo hasta un punto relativo a "parent" (que puede moverse mientras tanto, como la cámara).</summary>
        public static IEnumerator Glide(Transform t, Transform parent, Vector3 localPos, Quaternion localRot, float seconds, float arc = 0f)
        {
            if (t == null) yield break;
            t.SetParent(null, true);
            Vector3 from = t.position;
            Quaternion rot = t.rotation;
            for (float k = 0f; k < 1f && t != null; k += Time.deltaTime / Mathf.Max(0.01f, seconds))
            {
                float e = Mathf.SmoothStep(0f, 1f, k);
                t.SetPositionAndRotation(Vector3.Lerp(from, World(parent, localPos), e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * arc), Quaternion.Slerp(rot, Turn(parent) * localRot, e));
                yield return null;
            }
            if (t == null) yield break;
            t.SetPositionAndRotation(World(parent, localPos), Turn(parent) * localRot);
            if (parent != null) t.SetParent(parent, true);
        }

        static Vector3 World(Transform parent, Vector3 p) => parent != null ? parent.TransformPoint(p) : p;
        static Quaternion Turn(Transform parent) => parent != null ? parent.rotation : Quaternion.identity;

        /// <summary>Luis agarra algo y se lo guarda: viaja a la mano y sale de la vista por abajo.</summary>
        public static IEnumerator Pocket(Transform source, Camera cam, float seconds = 0.55f)
        {
            var copy = Copy(source);
            yield return Glide(copy, cam.transform, new Vector3(0.12f, -0.2f, 0.4f), Quaternion.Euler(-60f, 0f, 0f), seconds * 0.6f, 0.04f);
            yield return Glide(copy, cam.transform, new Vector3(0.14f, -0.55f, 0.3f), Quaternion.Euler(-80f, 0f, 0f), seconds * 0.4f);
            if (copy != null) Object.Destroy(copy.gameObject);
        }
    }
}
