using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Jugador robot para probar la demo entera sin nadie en el teclado.
    /// Se activa abriendo el juego con "-robot bueno|alt|malo" (opcional "-abu no", "-rapido 3").
    /// Lee el cartel de "Qué hacer", camina de verdad por la casa (con choques y todo),
    /// apunta con el puntito y aprieta E como una persona. Anota todo en el log con "[Robot]".
    /// Si se traba o no puede usar algo, lo anota y sigue, para ver todos los problemas de una pasada.
    /// </summary>
    public class RobotPlayer : MonoBehaviour
    {
        string ending = "malo";
        bool abuPlay = true;
        float speed = 3f;
        int problems;

        CasaRefs R;
        PlayerController P => R.player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-robot");
            if (i < 0) return;
            var go = new GameObject("Robot");
            DontDestroyOnLoad(go);
            var r = go.AddComponent<RobotPlayer>();
            if (i + 1 < args.Length && !args[i + 1].StartsWith("-")) r.ending = args[i + 1];
            int a = Array.IndexOf(args, "-abu");
            if (a >= 0 && a + 1 < args.Length) r.abuPlay = args[a + 1] != "no";
            int s = Array.IndexOf(args, "-rapido");
            if (s >= 0 && s + 1 < args.Length) float.TryParse(args[s + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r.speed);
            Inp.Robot = true;
            Application.targetFrameRate = 60;
            Application.logMessageReceived += (msg, st, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error) { r.problems++; Debug.Log("[Robot] ERROR DEL JUEGO: " + msg + "\n" + st); }
            };
        }

        bool inHouse, finished;

        void Update()
        {
            // Termina cuando vuelve al menú, aunque estuviera a mitad de camino hacia algo
            if (finished) return;
            if (R != null) inHouse = true;
            if (!inHouse || SceneManager.GetActiveScene().name != "MenuPrincipal") return;
            finished = true;
            StopAllCoroutines();
            Log($"FIN. Volvió al menú. Problemas anotados: {problems}.");
            Application.Quit();
        }

        void Log(string s) => Debug.Log($"[Robot] {(int)(Time.time / 60f):00}:{(int)(Time.time % 60f):00} {s}");
        void Problem(string s) { problems++; Log("PROBLEMA: " + s); }

        void Start()
        {
            StartCoroutine(Main());
            var args = Environment.GetCommandLineArgs();
            int f = Array.IndexOf(args, "-fotos");
            if (f >= 0 && f + 1 < args.Length) StartCoroutine(Photos(args[f + 1]));
        }

        /// <summary>Con "-fotos carpeta": cada tanto guarda lo que está viendo Luis, para revisar cómo se ve el juego de verdad.</summary>
        IEnumerator Photos(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            int n = 0;
            while (true)
            {
                yield return new WaitForSeconds(6f);
                var cam = Camera.main;
                if (cam == null || R == null) continue;
                foreach (var mirror in FindObjectsByType<MirrorView>()) mirror.RenderNow();
                var rt = RenderTexture.GetTemporary(960, 540, 24, RenderTextureFormat.ARGB32);
                var before = cam.targetTexture;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = before;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
                string name = $"{n++:000}_{GameState.Current.Checkpoint}";
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
                Destroy(tex);
            }
        }

        IEnumerator Main()
        {
            Log($"Arranca. Final buscado: {ending}. Audio de Abu: {(abuPlay ? "sí" : "no")}. Velocidad x{speed}.");
            yield return new WaitForSecondsRealtime(2f);
            GameState.Current = GameState.NewGame();
            GameState.CurrentSlot = -1;
            SceneManager.LoadScene("Casa");
            while ((R = FindAnyObjectByType<CasaRefs>()) == null) yield return null;
            Time.timeScale = speed;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-manana") >= 0)
            {
                yield return new WaitForSeconds(3f);
                FindAnyObjectByType<NightDirector>().JumpToMorning();
                // Pararse frente al espejo para la foto, antes de bajar
                while (Objective.Current != "Bajá a la cocina.") yield return null;
                if (P.IsLying) P.GetUp();
                P.Teleport(new Vector3(2.1f, 3f, 0.75f), 90f);
                P.LookAtPoint(GameObject.Find("Vidrio").transform.position);
                yield return new WaitForSeconds(7f);
            }
            Subtitles.Shown += (who, line, think) => Log((think ? "   (piensa) " : "   ") + who + ": " + line);

            string last = null;
            float since = 0f;
            Checkpoint lastCp = (Checkpoint)(-1);
            bool warned = false;
            while (true)
            {
                if (R == null) { yield return null; continue; }
                if (GameState.Current != null && GameState.Current.Checkpoint != lastCp)
                {
                    lastCp = GameState.Current.Checkpoint;
                    Log("===== " + GameState.CheckpointLabel(lastCp) + " =====");
                }
                string obj = Objective.Current;
                string key = obj.Split('\n')[0];
                if (key != last)
                {
                    last = key; since = Time.time; warned = false;
                    if (obj.Length > 0) Log("Qué hacer: " + obj.Replace("\n", " | "));
                }
                if (obj.Length > 0 && !warned && Time.time - since > 150f)
                {
                    warned = true;
                    Problem($"hace 150 s que el cartel dice lo mismo: {key}. Luis en {P.transform.position}, acostado: {P.IsLying}");
                }
                if (Time.time - since > 400f)
                {
                    Problem("trabado del todo, corto la prueba.");
                    Application.Quit();
                    yield break;
                }
                if (obj.Length == 0 || P.InputLocked) { yield return null; continue; }

                yield return Act(obj);
                // Esperar a que cambie el cartel (o reintentar)
                float t = 0f;
                while (Objective.Current.Split('\n')[0] == key && t < 10f && !key.StartsWith("Los rituales")) { t += Time.deltaTime; yield return null; }
            }
        }

        // ------------------------------------------------------------------
        // Qué hacer con cada cartel
        // ------------------------------------------------------------------

        IEnumerator Act(string obj)
        {
            bool S(string start) => obj.StartsWith(start);
            var ph = R.phone;

            if (S("Los rituales")) yield return Rituals();
            else if (S("Llevá el plato a la bacha")) yield return GoTo(new Vector3(2.5f, 0, 2.6f));
            else if (S("Llevá el plato")) yield return Use(R.plateHook);
            else if (S("Andá a la cocina") || S("Bajá a la cocina a buscar") || obj == "Bajá a la cocina.") yield return GoTo(new Vector3(2.5f, 0, 2.6f));
            else if (S("Andá a tu pieza")) yield return GoTo(new Vector3(1.9f, 3, 2.6f));
            else if (S("Sacá el celular")) { if (!ph.IsRaised) yield return PressKey(UnityEngine.InputSystem.Key.Tab); }
            else if (S("Abrí el chat de Abu"))
            {
                if (!ph.IsRaised) yield return PressKey(UnityEngine.InputSystem.Key.Tab);
                yield return PressKey(UnityEngine.InputSystem.Key.Digit2);
                yield return new WaitForSeconds(1.5f);
                yield return PressKey(abuPlay ? UnityEngine.InputSystem.Key.Digit1 : UnityEngine.InputSystem.Key.Digit2);
            }
            else if (S("Mirá videos"))
            {
                if (!ph.IsRaised) yield return PressKey(UnityEngine.InputSystem.Key.Tab);
                yield return PressKey(UnityEngine.InputSystem.Key.Digit3);
            }
            else if (S("Levantate (E), cerrá la puerta") || S("Cerrá la puerta de tu pieza")) { if (P.IsLying) yield return GetUp(); yield return BedDown(true); }
            else if (S("Mirá hacia la ventana"))
            {
                var fig = R.windowHangingFigure.transform.position + Vector3.up * 0.6f;
                for (float t = 0; t < 2f; t += Time.deltaTime) { P.LookAtPoint(fig); yield return null; }
            }
            else if (S("Mantené apretado Espacio"))
            {
                Inp.Hold(UnityEngine.InputSystem.Key.Space, true);
                yield return new WaitForSeconds(1.8f);
                Inp.Hold(UnityEngine.InputSystem.Key.Space, false);
            }
            else if (S("Bajá a la puerta de entrada")) yield return Use(R.frontDoorHook);
            else if (S("Andá a ver a mamá"))
            {
                yield return GoTo(new Vector3(9.4f, 3, 4.7f));
                yield return GoTo(new Vector3(9.4f, 3, 3.3f));
                var mom = R.momBedPoint.position;
                for (float t = 0; t < 2.5f; t += Time.deltaTime) { P.LookAtPoint(mom); yield return null; }
                yield return BedDown(false);
            }
            else if (S("Bajá al living y apagá la tele")) yield return Use(R.tvHook);
            else if (S("Volvé a tu cama") || S("Volvé a tu pieza y acostate") || obj == "Acostate.") yield return BedDown(false);
            else if (S("Servite agua")) yield return Use(R.sinkHook);
            else if (S("Abrí la cortina"))
            {
                if (R.curtain.isClosed) yield return Use(R.curtain);
                var glass = R.luisWindow.transform.position;
                for (float t = 0; t < 2f; t += Time.deltaTime) { P.LookAtPoint(glass); yield return null; }
            }
            else if (S("Abrile la ventana")) yield return Use(R.luisWindow);
            else if (S("Cerrá la cortina y acostate")) yield return BedDown(false);
            else if (S("Bajá a la cocina y agarrá un bowl")) yield return Use(R.bowlShelfHook);
            else if (S("Levantá el bowl")) yield return Use(R.bowl);
            else if (S("Llevá el bowl")) yield return Use(R.leakSpot);
            else if (S("Andá a la pieza de mamá")) { yield return GoTo(new Vector3(9.4f, 3, 4.7f)); yield return GoTo(new Vector3(9.4f, 3, 3.3f)); }
            else if (S("Salí al pasillo")) yield return GoTo(new Vector3(2.8f, 3, 4.7f));
            else if (S("Seguí por el pasillo")) yield return GoTo(new Vector3(8.6f, 3, 4.7f));
            else if (S("Elegí"))
            {
                if (ending == "bueno") yield return Use(R.momDoorKnock);
                else yield return BedDown(true);
            }
            else if (S("Quedate acostado")) yield return null;
            else if (S("Mamá se fue al comedor"))
            {
                yield return GoTo(new Vector3(5.7f, 0, 4.15f));
                P.LookAtPoint(R.mariana.transform.position + Vector3.up * 1.3f);
            }
            else if (S("Acercate al celular de mamá"))
            {
                yield return GoTo(new Vector3(8.8f, 0, 4.5f));
                yield return WalkStraight(new Vector3(8.8f, 0, 3.0f), 0.2f, 4f, false);
            }
            else { Problem("no sé qué hacer con el cartel: " + obj); yield return new WaitForSeconds(5f); }
        }

        IEnumerator Rituals()
        {
            if (!R.mirrorSpot.IsFilled)
            {
                if (R.carry.Held != R.towel) yield return Use(R.towel);
                yield return Use(R.mirrorSpot);
            }
            if (!R.chairSpot.IsFilled)
            {
                if (R.carry.Held != R.clothes) yield return Use(R.clothes);
                yield return Use(R.chairSpot);
            }
            if (!R.curtain.isClosed) yield return Use(R.curtain);
            if (R.luisRoomSwitch.isOn) yield return Use(R.luisRoomSwitch);
            yield return Use(R.bed);
        }

        /// <summary>Vuelve a la cama: cierra la cortina y la puerta si hace falta, y se acuesta.</summary>
        IEnumerator BedDown(bool lampAndDoor)
        {
            if (P.IsLying) yield break;
            yield return LowerPhone();
            // Para el final alternativo: después de la gotera hay que volver a hacer los rituales
            if (ending == "alt" && GameState.Current.Checkpoint >= Checkpoint.Gotera)
            {
                if (!R.mirrorSpot.IsFilled) { if (R.carry.Held != R.towel) yield return Use(R.towel); yield return Use(R.mirrorSpot); }
                if (!R.chairSpot.IsFilled) { if (R.carry.Held != R.clothes) yield return Use(R.clothes); yield return Use(R.chairSpot); }
            }
            if (!R.curtain.isClosed) yield return Use(R.curtain);
            if (lampAndDoor || R.luisDoor.IsOpen)
            {
                if (R.luisDoor.IsOpen)
                {
                    yield return GoTo(new Vector3(2.8f, 3, 3.2f));
                    yield return Use(R.luisDoor, false);
                    yield return new WaitForSeconds(1.2f);
                }
                if (lampAndDoor && !R.lamp.isOn && !R.lamp.burned) yield return Use(R.lamp);
            }
            yield return Use(R.bed);
            yield return new WaitForSeconds(0.5f);
            if (!P.IsLying) Problem("no se pudo acostar (ver lo que pensó Luis justo antes).");
        }

        Door DoorAhead()
        {
            var cam = P.playerCamera.transform;
            Vector3 fwd = new Vector3(cam.forward.x, 0, cam.forward.z).normalized;
            foreach (var c in Physics.OverlapSphere(P.transform.position + Vector3.up * 1.1f + fwd * 0.5f, 0.6f, ~0, QueryTriggerInteraction.Ignore))
            {
                var d = c.GetComponentInParent<Door>();
                if (d != null) return d;
            }
            return null;
        }

        IEnumerator OpenDoor(Door d)
        {
            // Un paso atrás para que la hoja no lo empuje, y abrirla con E
            Inp.Move = new Vector2(0, -1);
            yield return new WaitForSeconds(0.5f);
            Inp.Move = Vector2.zero;
            // Si está entreabierta, el primer E la cierra y el segundo la abre del todo
            yield return Use(d, false);
            if (!d.IsOpen) yield return Use(d, false);
            yield return new WaitForSeconds(1.2f);
        }

        IEnumerator LowerPhone()
        {
            if (R.phone.IsRaised) yield return PressKey(UnityEngine.InputSystem.Key.Tab);
        }

        IEnumerator PressKey(Key k)
        {
            Inp.Press(k);
            yield return null;
            yield return null;
            yield return new WaitForSeconds(0.4f);
        }

        // ------------------------------------------------------------------
        // Usar algo: caminar hasta ahí, apuntar con el puntito y apretar E
        // ------------------------------------------------------------------

        IEnumerator Use(Interactable target, bool navigate = true)
        {
            if (target == null) { Problem("me pidieron usar algo que no existe"); yield break; }
            string name = target.name;
            if (P.IsLying && !(target is Bed) && !IsNearBed(target))
            {
                yield return GetUp();
            }
            if (P.IsLying && target is Bed) yield break;
            yield return LowerPhone();
            Vector3 aim = AimPoint(target);

            if (!P.IsLying && navigate)
            {
                yield return GoTo(StandNodeFor(aim));
                // Acercarse derecho hasta quedar a un paso
                yield return WalkStraight(aim, 1.0f, 3f, false);
            }

            for (int attempt = 0; attempt < 3; attempt++)
            {
                foreach (var p in AimCandidates(target, aim))
                {
                    P.LookAtPoint(p);
                    yield return null;
                    yield return null;
                    if (Interactor.Current == target)
                    {
                        Inp.Press(UnityEngine.InputSystem.Key.E);
                        yield return null;
                        yield return null;
                        Log("usó " + name);
                        yield return new WaitForSeconds(0.6f);
                        yield return WaitUnlocked();
                        yield break;
                    }
                }
                if (P.IsLying) break;
                // Un pasito más cerca y otra vez
                yield return WalkStraight(aim, 0.6f, 1.5f, false);
            }
            var seen = Interactor.Current != null ? Interactor.Current.name : "nada";
            bool can = target.CanInteract(P);
            Problem($"no pude usar '{name}' con el puntito (ve: {seen}; se puede usar: {can}; distancia {Vector3.Distance(P.playerCamera.transform.position, aim):0.0} m). Lo uso igual para seguir.");
            if (can) target.Interact(P);
            yield return WaitUnlocked();
        }

        bool IsNearBed(Interactable t) => Vector3.Distance(t.transform.position, R.bed.transform.position) < 1.6f && (t is LampSwitch);

        IEnumerator GetUp()
        {
            float t = 0f;
            while (!P.CanGetUp && t < 60f) { t += Time.deltaTime; yield return null; }
            if (!P.CanGetUp) { Problem("no me deja levantarme"); yield break; }
            P.GetUp();
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator WaitUnlocked()
        {
            while (P.InputLocked) yield return null;
        }

        static Vector3 AimPoint(Interactable t)
        {
            foreach (var c in t.GetComponentsInChildren<Collider>())
                if (c.enabled) return c.bounds.center;
            return t.transform.position;
        }

        static IEnumerable<Vector3> AimCandidates(Interactable t, Vector3 center)
        {
            yield return center;
            Bounds b = new Bounds(center, Vector3.zero);
            foreach (var c in t.GetComponentsInChildren<Collider>()) if (c.enabled) b.Encapsulate(c.bounds);
            var e = b.extents * 0.6f;
            yield return center + new Vector3(0, e.y, 0);
            yield return center - new Vector3(0, e.y, 0);
            yield return center + new Vector3(e.x, 0, e.z);
            yield return center - new Vector3(e.x, 0, e.z);
            yield return center + new Vector3(e.x, 0, -e.z);
            yield return center - new Vector3(e.x, 0, -e.z);
        }

        // ------------------------------------------------------------------
        // Caminar por la casa con un mapa de puntos
        // ------------------------------------------------------------------

        static readonly Vector3[] Nodes =
        {
            new Vector3(2.5f, 0, 2.6f),   // 0 cocina
            new Vector3(1.6f, 0, 4.4f),   // 1 cocina, frente a la puerta al living
            new Vector3(1.6f, 0, 5.7f),   // 2 living, frente a la puerta a la cocina
            new Vector3(4.3f, 0, 4.15f),  // 3 cocina, frente a la puerta al comedor
            new Vector3(5.7f, 0, 4.15f),  // 4 comedor, puerta a la cocina
            new Vector3(5.6f, 0, 1.0f),   // 5 comedor oeste
            new Vector3(7.5f, 0, 0.75f),  // 6 asiento de Luis
            new Vector3(8.8f, 0, 4.5f),   // 7 comedor, frente a la abertura al living
            new Vector3(8.8f, 0, 5.7f),   // 8 living, abertura al comedor
            new Vector3(4.0f, 0, 7.5f),   // 9 living centro
            new Vector3(2.0f, 0, 8.0f),   // 10 living, frente a la tele
            new Vector3(8.8f, 0, 7.5f),   // 11 living este
            new Vector3(6.6f, 0, 9.9f),   // 12 pie de la escalera
            new Vector3(7.5f, 0, 10.2f),  // 13 puerta de calle
            new Vector3(6.6f, 1.5f, 7.2f),// 14 mitad de la escalera
            new Vector3(6.6f, 3, 4.75f),  // 15 pasillo, arriba de la escalera
            new Vector3(4.6f, 3, 4.75f),  // 16 pasillo, baño
            new Vector3(2.8f, 3, 4.75f),  // 17 pasillo, pieza de Luis
            new Vector3(1.0f, 3, 4.75f),  // 18 pasillo oeste
            new Vector3(9.4f, 3, 4.75f),  // 19 pasillo, pieza de mamá
            new Vector3(2.8f, 3, 3.3f),   // 20 pieza de Luis, adentro de la puerta
            new Vector3(1.8f, 3, 2.4f),   // 21 pieza de Luis, centro
            new Vector3(9.4f, 3, 3.3f),   // 22 pieza de mamá, adentro de la puerta
        };

        static readonly int[,] Edges =
        {
            {0,1},{1,2},{0,3},{3,4},{4,5},{5,6},{4,7},{7,8},{2,9},{2,10},{9,8},{8,11},{9,12},{11,12},
            {12,13},{11,13},{12,14},{14,15},{15,16},{16,17},{17,18},{15,19},{17,20},{20,21},{19,22}
        };

        static int Floor(Vector3 p) => p.y > 1.8f ? 1 : 0;

        Vector3 StandNodeFor(Vector3 target)
        {
            int best = -1; float bestD = 999f;
            for (int i = 0; i < Nodes.Length; i++)
            {
                if (i == 14) continue;
                if (Floor(Nodes[i]) != Floor(target - Vector3.up * 0.8f)) continue;
                float d = Vector2.Distance(new Vector2(Nodes[i].x, Nodes[i].z), new Vector2(target.x, target.z));
                if (d >= bestD) continue;
                Vector3 eye = Nodes[i] + Vector3.up * 1.5f;
                if (Physics.Linecast(eye, target, out var hit, ~0, QueryTriggerInteraction.Ignore)
                    && Vector3.Distance(hit.point, target) > 0.15f) continue;
                best = i; bestD = d;
            }
            if (best < 0)
            {
                // Sin línea directa: el más cercano del mismo piso
                for (int i = 0; i < Nodes.Length; i++)
                {
                    if (i == 14 || Floor(Nodes[i]) != Floor(target - Vector3.up * 0.8f)) continue;
                    float d = Vector3.Distance(Nodes[i], target);
                    if (d < bestD) { best = i; bestD = d; }
                }
            }
            return Nodes[best];
        }

        int Nearest(Vector3 p)
        {
            int best = 0; float bestD = 999f;
            for (int i = 0; i < Nodes.Length; i++)
            {
                if (Floor(Nodes[i]) != Floor(p) && i != 14) continue;
                float d = Vector3.Distance(Nodes[i], p);
                Vector3 a = p + Vector3.up * 1f, b = Nodes[i] + Vector3.up * 1f;
                if (Physics.Linecast(a, b, ~0, QueryTriggerInteraction.Ignore)) d += 20f; // pared en el medio
                if (d < bestD) { best = i; bestD = d; }
            }
            return best;
        }

        List<int> Path(int from, int to)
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

        IEnumerator GoTo(Vector3 dest)
        {
            if (P.IsLying) yield return GetUp();
            if (P.IsLying) yield break;
            int a = Nearest(P.transform.position), b = Nearest(dest);
            var path = Path(a, b);
            if (path.Count == 0 || path[0] != a) { Problem($"no encuentro camino de {Nodes[a]} a {dest}"); yield break; }
            foreach (int i in path)
                yield return WalkStraight(Nodes[i], 0.35f, 12f, true);
            yield return WalkStraight(dest, 0.35f, 8f, true);
        }

        /// <summary>Camina derecho hasta un punto. Si se traba, prueba de costado; si sigue trabado lo anota y lo lleva.</summary>
        IEnumerator WalkStraight(Vector3 to, float arrive, float maxSeconds, bool teleportIfStuck)
        {
            float t = 0f, stuckT = 0f;
            Vector3 lastPos = P.transform.position;
            int sidesteps = 0, doorsOpened = 0;
            while (t < maxSeconds)
            {
                if (P.InputLocked || P.IsLying) { Inp.Move = Vector2.zero; yield break; }
                Vector3 pos = P.transform.position;
                Vector2 flat = new Vector2(to.x - pos.x, to.z - pos.z);
                if (flat.magnitude <= arrive) break;
                P.LookAtPoint(new Vector3(to.x, pos.y + 1.55f + (to.y - pos.y) * 0.3f, to.z));
                Inp.Move = new Vector2(0, 1);
                t += Time.deltaTime;
                stuckT += Time.deltaTime;
                if (stuckT > 1.2f)
                {
                    if (Vector3.Distance(lastPos, P.transform.position) < 0.15f)
                    {
                        // ¿Hay una puerta cerrada adelante? Una persona la abriría.
                        var door = DoorAhead();
                        if (door != null && !door.locked && doorsOpened < 2)
                        {
                            doorsOpened++;
                            yield return OpenDoor(door);
                            stuckT = 0f; lastPos = P.transform.position;
                            continue;
                        }
                        if (!teleportIfStuck) break;
                        if (sidesteps < 4)
                        {
                            sidesteps++;
                            Inp.Move = new Vector2(sidesteps % 2 == 0 ? 1 : -1, -0.3f);
                            yield return new WaitForSeconds(0.5f);
                        }
                        else
                        {
                            Problem($"me trabé caminando de {pos} hacia {to}.");
                            Inp.Move = Vector2.zero;
                            P.Teleport(to, P.transform.eulerAngles.y);
                            yield break;
                        }
                    }
                    stuckT = 0f;
                    lastPos = P.transform.position;
                }
                yield return null;
            }
            Inp.Move = Vector2.zero;
            if (t >= maxSeconds && teleportIfStuck)
            {
                Problem($"tardé demasiado en llegar de {P.transform.position} a {to}.");
                P.Teleport(to, P.transform.eulerAngles.y);
            }
        }
    }
}
