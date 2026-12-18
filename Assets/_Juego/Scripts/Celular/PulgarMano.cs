using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// El pulgar de Luis se mueve: toca la pantalla cuando apretás una tecla del celular, desliza con las flechas
    /// y tiembla un poco cuando tiene miedo. Dobla sólo los puntos de la mano cercanos a la yema del pulgar.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public class PulgarMano : MonoBehaviour
    {
        /// <summary>Dónde descansa la yema del pulgar, en el espacio del celular (sale de Herramientas/mano/mano.py).</summary>
        static readonly Vector3 Tip = new Vector3(0.0352f, 0.012f, -0.0046f);
        const float Reach = 0.05f;

        static PulgarMano instance;
        Mesh mesh;
        Vector3[] rest, now;
        int[] thumb;
        float[] weight;
        float tapAt = -9f;
        Vector2 slide;
        bool dirty;

        /// <summary>Un toque en la pantalla. dir: hacia dónde desliza (0,0 = un toque en el lugar).</summary>
        public static void Tap(Vector2 dir)
        {
            if (instance == null) return;
            instance.tapAt = Time.time;
            instance.slide = dir;
        }

        void Awake()
        {
            instance = this;
            var mf = GetComponent<MeshFilter>();
            mesh = Instantiate(mf.sharedMesh);
            mesh.MarkDynamic();
            mf.sharedMesh = mesh;
            rest = mesh.vertices;
            now = (Vector3[])rest.Clone();
            // Los puntos de la mano están en el espacio de este objeto; la yema, en el del celular
            var phone = transform.parent != null && transform.parent.parent != null ? transform.parent.parent : transform;
            Vector3 tip = transform.InverseTransformPoint(phone.TransformPoint(Tip));
            var list = new System.Collections.Generic.List<int>();
            var w = new System.Collections.Generic.List<float>();
            for (int i = 0; i < rest.Length; i++)
            {
                float d = Vector3.Distance(rest[i], tip);
                if (d > Reach) continue;
                float k = 1f - d / Reach;
                list.Add(i); w.Add(k * k * (3f - 2f * k));
            }
            thumb = list.ToArray();
            weight = w.ToArray();
        }

        void LateUpdate()
        {
            if (thumb.Length == 0) return;
            float t = Time.time - tapAt;
            // Baja hasta la pantalla y vuelve, en un cuarto de segundo
            float press = t < 0f || t > 0.28f ? 0f : Mathf.Sin(t / 0.28f * Mathf.PI);
            float fear = Sobresalto.Angustia;
            if (press <= 0f && fear < 0.05f)
            {
                if (dirty) { mesh.vertices = rest; dirty = false; }
                return;
            }
            var cam = Camera.main;
            Vector3 toward = cam != null ? transform.InverseTransformDirection(-cam.transform.forward) : Vector3.back;
            Vector3 right = cam != null ? transform.InverseTransformDirection(cam.transform.right) : Vector3.right;
            Vector3 up = cam != null ? transform.InverseTransformDirection(cam.transform.up) : Vector3.up;
            // Sobre la pantalla, un poco hacia adentro, y desliza si fue una flecha
            Vector3 move = (-right * 0.011f - toward * 0.004f + (right * slide.x + up * slide.y) * 0.012f) * press;
            Vector3 shake = new Vector3(Mathf.PerlinNoise(Time.time * 9f, 1f) - 0.5f, Mathf.PerlinNoise(2f, Time.time * 9f) - 0.5f, 0f) * (0.004f * fear);
            for (int j = 0; j < thumb.Length; j++)
            {
                int i = thumb[j];
                now[i] = rest[i] + (move + right * shake.x + up * shake.y) * weight[j];
            }
            mesh.vertices = now;
            dirty = true;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            if (mesh != null) Destroy(mesh);
        }
    }
}
