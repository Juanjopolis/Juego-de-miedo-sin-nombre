using System.Collections.Generic;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Mapa de puntos por donde se puede caminar en la casa, pasando por las puertas y la escalera.
    /// Lo usan los personajes (para no atravesar paredes) y el robot de prueba.
    /// </summary>
    public static class HouseMap
    {
        public static readonly Vector3[] Nodes =
        {
            new Vector3(2.5f, 0, 2.6f),   // 0 cocina
            new Vector3(1.6f, 0, 4.4f),   // 1 cocina, frente a la puerta al living
            new Vector3(1.6f, 0, 5.7f),   // 2 living, frente a la puerta a la cocina
            new Vector3(4.3f, 0, 4.15f),  // 3 cocina, frente a la puerta al comedor
            new Vector3(5.7f, 0, 4.15f),  // 4 comedor, puerta a la cocina
            new Vector3(6.2f, 0, 1.0f),   // 5 comedor oeste
            new Vector3(6.75f, 0, 1.0f),  // 6 al lado de la silla de Luis
            new Vector3(8.8f, 0, 4.4f),   // 7 comedor, frente a la abertura al living
            new Vector3(8.8f, 0, 5.7f),   // 8 living, abertura al comedor
            new Vector3(4.2f, 0, 6.4f),   // 9 living, atrás del sillón
            new Vector3(2.1f, 0, 8.0f),   // 10 living, frente a la tele
            new Vector3(8.8f, 0, 7.5f),   // 11 living este
            new Vector3(6.6f, 0, 9.9f),   // 12 pie de la escalera
            new Vector3(7.5f, 0, 10.1f),  // 13 puerta de calle
            new Vector3(6.6f, 1.5f, 7.2f),// 14 mitad de la escalera
            new Vector3(6.6f, 3, 4.75f),  // 15 pasillo, arriba de la escalera
            new Vector3(4.6f, 3, 4.75f),  // 16 pasillo, baño
            new Vector3(2.8f, 3, 4.75f),  // 17 pasillo, pieza de Luis
            new Vector3(1.0f, 3, 4.75f),  // 18 pasillo oeste
            new Vector3(9.4f, 3, 4.75f),  // 19 pasillo, pieza de mamá
            new Vector3(2.8f, 3, 3.3f),   // 20 pieza de Luis, adentro de la puerta
            new Vector3(1.8f, 3, 2.4f),   // 21 pieza de Luis, centro
            new Vector3(9.3f, 3, 3.4f),   // 22 pieza de mamá, adentro de la puerta
            new Vector3(6.6f, 0, 9.05f),  // 23 primer escalón
            new Vector3(6.6f, 3, 5.35f),  // 24 último escalón
            new Vector3(8.6f, 3, 2.5f),   // 25 pieza de mamá, frente a su baño
            new Vector3(8.8f, 3, 1.15f),  // 26 baño de mamá
            new Vector3(3.4f, 0, 1.05f),  // 27 cocina, bacha
            new Vector3(4.2f, 0, 9.9f),   // 28 living norte
            new Vector3(4.6f, 3, 3.3f),   // 29 baño, adentro de la puerta
        };

        static readonly int[,] Edges =
        {
            {0,1},{1,2},{0,3},{3,4},{4,5},{5,6},{4,7},{7,8},{2,9},{2,10},{8,11},{9,28},{28,12},{11,12},
            {12,13},{11,13},{12,23},{23,14},{14,24},{24,15},{15,16},{16,17},{17,18},{15,19},{17,20},{20,21},{19,22},{22,25},{25,26},{0,27},{16,29}
        };

        public static int Floor(Vector3 p) => p.y > 1.8f ? 1 : 0;
        static bool Stair(int i) => i == 14;

        /// <summary>¿Hay una pared (o mueble) entre dos puntos? Las personas no cuentan.</summary>
        static bool Blocked(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            foreach (var h in Physics.RaycastAll(a, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!(h.collider is CharacterController) && h.collider.GetComponentInParent<Npc>() == null) return true;
            return false;
        }

        public static int Nearest(Vector3 p)
        {
            bool onStairs = p.x > 6f && p.x < 7.2f && p.z > 5.4f && p.z < 9f && p.y > 0.2f && p.y < 2.8f;
            int best = 0; float bestD = 999f;
            for (int i = 0; i < Nodes.Length; i++)
            {
                if (onStairs ? !(i == 14 || i == 23 || i == 24) : Stair(i) || Floor(Nodes[i]) != Floor(p)) continue;
                float d = Vector3.Distance(Nodes[i], p);
                if (!onStairs && Blocked(p + Vector3.up, Nodes[i] + Vector3.up)) d += 20f; // pared en el medio
                if (d < bestD) { best = i; bestD = d; }
            }
            return best;
        }

        public static List<int> Path(int from, int to)
        {
            int n = Nodes.Length;
            var dist = new float[n]; var prev = new int[n]; var done = new bool[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            dist[from] = 0;
            for (int k = 0; k < n; k++)
            {
                int u = -1;
                for (int i = 0; i < n; i++) if (!done[i] && (u < 0 || dist[i] < dist[u])) u = i;
                if (u < 0 || dist[u] == float.MaxValue) break;
                done[u] = true;
                for (int e = 0; e < Edges.GetLength(0); e++)
                {
                    int a = Edges[e, 0], b = Edges[e, 1];
                    int v = a == u ? b : b == u ? a : -1;
                    if (v < 0) continue;
                    float nd = dist[u] + Vector3.Distance(Nodes[u], Nodes[v]);
                    if (nd < dist[v]) { dist[v] = nd; prev[v] = u; }
                }
            }
            var path = new List<int>();
            for (int v = to; v >= 0; v = prev[v]) path.Insert(0, v);
            return path;
        }

        /// <summary>Puntos para ir de un lugar a otro caminando como una persona.</summary>
        public static List<Vector3> Route(Vector3 from, Vector3 to)
        {
            var pts = new List<Vector3>();
            bool same = Mathf.Abs(from.y - to.y) < 0.6f;
            if (same && Clear(from, to)) { pts.Add(to); return pts; }
            foreach (int i in Path(Nearest(from), Nearest(to))) pts.Add(Nodes[i]);
            pts.Add(to);
            // Sacar los puntos de más del principio y del final, para que no dé vueltas raras
            while (pts.Count > 1 && Mathf.Abs(from.y - pts[1].y) < 0.1f && Clear(from, pts[1])) pts.RemoveAt(0);
            while (pts.Count > 2 && Mathf.Abs(pts[pts.Count - 3].y - to.y) < 0.1f && Clear(pts[pts.Count - 3], to)) pts.RemoveAt(pts.Count - 2);
            return pts;
        }

        /// <summary>¿Se puede ir derecho, con el ancho de una persona?</summary>
        static bool Clear(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; d.y = 0;
            if (d.magnitude < 0.05f) return true;
            foreach (var h in Physics.CapsuleCastAll(a + Vector3.up * 0.45f, a + Vector3.up * 1.4f, 0.2f, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!(h.collider is CharacterController) && h.collider.GetComponentInParent<Npc>() == null) return false;
            return true;
        }
    }
}
