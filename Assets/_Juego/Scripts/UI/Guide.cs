using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Para el que no sabe a dónde ir: un puntito claro que marca el camino hacia lo que hay que hacer, pasando por
    /// las puertas y la escalera. Aparece un rato con la tecla Q, o solo si uno está dando vueltas hace mucho.
    /// Se apaga junto con el cartel de "Qué hacer" en Opciones.
    /// </summary>
    public class Guide : MonoBehaviour
    {
        const float ShowSeconds = 7f, StuckSeconds = 30f, StuckEvery = 25f;

        /// <summary>A dónde hay que ir ahora (null = a ningún lado).</summary>
        static Func<Vector3> target;
        static Guide instance;

        PlayerController player;
        RectTransform canvasRect, dot, arrow;
        Image ring;
        CanvasGroup group;
        float until, nextAuto, nextRoute;
        Vector3 point;
        /// <summary>El punto que está marcando (para probar).</summary>
        public static Vector3 Point => instance != null ? instance.point : Vector3.zero;
        public static bool Visible => instance != null && Time.time < instance.until;

        public static void Set(Func<Vector3> where)
        {
            if (instance == null && where != null) Build();
            bool same = target != null && where != null;
            target = where;
            if (instance == null) return;
            if (!same) instance.nextAuto = Time.time + StuckSeconds;
            if (where == null) instance.until = 0f;
            instance.nextRoute = 0f;
        }

        /// <summary>Objetivo nuevo: el puntito vuelve a esperar antes de aparecer solo.</summary>
        public static void Restart()
        {
            if (instance == null) return;
            instance.until = 0f;
            instance.nextAuto = Time.time + StuckSeconds;
        }

        static void Build()
        {
            var canvas = UIKit.Canvas("UI_Guia", 110);
            instance = canvas.gameObject.AddComponent<Guide>();
            instance.canvasRect = (RectTransform)canvas.transform;
            instance.group = canvas.gameObject.AddComponent<CanvasGroup>();
            instance.group.blocksRaycasts = false;
            instance.group.alpha = 0f;
            instance.dot = UIKit.Rect("Punto", canvas.transform);
            instance.dot.sizeDelta = new Vector2(76, 76);
            // Sombra oscura atrás, para que se vea también sobre cosas blancas
            var shade = UIKit.Rect("Sombra", instance.dot);
            shade.sizeDelta = new Vector2(112, 112);
            var si = shade.gameObject.AddComponent<Image>();
            si.sprite = Draw((x, y) => Mathf.Clamp01((1f - Mathf.Sqrt(x * x + y * y)) * 3.5f));
            si.raycastTarget = false;
            si.color = new Color(0f, 0f, 0f, 0.75f);
            var ringRect = UIKit.Rect("Aro", instance.dot);
            UIKit.Stretch(ringRect);
            instance.ring = ringRect.gameObject.AddComponent<Image>();
            instance.ring.sprite = Circle(true);
            instance.ring.raycastTarget = false;
            var core = UIKit.Rect("Centro", instance.dot);
            core.sizeDelta = new Vector2(16, 16);
            var ci = core.gameObject.AddComponent<Image>();
            ci.sprite = Circle(false);
            ci.raycastTarget = false;
            ci.color = new Color(1f, 0.86f, 0.6f, 0.95f);
            // Flechita para cuando queda afuera de la pantalla
            instance.arrow = UIKit.Rect("Flecha", instance.dot);
            instance.arrow.sizeDelta = new Vector2(26, 26);
            var ai = instance.arrow.gameObject.AddComponent<Image>();
            ai.sprite = Arrow();
            ai.raycastTarget = false;
            ai.color = new Color(1f, 0.86f, 0.6f, 0.95f);
        }

        static Sprite Circle(bool ring) => Draw((x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return ring ? Mathf.Clamp01(1f - Mathf.Abs(r - 0.84f) / 0.07f) : Mathf.Clamp01((0.92f - r) / 0.08f);
        });

        static Sprite Arrow() => Draw((x, y) => Mathf.Clamp01((0.8f - y - Mathf.Abs(x) * 1.7f) / 0.1f) * Mathf.Clamp01((y + 0.5f + (0.8f - Mathf.Abs(x)) * 0.3f) / 0.1f));

        static Sprite Draw(Func<float, float, float> alpha)
        {
            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++) tex.SetPixel(x, y, new Color(1, 1, 1, alpha((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1)));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        void Update()
        {
            if (PauseMenu.IsPaused) { group.alpha = 0f; return; }
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            bool can = player != null && target != null && !player.InputLocked && ScreenFader.Instance.Alpha < 0.3f && GameSettings.ShowObjectives;
            if (!can) nextAuto = Mathf.Max(nextAuto, Time.time + 4f);
            else if (Inp.Down(Key.Q) && Inp.CursorOk) Show();
            else if (Time.time > nextAuto) Show();

            bool show = can && Time.time < until;
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.deltaTime * 2.5f);
            if (group.alpha <= 0f || target == null || player == null) return;

            if (Time.time > nextRoute)
            {
                nextRoute = Time.time + 0.4f;
                point = Next(target());
            }
            Place(player.playerCamera);
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            dot.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.1f, beat);
            ring.color = new Color(1f, 0.86f, 0.6f, Mathf.Lerp(0.6f, 1f, beat));
        }

        void Show()
        {
            until = Time.time + ShowSeconds;
            nextAuto = until + StuckEvery;
            nextRoute = 0f;
        }

        /// <summary>Lo próximo que hay que encarar: la puerta, la escalera, o la cosa misma si ya está a mano.</summary>
        Vector3 Next(Vector3 goal)
        {
            Vector3 feet = player.transform.position, floor = goal;
            if (player.IsLying) feet = player.CurrentBed.standPoint.position;
            floor.y = HouseMap.Floor(goal) * 3f;
            Vector3 flat = floor - feet;
            flat.y = 0f;
            if (Mathf.Abs(floor.y - feet.y) < 0.6f && flat.magnitude < 1.6f) return goal;
            var route = HouseMap.Route(feet, floor);
            for (int i = 0; i < route.Count - 1; i++)
            {
                Vector3 d = route[i] - feet;
                if (d.magnitude > 1.3f) return route[i] + Vector3.up * 1.15f;
            }
            return goal;
        }

        void Place(Camera cam)
        {
            Vector3 v = cam.WorldToViewportPoint(point);
            Vector2 size = canvasRect.rect.size, p = new Vector2(v.x - 0.5f, v.y - 0.5f);
            if (v.z < 0f) { p = -p; p.y = Mathf.Min(p.y, -0.1f); if (p.sqrMagnitude < 0.25f) p = p.normalized; }
            const float edge = 0.42f;
            bool outside = v.z < 0f || Mathf.Abs(p.x) > edge || Mathf.Abs(p.y) > edge;
            if (outside) p *= edge / Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y), 0.001f);
            dot.anchoredPosition = Vector2.Scale(p, size);
            arrow.gameObject.SetActive(outside);
            if (!outside) return;
            float a = Mathf.Atan2(p.y * size.y, p.x * size.x);
            arrow.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 54f;
            arrow.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90f);
        }

        void OnDestroy() { if (instance == this) { instance = null; target = null; } }
    }
}
