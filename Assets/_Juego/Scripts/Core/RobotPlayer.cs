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
        bool clumsy;
        System.Random dice = new System.Random(7);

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
            r.clumsy = Array.IndexOf(args, "-torpe") >= 0;
            int sd = Array.IndexOf(args, "-semilla");
            if (sd >= 0 && sd + 1 < args.Length && int.TryParse(args[sd + 1], out int seed)) r.dice = new System.Random(seed);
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
            // "-lindo": dibuja todos los cuadros, como al jugar, así la luz que rebota tiene tiempo de acomodarse; y saca más fotos
            bool nice = Array.IndexOf(Environment.GetCommandLineArgs(), "-lindo") >= 0;
            int ev = Array.IndexOf(Environment.GetCommandLineArgs(), "-cada"); // segundos entre fotos
            float every = ev >= 0 ? float.Parse(Environment.GetCommandLineArgs()[ev + 1], System.Globalization.CultureInfo.InvariantCulture) : 0.7f;
            var screen = nice ? new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32) : null;
            while (true)
            {
                if (nice)
                    for (float t = 0f; t < every; t += Time.deltaTime)
                    {
                        yield return null;
                        var c = Camera.main;
                        if (c == null || R == null) continue;
                        c.targetTexture = screen; c.Render(); c.targetTexture = null;
                    }
                else yield return new WaitForSeconds(6f);
                var cam = Camera.main;
                if (cam == null || R == null || GameState.Current == null) continue;
                foreach (var mirror in FindObjectsByType<MirrorView>()) mirror.RenderNow();
                Snapshot(System.IO.Path.Combine(dir, $"{n++:000}_{GameState.Current.Checkpoint}.png"));
            }
        }

        IEnumerator Main()
        {
            Log($"Arranca. Final buscado: {ending}. Audio de Abu: {(abuPlay ? "sí" : "no")}. Velocidad x{speed}.");
            yield return new WaitForSecondsRealtime(2f);
            GameState.Current = GameState.NewGame();
            GameState.CurrentSlot = -1;
            // "-desde Paquete": arranca la noche en ese momento
            var cmd = Environment.GetCommandLineArgs();
            int from = Array.IndexOf(cmd, "-desde");
            if (from >= 0 && from + 1 < cmd.Length && Enum.TryParse(cmd[from + 1], out Checkpoint start)) GameState.Current.checkpoint = (int)start;
            if (Array.IndexOf(cmd, "-espejo") >= 0) GameState.Current.checkpoint = (int)Checkpoint.Rituales;
            GameState.PendingLoad = GameState.Current.checkpoint > 0;
            SceneManager.LoadScene("Casa");
            while ((R = FindAnyObjectByType<CasaRefs>()) == null) yield return null;
            Time.timeScale = speed;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-susto") >= 0)
            {
                yield return new WaitForSeconds(3f);
                FindAnyObjectByType<NightDirector>().JumpToBadEnding();
            }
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
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-espejo") >= 0) { yield return TestMirror(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fps") >= 0) { yield return TestSpeed(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-tocar") >= 0) { yield return TestTouch(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-telas") >= 0) { yield return TestCloth(); yield break; }
            Subtitles.Shown += (who, line, think) => Log((think ? "   (piensa) " : "   ") + who + ": " + line);

            if (clumsy) StartCoroutine(RandomKeys());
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
                if (obj.Length == 0 || (P.InputLocked && !obj.StartsWith("No te podés") && !obj.StartsWith("Sacate"))) { yield return null; continue; }

                if (clumsy && !P.InputLocked && dice.NextDouble() < 0.55) yield return DoSomethingSilly();
                if (R == null || Objective.Current != obj) continue;
                yield return Act(obj);
                // Esperar a que cambie el cartel (o reintentar)
                float t = 0f;
                while (Objective.Current.Split('\n')[0] == key && t < 10f && !key.StartsWith("Los rituales")) { t += Time.deltaTime; yield return null; }
            }
        }

        // ------------------------------------------------------------------
        // "-espejo": recorre la pieza mirando el espejo y controla que nunca quede negro
        // ------------------------------------------------------------------

        IEnumerator TestMirror()
        {
            yield return new WaitForSeconds(2f);
            yield return new WaitForSeconds(5f);
            string dir = "espejo";
            System.IO.Directory.CreateDirectory(dir);
            var rnd = new System.Random(3);
            int n = 0, black = 0;
            float min = 99f, max = 0f;
            var small = new RenderTexture(16, 32, 0, RenderTextureFormat.ARGBFloat);
            var tex = new Texture2D(16, 32, TextureFormat.RGBAFloat, false);
            foreach (var sw in new[] { R.luisRoomSwitch, R.bathSwitch }) { sw.usable = true; sw.SetOn(true); }
            P.InputLocked = true;
            // El de la pieza de Luis (mira al oeste) y el del baño (mira al este)
            foreach (var (glass, x0, x1, z0, z1) in new[] { ("Vidrio", 0.4f, 3.45f, 0.4f, 3.8f), ("Espejo_Bano_Vidrio", 4.25f, 5.2f, 0.95f, 3.7f) })
            {
                var view = GameObject.Find(glass).GetComponent<MirrorView>();
                for (float x = x0; x < x1; x += 0.22f)
                    for (float z = z0; z < z1; z += 0.22f)
                    {
                        P.Teleport(new Vector3(x, 3.02f, z), 90f);
                        P.LookAtPoint(view.transform.position + new Vector3(0, (float)rnd.NextDouble() - 0.5f, ((float)rnd.NextDouble() - 0.5f) * 0.6f));
                        yield return null;
                        yield return null;
                        if (!view.Drawn) continue;
                        view.RenderNow();
                        Graphics.Blit(view.Picture, small);
                        RenderTexture.active = small;
                        tex.ReadPixels(new Rect(0, 0, 16, 32), 0, 0);
                        RenderTexture.active = null;
                        float sum = 0;
                        foreach (var c in tex.GetPixels()) sum += c.grayscale;
                        sum /= 16 * 32;
                        min = Mathf.Min(min, sum); max = Mathf.Max(max, sum);
                        if (sum < 0.006f) { black++; if (black < 8) Log($"{glass} oscuro en ({x:F2}, {z:F2}): {sum:F5}"); }
                        if (n++ % 20 == 0) Snapshot(System.IO.Path.Combine(dir, $"{n:000}_{x:F1}_{z:F1}.png"));
                    }
            }
            // Y que se vea Luis: parado justo enfrente, la imagen con y sin su cuerpo tiene que ser distinta
            var body = FindAnyObjectByType<MirrorBody>(FindObjectsInactive.Include);
            foreach (var glass in new[] { "Vidrio", "Espejo_Bano_Vidrio" })
            {
                var view = GameObject.Find(glass).GetComponent<MirrorView>();
                var at = view.transform.position - view.transform.right * 1.1f;
                P.Teleport(new Vector3(at.x, 3.02f, at.z), 90f);
                P.LookAtPoint(view.transform.position);
                yield return new WaitForSeconds(0.5f);
                float Bright()
                {
                    view.RenderNow();
                    Graphics.Blit(view.Picture, small);
                    RenderTexture.active = small;
                    tex.ReadPixels(new Rect(0, 0, 16, 32), 0, 0);
                    RenderTexture.active = null;
                    float sum = 0;
                    for (int y = 12; y < 28; y++) for (int x = 5; x < 11; x++) sum += tex.GetPixel(x, y).grayscale;
                    return sum / 96f;
                }
                float with = Bright();
                Snapshot(System.IO.Path.Combine(dir, "luis_" + glass + ".png"));
                var parts = body.GetComponentsInChildren<Renderer>();
                foreach (var r in parts) r.forceRenderingOff = true;
                float without = Bright();
                foreach (var r in parts) r.forceRenderingOff = false;
                Log($"Luis en {glass}: con {with:F3}, sin {without:F3}. Partes {parts.Length}, activo {body.isActiveAndEnabled}, en {body.transform.position}, Luis en {P.transform.position}, acostado {P.IsLying}, sentado {P.Seated}");
                if (Mathf.Abs(with - without) < 0.01f) Problem("Luis no se ve en " + glass);
            }
            Log($"Espejo: {n} lugares, negros {black}, brillo de {min:F4} a {max:F4}");
            if (black > 0 || n < 60) Problem("el espejo se pone negro");
            Log("FIN");
            Application.Quit();
        }

        /// <summary>"-fps": mide cuánto tarda en dibujarse la casa (1920x1080) desde cada punto del mapa, mirando para los cuatro lados.</summary>
        IEnumerator TestSpeed()
        {
            yield return new WaitForSeconds(6f);
            foreach (var sw in FindObjectsByType<LightSwitch>(FindObjectsInactive.Exclude)) { sw.usable = true; sw.SetOn(true); }
            P.InputLocked = true;
            // "-sin sombras|chicos|gi|ssr": para saber qué es lo que más pesa
            var args = Environment.GetCommandLineArgs();
            int wi = Array.IndexOf(args, "-sin");
            string without = wi >= 0 ? args[wi + 1] : "";
            if (without == "sombras") foreach (var l in FindObjectsByType<Light>()) l.shadows = LightShadows.None;
            if (without == "luna") foreach (var l in FindObjectsByType<Light>()) if (l.type == LightType.Directional) l.shadows = LightShadows.None;
            if (without == "chicos") foreach (var r in FindObjectsByType<MeshRenderer>()) if (r.bounds.size.magnitude < 0.35f) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var v in FindObjectsByType<UnityEngine.Rendering.Volume>())
            {
                if (without == "gi" && v.profile.TryGet(out UnityEngine.Rendering.Universal.SurfaceCacheGIVolumeOverride g)) { v.GetComponent<LightBounceGuard>().enabled = false; g.enabled.value = false; }
                if (without == "ssr" && v.profile.TryGet(out UnityEngine.Rendering.Universal.ScreenSpaceReflectionVolumeSettings s)) s.active = false;
            }
            Log($"Sin: {without}. Objetos: {FindObjectsByType<MeshRenderer>().Length}, luces con sombra: {Array.FindAll(FindObjectsByType<Light>(), l => l.isActiveAndEnabled && l.shadows != LightShadows.None).Length}");
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var pix = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var cam = Camera.main;
            float total = 0f, worst = 0f; int count = 0;
            for (int i = 0; i < HouseMap.Nodes.Length; i++)
            {
                float nodeWorst = 0f;
                for (int side = 0; side < 4; side++)
                {
                    P.Teleport(HouseMap.Nodes[i] + Vector3.up * 0.03f, side * 90f);
                    P.LookAtPoint(HouseMap.Nodes[i] + new Vector3(Mathf.Sin(side * Mathf.PI / 2f), 1.4f, Mathf.Cos(side * Mathf.PI / 2f)));
                    yield return null;
                    yield return null;
                    var before = cam.targetTexture;
                    cam.targetTexture = rt;
                    const int frames = 12;
                    float start = 0f;
                    for (int f = -3; f < frames; f++)
                    {
                        if (f == 0) start = Time.realtimeSinceStartup;
                        foreach (var v in FindObjectsByType<MirrorView>(FindObjectsInactive.Exclude)) if (v.Drawn) v.RenderNow();
                        cam.Render();
                        RenderTexture.active = rt;
                        pix.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); // obliga a terminar el cuadro
                        RenderTexture.active = null;
                    }
                    float ms = (Time.realtimeSinceStartup - start) * 1000f / frames;
                    cam.targetTexture = before;
                    total += ms; count++;
                    nodeWorst = Mathf.Max(nodeWorst, ms);
                }
                worst = Mathf.Max(worst, nodeWorst);
                Log($"punto {i}: {nodeWorst:F1} ms");
            }
            Log($"Velocidad: promedio {total / count:F1} ms ({1000f * count / total:F0} cuadros por segundo), peor {worst:F1} ms ({1000f / worst:F0}). Placa: {SystemInfo.graphicsDeviceName}");
            Log("FIN");
            Application.Quit();
        }

        /// <summary>"-tocar": controla que cada cosa de la casa se pueda apuntar parado desde algún lado y que Luis diga algo.</summary>
        IEnumerator TestTouch()
        {
            while (!Objective.Current.StartsWith("Los rituales")) yield return null;
            int said = 0, ok = 0, total = 0;
            Subtitles.Shown += (who, line, think) => said++;
            var all = FindObjectsByType<SoundProp>(FindObjectsInactive.Exclude);
            foreach (var prop in all)
            {
                total++;
                Vector3 c = AimPoint(prop);
                float floor = c.y >= 2.95f ? 3f : 0f;
                int spots = 0; Vector3 good = default;
                foreach (float r in new[] { 0.7f, 1f, 1.3f })
                    for (int a = 0; a < 360; a += 30)
                    {
                        var at = new Vector3(c.x, floor + 0.03f, c.z) + Quaternion.Euler(0, a, 0) * Vector3.forward * r;
                        // En la escalera el piso está a otra altura
                        if (Physics.Raycast(new Vector3(at.x, Mathf.Max(c.y, floor + 1f), at.z), Vector3.down, out var ground, 2.6f, ~0, QueryTriggerInteraction.Ignore) && ground.normal.y > 0.6f) at.y = ground.point.y + 0.04f;
                        if (Physics.CheckCapsule(at + Vector3.up * 0.35f, at + Vector3.up * 1.4f, 0.27f, ~(1 << P.gameObject.layer), QueryTriggerInteraction.Ignore)) continue;
                        if (!Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                        P.Teleport(at, 0f);
                        P.LookAtPoint(c);
                        yield return null;
                        yield return null;
                        if (Interactor.Current != prop) continue;
                        spots++; good = at;
                    }
                if (spots == 0) { Problem($"no se puede tocar '{prop.name}' (en {c})"); continue; }
                P.Teleport(good, 0f);
                P.LookAtPoint(c);
                yield return new WaitForSeconds(1.3f);
                int before = said;
                Inp.Press(Key.E);
                yield return new WaitForSeconds(0.3f);
                if (said == before && (prop.lines.Length > 0)) Problem($"'{prop.name}' no dice nada");
                else ok++;
                Log($"{prop.name}: {spots} lugares, \"{prop.Prompt}\"");
            }
            Log($"Cosas para tocar: {ok} de {total} andan");
            Log("FIN");
            Application.Quit();
        }

        /// <summary>"-telas": fotos seguidas de la toalla, la ropa, la cortina de mamá, la gatera y las figuras.</summary>
        IEnumerator TestCloth()
        {
            while (!Objective.Current.StartsWith("Los rituales")) yield return null;
            Time.timeScale = 1f;
            string dir = "telas";
            System.IO.Directory.CreateDirectory(dir);
            int n = 0;
            IEnumerator Burst(string name, int count, float every, Vector3? look = null)
            {
                for (int i = 0; i < count; i++)
                {
                    if (look != null) P.LookAtPoint(look.Value);
                    foreach (var mirror in FindObjectsByType<MirrorView>()) if (mirror.Drawn) mirror.RenderNow();
                    Snapshot(System.IO.Path.Combine(dir, $"{n++:000}_{name}.png"));
                    yield return new WaitForSeconds(every);
                }
            }
            yield return Use(R.towel);
            yield return Burst("toalla_mano", 3, 0.3f);
            var glass = AimPoint(R.mirrorSpot);
            P.Teleport(new Vector3(glass.x - 1.5f, 3.03f, glass.z), 90f);
            P.LookAtPoint(glass);
            yield return new WaitForSeconds(0.5f);
            yield return Burst("toalla_frente", 2, 0.3f, glass);
            Inp.Press(Key.E);
            yield return Burst("toalla_espejo", 9, 0.22f, glass);
            yield return new WaitForSeconds(2f);
            yield return Burst("toalla_final", 1, 0.1f, glass);
            yield return Use(R.clothes);
            yield return Burst("ropa_mano", 3, 0.3f);
            var chair = AimPoint(R.chairSpot);
            P.LookAtPoint(chair);
            yield return Use(R.chairSpot);
            yield return Burst("ropa_silla", 6, 0.3f, chair);
            P.Teleport(new Vector3(1.9f, 3.03f, 1.9f), 45f);
            yield return Burst("ropa_final", 1, 0.1f, chair);
            // La cortina de mamá
            foreach (var sw in FindObjectsByType<LightSwitch>()) if (sw.transform.position.y > 3f) { sw.usable = true; sw.SetOn(true); }
            R.momCurtain.SetClosed(true);
            R.momCurtain.flapping = true;
            R.momSash.SetAngleInstant(75f);
            var cur = R.momCurtain.transform.position + Vector3.up * 1.1f;
            var lamp = new GameObject("Luz_Prueba").AddComponent<Light>();
            lamp.transform.position = new Vector3(6.6f, 5.2f, 2.4f); lamp.range = 8f; lamp.intensity = 3f;
            P.Teleport(new Vector3(6.6f, 3.03f, 2.3f), 180f);
            yield return new WaitForSeconds(2f);
            yield return Burst("cortina_mama", 8, 0.45f, cur);
            P.Teleport(new Vector3(6.35f, 3.03f, 0.8f), 90f);
            cur += new Vector3(0.2f, 0f, 0.25f);
            yield return Burst("cortina_costado", 4, 0.45f, cur);
            // La gatera
            foreach (var sw in FindObjectsByType<LightSwitch>()) { sw.usable = true; sw.SetOn(true); }
            P.Teleport(new Vector3(1.9f, 0.03f, 2.4f), 230f);
            R.gordito.Show(true);
            R.gordito.Place(new Vector3(-0.6f, 0f, 1.15f), 90f);
            StartCoroutine(R.gordito.WalkTo(new Vector3(1.2f, 0f, 1.15f), 0.8f));
            yield return new WaitForSeconds(0.4f);
            R.catFlap.Push(-320f);
            yield return Burst("gatera", 7, 0.25f, new Vector3(0.1f, 0.25f, 1.15f));
            // El pulgar en el celular
            R.gordito.Show(false);
            Inp.Press(Key.Tab);
            yield return new WaitForSeconds(1.5f);
            yield return Burst("pulgar_quieto", 1, 0.1f);
            PulgarMano.Tap(Vector2.zero);
            yield return new WaitForSeconds(0.13f);
            yield return Burst("pulgar_toca", 1, 0.1f);
            yield return new WaitForSeconds(0.4f);
            PulgarMano.Tap(Vector2.up);
            yield return new WaitForSeconds(0.13f);
            yield return Burst("pulgar_sube", 1, 0.1f);
            Log("FIN");
            Application.Quit();
        }

        void Snapshot(string path)
        {
            var cam = Camera.main;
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
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }

        // ------------------------------------------------------------------
        // Modo torpe ("-torpe"): toca cosas que no van, aprieta dos veces, cierra puertas en el medio de todo
        // ------------------------------------------------------------------

        static readonly Key[] SillyKeys = { Key.E, Key.E, Key.E, Key.Tab, Key.F, Key.Digit1, Key.Digit2, Key.Digit3, Key.Space, Key.Backspace };

        IEnumerator RandomKeys()
        {
            while (true)
            {
                yield return new WaitForSeconds(0.5f + (float)dice.NextDouble() * 5f);
                if (R == null) continue;
                var k = SillyKeys[dice.Next(SillyKeys.Length)];
                Log("(torpe) aprieta " + k + (Interactor.Current != null ? " mirando " + Interactor.Current.name : ""));
                Inp.Press(k);
                if (dice.NextDouble() < 0.4) { yield return new WaitForSeconds(0.1f); Inp.Press(k); }
            }
        }

        IEnumerator DoSomethingSilly()
        {
            var near = new List<Interactable>();
            foreach (var i in FindObjectsByType<Interactable>())
            {
                if (!i.isActiveAndEnabled || !i.CanInteract(P) || Floor(i.transform.position) != Floor(P.transform.position)) continue;
                if (i is InteractableHook || (i is Bed && P.IsLying)) continue;
                if (Vector3.Distance(i.transform.position, P.transform.position) < 5f) near.Add(i);
            }
            if (near.Count == 0 || P.Seated || (P.IsLying && !P.CanGetUp)) yield break;
            var target = near[dice.Next(near.Count)];
            Log("(torpe) toca " + target.name);
            int before = problems;
            yield return Use(target);
            problems = before; // errarle a algo que no hacía falta no es un problema del juego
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
            else if (S("Dejá el plato en la bacha")) yield return GoTo(HouseMap.Nodes[27]);
            else if (S("No te podés mover"))
            {
                // Prueba que de verdad no se pueda mover, y recién después pestañea
                Vector3 was = P.transform.position;
                var look = P.playerCamera.transform.forward;
                Inp.Move = new Vector2(0, 1);
                yield return PressKey(Key.E);
                yield return new WaitForSeconds(3f);
                Inp.Move = Vector2.zero;
                if (!P.IsLying || Vector3.Distance(was, P.transform.position) > 0.05f || Vector3.Angle(look, P.playerCamera.transform.forward) > 8f) Problem("se pudo mover con la cara en la ventana");
                if (!R.windowHangingFigure.activeSelf) Problem("la cara de la ventana se fue antes de pestañear");
                yield return PressKey(Key.Space);
                yield return new WaitForSeconds(1.5f);
                if (R.windowHangingFigure.activeSelf || !R.windowBranch.activeSelf) Problem("después de pestañear no quedó la rama");
            }
            else if (S("Llevá el plato")) yield return Use(R.plateHook, false); // está sentado: lo tiene a mano
            else if (S("Andá a la cocina") || S("Bajá a la cocina a buscar") || obj == "Bajá a la cocina.") yield return GoTo(new Vector3(2.5f, 0, 2.6f));
            else if (S("Andá a tu pieza")) yield return GoTo(new Vector3(1.9f, 3, 2.6f));
            else if (S("Sacá el celular")) { if (!ph.IsRaised) yield return PressKey(UnityEngine.InputSystem.Key.Tab); }
            else if (S("Te escribió Tiago"))
            {
                if (!ph.IsRaised) yield return PressKey(Key.Tab);
                yield return PressKey(Key.Digit1);
            }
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
                var fig = R.windowHangingFigure.transform.position;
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
            else if (S("Sacate la")) { yield return PressKey(Key.E); yield return new WaitForSeconds(1f); }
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
                    if (P.InputLocked) yield return WaitUnlocked(); // la historia le agarró la cabeza
                    P.LookAtPoint(p);
                    yield return null;
                    yield return null;
                    var seenNow = Interactor.Current;
                    if (seenNow == target || (seenNow is Door dr && dr.overrideHook == target))
                    {
                        Inp.Press(UnityEngine.InputSystem.Key.E);
                        yield return null;
                        yield return null;
                        if (clumsy) // doble y triple click, como cualquiera
                            for (int k = 0; k < 2; k++) { yield return new WaitForSeconds(0.12f); Inp.Press(Key.E); yield return null; yield return null; }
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
            var eye = P.playerCamera.transform;
            string wall = Physics.Raycast(eye.position, eye.forward, out var front, 3f, ~0, QueryTriggerInteraction.Collide) ? front.collider.name + " a " + front.distance.ToString("0.0") : "nada";
            Problem($"no pude usar '{name}' con el puntito (adelante: {wall}; Luis en {P.transform.position}; ángulo de la puerta {target.transform.localEulerAngles.y:0}; ve: {seen}; se puede usar: {can}; distancia {Vector3.Distance(P.playerCamera.transform.position, aim):0.0} m). Lo uso igual para seguir.");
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
            while (P.InputLocked && !Objective.Current.StartsWith("Sacate")) yield return null;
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

        static Vector3[] Nodes => HouseMap.Nodes;
        static int Floor(Vector3 p) => HouseMap.Floor(p);

        Vector3 StandNodeFor(Vector3 target)
        {
            int best = -1; float bestD = 999f;
            for (int i = 0; i < Nodes.Length; i++)
            {
                if (i == 14 || i == 23 || i == 24) continue;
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
                    if (i == 14 || i == 23 || i == 24 || Floor(Nodes[i]) != Floor(target - Vector3.up * 0.8f)) continue;
                    float d = Vector3.Distance(Nodes[i], target);
                    if (d < bestD) { best = i; bestD = d; }
                }
            }
            return Nodes[best];
        }

        IEnumerator GoTo(Vector3 dest)
        {
            if (P.IsLying) yield return GetUp();
            if (P.IsLying) yield break;
            int a = HouseMap.Nearest(P.transform.position), b = HouseMap.Nearest(dest);
            var path = HouseMap.Path(a, b);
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
