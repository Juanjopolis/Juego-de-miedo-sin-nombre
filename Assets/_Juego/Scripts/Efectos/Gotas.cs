using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Gotitas: el chorro del gato, el agua que se sacude, la media que chorrea.</summary>
    public static class Gotas
    {
        static Material mat;

        public static ParticleSystem Create(Vector3 pos, Vector3 direction, Color color, float rate, float speed, float spread, float size, float floorY)
        {
            var go = new GameObject("Gotas");
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(direction));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.8f, speed * 1.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.2f);
            main.startColor = color;
            main.gravityModifier = 1f;
            // Duran lo que tardan en llegar al piso
            float h = Mathf.Max(0.02f, pos.y - floorY), vy = -direction.normalized.y * speed;
            main.startLifetime = Mathf.Max(0.05f, (-vy + Mathf.Sqrt(vy * vy + 2f * 9.8f * h)) / 9.8f);
            main.maxParticles = 600;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = spread; shape.radius = 0.003f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (mat == null) mat = new Material(Shader.Find("Sprites/Default"));
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 1.6f; r.velocityScale = 0.02f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>Un salpicón.</summary>
        public static void Splash(Vector3 pos, Color color, int count, float speed, float floorY)
        {
            var ps = Create(pos, Vector3.up, color, 0f, speed, 75f, 0.008f, floorY);
            ps.Emit(count);
            Object.Destroy(ps.gameObject, 1.5f);
        }
    }
}
