using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Que el celular y lo que Luis lleva en la mano no atraviesen paredes ni puertas.
    /// Está en un objeto pegado a los ojos: al achicarlo, todo se acerca a la cara en la misma proporción,
    /// así que en pantalla se ve igual, pero no llega a tocar la pared.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class HandsClear : MonoBehaviour
    {
        const float Reach = 0.62f, Min = 0.3f;
        static readonly RaycastHit[] hits = new RaycastHit[12];
        float k = 1f;

        void LateUpdate()
        {
            var eye = transform.parent;
            float free = Reach;
            int n = Physics.SphereCastNonAlloc(eye.position, 0.1f, eye.forward, hits, Reach, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                // Las zonas invisibles no cuentan, pero una hoja de puerta moviéndose sí
                if (c.isTrigger && c.GetComponentInParent<Door>() == null) continue;
                if (c is CharacterController || c.transform.IsChildOf(eye.root)) continue;
                free = Mathf.Min(free, hits[i].distance);
            }
            float want = Mathf.Clamp(free / Reach, Min, 1f);
            // Se acerca rápido (para no atravesar) y vuelve de a poco
            k = want < k ? want : Mathf.MoveTowards(k, want, Time.deltaTime * 2f);
            transform.localScale = Vector3.one * k;
        }
    }
}
