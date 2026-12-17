using System.Collections;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Las piernas de Luis vistas desde sus ojos, sólo para la escena del pis: pijama, medias que se van mojando,
    /// y los pies descalzos cuando se las saca.
    /// </summary>
    public class PiesLuis : MonoBehaviour
    {
        public Transform[] legs = new Transform[2], shins = new Transform[2];
        public Renderer[] socks = new Renderer[2], bare = new Renderer[2];
        [Tooltip("La media suelta: la que cuelga de la mano y queda tirada.")]
        public Mesh looseSock;
        public Transform socksOnFloor;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly Color Dry = new Color(0.85f, 0.85f, 0.85f), Dirty = new Color(0.52f, 0.44f, 0.16f);
        float wet;
        readonly float[] lift = new float[2];

        public void Show(Vector3 feet, float yaw)
        {
            transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            gameObject.SetActive(true);
            for (int i = 0; i < 2; i++) { socks[i].enabled = true; bare[i].enabled = false; lift[i] = 0f; }
            SetWet(0f);
            Pose();
        }

        public void Hide() => gameObject.SetActive(false);

        public void SetWet(float k)
        {
            wet = k;
            foreach (var s in socks) Paint(s);
        }

        void Paint(Renderer r)
        {
            var b = new MaterialPropertyBlock();
            b.SetColor(BaseColor, Color.Lerp(Dry, Dirty, wet));
            b.SetFloat(Smoothness, Mathf.Lerp(0.05f, 0.62f, wet));
            r.SetPropertyBlock(b);
        }

        /// <summary>Se mueven los deditos, levanta un pie del charco.</summary>
        public IEnumerator Lift(int i, float to, float seconds)
        {
            float from = lift[i];
            for (float t = 0f; t < seconds; t += Time.deltaTime) { lift[i] = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)); yield return null; }
            lift[i] = to;
        }

        void Update() => Pose();

        void Pose()
        {
            for (int i = 0; i < 2; i++)
            {
                legs[i].localRotation = Quaternion.Euler(-14f - lift[i] * 62f, 0f, 0f);
                shins[i].localRotation = Quaternion.Euler(14f + lift[i] * 74f, 0f, 0f);
            }
        }

        /// <summary>Levanta el pie, tira de la media hasta sacarla, la mira con asco y la revolea al piso.</summary>
        public IEnumerator TakeOff(int i, Transform cam, Transform landing)
        {
            yield return Lift(i, 1f, 0.45f);
            var go = new GameObject("Media_En_Mano");
            go.AddComponent<MeshFilter>().sharedMesh = looseSock;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = socks[i].sharedMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Paint(r);
            var t = go.transform;
            Transform foot = socks[i].transform;
            t.SetPositionAndRotation(foot.TransformPoint(new Vector3(0f, -0.4f, 0.03f)), foot.rotation);
            GameAudio.Play2D(SynthSounds.Get("media_mojada"), SoundCategory.Efectos, 0.9f);
            bare[i].enabled = true;
            socks[i].enabled = false;
            // Sale despacito, pegada
            Vector3 p0 = t.position; Quaternion q0 = t.rotation;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.75f)
            {
                float e = k * k * (3f - 2f * k);
                t.position = Vector3.Lerp(p0, cam.TransformPoint(new Vector3(0.05f, -0.13f, 0.42f)), e);
                t.rotation = Quaternion.Slerp(q0, Quaternion.Euler(78f, cam.eulerAngles.y + 20f, 0f), e);
                float stretch = 1f + 0.35f * Mathf.Sin(Mathf.Min(1f, k * 1.6f) * Mathf.PI);
                t.localScale = new Vector3(1f / Mathf.Sqrt(stretch), 1f / Mathf.Sqrt(stretch), stretch);
                yield return null;
            }
            t.localScale = Vector3.one;
            var drip = Gotas.Create(t.position + Vector3.down * 0.12f, Vector3.down, new Color(0.75f, 0.65f, 0.2f, 0.7f), 14f, 0.1f, 4f, 0.005f, landing.position.y);
            drip.Play();
            StartCoroutine(Lift(i, 0f, 0.4f));
            for (float k = 0f; k < 0.6f; k += Time.deltaTime)
            {
                t.rotation = Quaternion.Euler(78f + Mathf.Sin(k * 11f) * 7f, cam.eulerAngles.y + 20f, 0f);
                yield return null;
            }
            Destroy(drip.gameObject, 0.6f);
            drip.Stop();
            p0 = t.position; q0 = t.rotation;
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.45f)
            {
                t.position = Vector3.Lerp(p0, landing.position, k) + Vector3.up * (0.25f * Mathf.Sin(k * Mathf.PI));
                t.rotation = Quaternion.Slerp(q0, landing.rotation, k) * Quaternion.Euler(0f, 0f, 360f * k);
                yield return null;
            }
            GameAudio.PlayAt(SynthSounds.Get("media_mojada"), landing.position, SoundCategory.Efectos, 0.6f, 1.2f, 0.85f);
            landing.gameObject.SetActive(true);
            Destroy(go);
        }
    }
}
