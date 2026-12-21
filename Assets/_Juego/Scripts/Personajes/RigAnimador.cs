using System.Collections.Generic;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Mueve los huesos de un personaje armado por ConstructorPersonajes: camina, respira, lava los platos, habla, se sienta.
    /// Todo a mano (sin clips): cada hueso se gira desde su pose de reposo, que es la pose del modelo.
    /// </summary>
    public class RigAnimador : MonoBehaviour
    {
        public enum Tipo { Humana, Gato }
        public enum Pose { Quieta, Lavar, Hablar, Sentado, Pis, Dormida }

        public Tipo tipo;
        public Pose pose = Pose.Quieta;
        [Tooltip("Pasos por segundo al caminar (se completa con la velocidad del Npc).")]
        public float cadencia = 1.0f;

        readonly Dictionary<string, Transform> hueso = new();
        readonly Dictionary<string, Quaternion> reposo = new();
        readonly Dictionary<string, Vector3> posReposo = new();
        Npc npc;
        float fase, quieto, tiempo;
        Vector3 ultimaPos;
        float velocidad;
        bool listo;

        void Awake() { Preparar(); }

        void Preparar()
        {
            if (listo) return;
            listo = true;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                hueso[t.name] = t; reposo[t.name] = t.localRotation; posReposo[t.name] = t.localPosition;
            }
            npc = GetComponentInParent<Npc>();
            ultimaPos = transform.position;
            if (tipo == Tipo.Humana) BajarBrazos();
        }

        /// <summary>El modelo viene con los brazos abiertos (pose de armado): los deja colgando, apenas separados.</summary>
        void BajarBrazos()
        {
            foreach (var lado in new[] { "L", "R" })
            {
                if (!hueso.TryGetValue("UpperArm" + lado, out var up) || !hueso.TryGetValue("LowerArm" + lado, out var lo)) continue;
                // Todo en el espacio del personaje (no del mundo): si ya está girado o movido da lo mismo
                Vector3 hoy = transform.InverseTransformDirection(lo.position - up.position).normalized;
                float side = Mathf.Sign(hoy.x + 1e-5f);
                Vector3 meta = new Vector3(side * 0.36f, -1f, 0.04f).normalized;
                var d = Quaternion.FromToRotation(hoy, meta);
                reposo["UpperArm" + lado] = d * reposo["UpperArm" + lado];
                // el codo apenas doblado
                reposo["LowerArm" + lado] = Quaternion.Euler(-6f, 0, 0) * reposo["LowerArm" + lado];
            }
        }

        void R(string n, Quaternion delta) { if (hueso.TryGetValue(n, out var t)) t.localRotation = delta * reposo[n]; }
        void Rx(string n, float x, float y = 0, float z = 0) => R(n, Quaternion.Euler(x, y, z));
        void P(string n, Vector3 delta) { if (hueso.TryGetValue(n, out var t)) t.localPosition = posReposo[n] + delta; }

        void Update()
        {
            Preparar();
            float dt = Time.deltaTime;
            Vector3 d = transform.position - ultimaPos; d.y = 0;
            ultimaPos = transform.position;
            float v = dt > 0 ? d.magnitude / dt : 0f;
            velocidad = Mathf.Lerp(velocidad, v, 1f - Mathf.Exp(-12f * dt));
            bool camina = (npc != null && npc.IsWalking) || velocidad > 0.15f;
            quieto = Mathf.MoveTowards(quieto, camina ? 0f : 1f, dt * 4f);
            float paso = Mathf.Clamp(velocidad, 0.4f, 2.5f);
            fase += dt * paso * 5.4f * cadencia * (tipo == Tipo.Gato ? 1.2f : 1f);
            tiempo += dt;
            Evaluar(fase, tiempo, 1f - quieto);
        }

        /// <summary>Pone el cuerpo como estaría en esa fase del paso. caminar: 0 quieto, 1 caminando.</summary>
        public void Evaluar(float f, float t, float caminar)
        {
            Preparar();
            if (tipo == Tipo.Humana) Humana(f, t, caminar); else Gato(f, t, caminar);
        }

        // ------------------------------------------------------------------ humana
        void Humana(float f, float t, float k)
        {
            float s = Mathf.Sin(f), c = Mathf.Cos(f);
            float resp = Mathf.Sin(t * 1.6f);
            bool lavar = pose == Pose.Lavar, hablar = pose == Pose.Hablar, sentada = pose == Pose.Sentado;
            // Piernas: el muslo va hacia adelante/atrás y la rodilla se dobla cuando la pierna se levanta
            float muslo = 26f * k, rod = 38f * k;
            Rx("UpperLegL", -s * muslo); Rx("UpperLegR", s * muslo);
            Rx("LowerLegL", Mathf.Max(0, c) * rod * (s > 0 ? 0.4f : 1f) + (s < 0 ? 0f : 0f)); Rx("LowerLegR", Mathf.Max(0, -c) * rod * (s < 0 ? 0.4f : 1f));
            Rx("FootL", -Mathf.Max(0, c) * 8f * k); Rx("FootR", -Mathf.Max(0, -c) * 8f * k);
            if (sentada) { Rx("UpperLegL", -85f); Rx("UpperLegR", -85f); Rx("LowerLegL", 85f); Rx("LowerLegR", 85f); }
            // Cadera: sube y baja, y se mueve de costado
            P("Hips", new Vector3(Mathf.Sin(f) * 0.012f * k, -Mathf.Abs(Mathf.Cos(f)) * 0.02f * k + resp * 0.002f, 0));
            Rx("Hips", 0, s * 4f * k, s * 2f * k);
            Rx("Spine", resp * 0.6f + 2f * k, -s * 3f * k);
            Rx("Chest", resp * 0.8f, -s * 3f * k);
            // Brazos: contrario a las piernas, o ocupados
            float br = 22f * k;
            if (lavar)
            {
                float fr = Mathf.Sin(t * 5.2f);
                Rx("UpperArmL", -32f + fr * 3f); Rx("UpperArmR", -34f - fr * 3f);
                Rx("LowerArmL", -78f + fr * 6f); Rx("LowerArmR", -82f - fr * 6f);
                Rx("Spine", 10f + resp * 0.6f); Rx("Head", 14f);
            }
            else if (hablar)
            {
                float g = Mathf.Sin(t * 2.3f) * 0.5f + Mathf.Sin(t * 3.7f + 1f) * 0.5f;
                Rx("UpperArmL", -14f + g * 8f); Rx("UpperArmR", -30f - g * 10f);
                Rx("LowerArmL", -30f - g * 12f); Rx("LowerArmR", -75f + g * 10f);
                Rx("Head", Mathf.Sin(t * 1.9f) * 3f, Mathf.Sin(t * 0.8f) * 6f);
            }
            else
            {
                Rx("UpperArmL", s * br); Rx("UpperArmR", -s * br);
                Rx("LowerArmL", -8f - Mathf.Max(0, -s) * 14f * k); Rx("LowerArmR", -8f - Mathf.Max(0, s) * 14f * k);
                Rx("Head", -resp * 0.4f, -s * 2.5f * k);
            }
            if (pose == Pose.Dormida) { Rx("Head", 6f, 0, 8f); }
            Rx("ClavicleL", 0, 0, resp * 0.5f); Rx("ClavicleR", 0, 0, -resp * 0.5f);
        }

        // ------------------------------------------------------------------ gato
        void Gato(float f, float t, float k)
        {
            float resp = Mathf.Sin(t * 2.2f);
            bool sentado = pose == Pose.Sentado, pis = pose == Pose.Pis, dormido = pose == Pose.Dormida;
            // Patas en diagonal: delantera izquierda con trasera derecha
            float a = f, b = f + Mathf.PI;
            void Pata(string del, string traseraSuf, float ph, bool delantera)
            {
                float s = Mathf.Sin(ph), c = Mathf.Cos(ph);
                float up = Mathf.Max(0, c);                 // levantada mientras va hacia adelante
                if (delantera)
                {
                    Rx("FrontUpper" + del, -s * 28f * k);
                    Rx("FrontLower" + del, up * 42f * k);
                    Rx("FrontPaw" + del, -up * 18f * k);
                }
                else
                {
                    Rx("HindUpper" + del, -s * 26f * k);
                    Rx("HindLower" + del, up * 46f * k);
                    Rx("HindPaw" + del, -up * 20f * k);
                }
            }
            Pata("L", "", a, true); Pata("R", "", b, true);
            Pata("R", "", a + 0.5f, false); Pata("L", "", b + 0.5f, false);
            float bob = Mathf.Abs(Mathf.Sin(f)) * 0.008f * k;
            P("Hips", new Vector3(0, bob + resp * 0.002f, 0));
            Rx("Hips", -Mathf.Sin(f * 2f) * 1.5f * k, Mathf.Sin(f) * 3f * k);
            Rx("Spine", resp * 0.8f, -Mathf.Sin(f) * 4f * k);
            Rx("Neck", 6f * k - resp * 0.5f, Mathf.Sin(f) * 3f * k);
            Rx("Head", -4f * k, Mathf.Sin(t * 0.7f) * 8f * (1f - k) - Mathf.Sin(f) * 2f * k);
            // La cola: levantada, mece la punta
            float cola = Mathf.Sin(t * 1.4f) * 14f + Mathf.Sin(f) * 8f * k;
            Rx("Tail1", -6f, cola * 0.4f); Rx("Tail2", -4f, cola * 0.8f); Rx("Tail3", 0f, cola * 1.2f);
            if (sentado)
            {
                Rx("Hips", -55f); P("Hips", new Vector3(0, -0.09f, -0.04f));
                Rx("Spine", 40f); Rx("Neck", -20f); Rx("Head", -10f);
                Rx("HindUpperL", 100f); Rx("HindUpperR", 100f); Rx("HindLowerL", -110f); Rx("HindLowerR", -110f);
                Rx("HindPawL", 20f); Rx("HindPawR", 20f);
                Rx("FrontUpperL", 4f); Rx("FrontUpperR", 4f);
            }
            if (pis)
            {
                P("Hips", new Vector3(0, -0.11f, 0)); Rx("Hips", 6f); Rx("Spine", 6f);
                Rx("HindUpperL", 62f); Rx("HindUpperR", 62f); Rx("HindLowerL", -88f); Rx("HindLowerR", -88f); Rx("HindPawL", 30f); Rx("HindPawR", 30f);
                Rx("Tail1", -30f);
            }
            if (dormido)
            {
                P("Hips", new Vector3(0, -0.14f, 0)); Rx("Spine", 4f); Rx("Neck", 28f); Rx("Head", 20f);
                foreach (var n in new[] { "FrontUpperL", "FrontUpperR", "HindUpperL", "HindUpperR" }) Rx(n, 70f);
                foreach (var n in new[] { "FrontLowerL", "FrontLowerR", "HindLowerL", "HindLowerR" }) Rx(n, -105f);
                Rx("Tail1", 20f, 30f); Rx("Tail2", 10f, 40f);
            }
        }
    }
}
