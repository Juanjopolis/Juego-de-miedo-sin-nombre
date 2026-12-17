using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

        void Start() => StartCoroutine(Array.IndexOf(Environment.GetCommandLineArgs(), "-ui") >= 0 ? RunUi() : Run());

        static void Click(string label)
        {
            foreach (var b in FindObjectsByType<Button>())
                if (b.interactable && b.GetComponentInChildren<Text>() is Text t && t.text.StartsWith(label)) { b.onClick.Invoke(); Debug.Log("[Prueba] botón " + label); return; }
            Debug.Log("[Prueba] ERROR: no encuentro el botón " + label);
        }

        static IEnumerator Key(Key k)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            yield return null;
        }

        static IEnumerator Write(string s)
        {
            foreach (char c in s) { InputSystem.QueueTextEvent(Keyboard.current, c); yield return null; }
            yield return new WaitForSecondsRealtime(0.2f);
        }

        static void Check(bool ok, string what) => Debug.Log((ok ? "[Prueba] bien: " : "[Prueba] ERROR: ") + what);

        /// <summary>"-prueba -ui -guardados carpeta": menús, nombres de partida, guardado roto, introducción, guía y pausa.</summary>
        IEnumerator RunUi()
        {
            yield return new WaitForSeconds(3f);
            yield return Shot("u01_menu");
            Click("Nueva partida"); yield return new WaitForSeconds(0.4f);
            yield return Shot("u02_lugares");
            Click("Partida 1"); yield return new WaitForSeconds(0.4f);
            yield return Write("Noche con el Gordo");
            yield return Shot("u03_nombre");
            yield return Key(UnityEngine.InputSystem.Key.Enter);
            yield return new WaitForSeconds(3.5f);
            yield return Shot("u04_intro_a");
            yield return new WaitForSeconds(3.4f);
            yield return Shot("u05_intro_b");
            while (Objective.Current.Length == 0) yield return null;
            yield return new WaitForSeconds(1.5f);
            Check(SaveSystem.Load(0)?.nombre == "Noche con el Gordo", "la partida guarda su nombre");
            yield return Shot("u06_objetivo");
            yield return Key(UnityEngine.InputSystem.Key.Q);
            yield return new WaitForSeconds(1.2f);
            Check(Guide.Visible, "la tecla Q muestra la guía");
            yield return Shot("u07_guia");
            yield return Key(UnityEngine.InputSystem.Key.Escape);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("u08_pausa");
            Click("Continuar"); yield return new WaitForSeconds(0.5f);
            var director = FindAnyObjectByType<NightDirector>();
            director.Jump(Checkpoint.Rituales);
            yield return new WaitForSeconds(2f);
            while (Objective.Current.Length == 0) yield return null;
            yield return new WaitForSeconds(1.5f);
            yield return Key(UnityEngine.InputSystem.Key.Q);
            yield return new WaitForSeconds(1.2f);
            yield return Shot("u09_rituales");
            yield return Key(UnityEngine.InputSystem.Key.Escape);
            yield return new WaitForSecondsRealtime(0.4f);
            Click("Volver al menú"); yield return new WaitForSeconds(3f);
            yield return Shot("u10_menu_continuar");
            Click("Cargar partida"); yield return new WaitForSeconds(0.4f);
            Click("Cambiar nombre"); yield return new WaitForSeconds(0.4f);
            yield return Write("La de Tiago");
            yield return Shot("u11_renombrar");
            Click("Guardar"); yield return new WaitForSeconds(0.4f);
            Check(SaveSystem.Load(0)?.nombre == "La de Tiago", "cambiar el nombre");
            Check(SaveSystem.Load(0)?.Checkpoint == Checkpoint.Rituales, "cambiar el nombre no toca el avance");
            yield return Shot("u12_cargar");
            // Como un corte de luz: el archivo queda lleno de ceros
            string file = Path.Combine(SaveSystem.Folder, "partida_1.json");
            File.WriteAllBytes(file, new byte[400]);
            var back = SaveSystem.Load(0);
            Check(back != null && back.Checkpoint >= Checkpoint.Cena, "con el archivo roto vuelve la copia (" + back?.nombre + ", " + back?.Checkpoint + ")");
            SaveSystem.Rename(0, "Recuperada");
            Check(SaveSystem.Load(0)?.nombre == "Recuperada", "y se puede seguir guardando");
            Click("Volver"); yield return new WaitForSeconds(0.3f);
            Click("Opciones"); yield return new WaitForSeconds(0.4f);
            yield return Shot("u13_opciones");
            Debug.Log("[Prueba] terminada");
            Application.Quit();
        }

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
