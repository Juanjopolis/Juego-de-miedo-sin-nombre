using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Prueba automática: si el juego se abre con "-prueba", recorre el menú y todos los momentos
    /// de la noche sacando capturas, y se cierra solo. No hace nada en una partida normal.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        string dir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-prueba") < 0) return;
            Application.quitting += () => Debug.Log("[Prueba] se cierra el juego. " + Environment.StackTrace);
            Application.logMessageReceived += (msg, st, type) => { if (type == LogType.Exception || type == LogType.Error) Debug.Log("[Prueba] ERROR: " + msg + "\n" + st); };
            var go = new GameObject("PruebaAutomatica");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<AutoTest>();
            int i = Array.IndexOf(args, "-capturas");
            t.dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.Combine(Application.persistentDataPath, "capturas");
            Directory.CreateDirectory(t.dir);
        }

        void Start() => StartCoroutine(Run());

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            Debug.Log("[Prueba] captura " + name);
            yield return null;
        }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(3f);
            yield return Shot("00_menu");
            GameState.Current = GameState.NewGame();
            GameState.CurrentSlot = -1;
            SceneManager.LoadScene("Casa");
            yield return new WaitForSeconds(8f);
            yield return Shot("01_cena");
            var director = FindAnyObjectByType<NightDirector>();
            int from = 0;
            int fi = Array.IndexOf(Environment.GetCommandLineArgs(), "-desde");
            if (fi >= 0) from = int.Parse(Environment.GetCommandLineArgs()[fi + 1]);
            foreach (Checkpoint c in Enum.GetValues(typeof(Checkpoint)))
            {
                if ((int)c < from) continue;
                Debug.Log($"[Prueba] salto a {c} t={Time.time:0}");
                director.Jump(c);
                yield return new WaitForSeconds(7f);
                yield return Shot($"cp{(int)c:00}_{c}");
                // Mirando con el celular
                if (c == Checkpoint.NoPuedoDormir || c == Checkpoint.Tormenta)
                {
                    yield return new WaitForSeconds(16f);
                    yield return Shot($"cp{(int)c:00}_{c}_b");
                }
            }
            Debug.Log("[Prueba] terminada");
            Application.Quit();
        }
    }
}
