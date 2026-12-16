using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>La vela que lleva mamá cuando está cortada la luz: un tubito, la llama y una luz cálida que tiembla.</summary>
    public class Candle : MonoBehaviour
    {
        Light flame;
        Transform fire;
        float seed;

        public static Candle Give(Transform who, Vector3 localPosition)
        {
            var go = new GameObject("Vela");
            go.transform.SetParent(who, false);
            go.transform.localPosition = localPosition;
            return go.AddComponent<Candle>();
        }

        void Awake()
        {
            seed = Random.value * 50f;
            Part(PrimitiveType.Cylinder, new Vector3(0, 0, 0), new Vector3(0.024f, 0.06f, 0.024f), new Color(0.9f, 0.86f, 0.74f));
            Part(PrimitiveType.Cylinder, new Vector3(0, -0.062f, 0), new Vector3(0.09f, 0.004f, 0.09f), new Color(0.7f, 0.7f, 0.68f));
            fire = Part(PrimitiveType.Sphere, new Vector3(0, 0.08f, 0), new Vector3(0.012f, 0.034f, 0.012f), new Color(3f, 2.2f, 0.9f));
            flame = new GameObject("Luz_Vela").AddComponent<Light>();
            flame.transform.SetParent(transform, false);
            flame.transform.localPosition = new Vector3(0, 0.16f, 0.06f);
            flame.type = LightType.Point;
            flame.color = new Color(1f, 0.6f, 0.28f);
            flame.range = 5f;
            flame.shadows = LightShadows.Soft;
            flame.shadowNearPlane = 0.1f;
        }

        Transform Part(PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var like = GetComponentInParent<Npc>().GetComponentInChildren<Renderer>(true).sharedMaterial;
            r.material = new Material(like) { color = color, mainTexture = null };
            return go.transform;
        }

        void Update()
        {
            float n = Mathf.PerlinNoise(seed, Time.time * 4f);
            flame.intensity = 0.75f + n * 0.5f;
            fire.localScale = new Vector3(0.012f, 0.028f + n * 0.012f, 0.012f);
        }
    }
}
