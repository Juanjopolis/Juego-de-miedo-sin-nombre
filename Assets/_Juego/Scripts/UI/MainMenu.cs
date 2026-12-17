using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Menú principal: Continuar, Nueva partida, Cargar partida (3 slots), Opciones, Créditos y Salir.
    /// Toda la interfaz se arma por código al arrancar la escena.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public const string GameScene = "Casa";

        Canvas canvas;
        bool leaving; // ya eligió una partida: los clics de más no hacen nada
        GameObject mainPage, slotsPage, optionsPage, creditsPage, confirmPage, namePage;

        void Start()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UIKit.EnsureEventSystem();

            canvas = UIKit.Canvas("UI_Menu", 10);
            UIKit.Panel("Fondo", canvas.transform, new Color(0.01f, 0.01f, 0.015f, 1f));
            BuildMain();

            // Grillos de fondo, bajito
            var amb = new GameObject("Ambiente_Menu");
            var src = amb.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.playOnAwake = false;
            var cat = amb.AddComponent<CategorizedSource>();
            cat.category = SoundCategory.Ambiente;
            cat.baseVolume = 0.6f;
            amb.AddComponent<NightAmbience>();

            StartCoroutine(ScreenFader.Instance.FadeTo(0f, 1.5f));
        }

        void ShowOnly(GameObject page)
        {
            foreach (var p in new[] { mainPage, slotsPage, optionsPage, creditsPage, confirmPage, namePage })
                if (p != null) p.SetActive(p == page);
        }

        void BuildMain()
        {
            if (mainPage != null) Destroy(mainPage);
            mainPage = UIKit.Rect("Principal", canvas.transform).gameObject;
            UIKit.Stretch((RectTransform)mainPage.transform);

            var title = UIKit.Label(mainPage.transform, "Cerrá los ojos", 84, TextAnchor.MiddleLeft, UIKit.TextColor, FontStyle.Bold);
            title.rectTransform.sizeDelta = new Vector2(1400, 120);
            title.rectTransform.anchoredPosition = new Vector2(-100, 330);
            var tag = UIKit.Label(mainPage.transform, "Una noche en la casa de Luis.  Jugalo con auriculares.", 30, TextAnchor.MiddleLeft, UIKit.DimText);
            tag.rectTransform.sizeDelta = new Vector2(1400, 60);
            tag.rectTransform.anchoredPosition = new Vector2(-100, 250);
            var note = UIKit.Label(mainPage.transform, "Demo · los personajes todavía son muñecos de prueba", 22, TextAnchor.MiddleLeft, new Color(0.4f, 0.38f, 0.36f));
            note.rectTransform.sizeDelta = new Vector2(1400, 40);
            note.rectTransform.anchoredPosition = new Vector2(-100, 200);

            var col = UIKit.Column("Botones", mainPage.transform, new Vector2(480, 520), new Vector2(-560, -170));
            int last = MostRecentSlot();
            if (last >= 0)
            {
                var s = SaveSystem.Load(last);
                var b = UIKit.Button(col, "Continuar", () => LoadSlot(last));
                UIKit.ButtonText(b).text = "Continuar\n<size=20><color=#999>" + SaveSystem.NameOf(last, s) + "  ·  " + GameState.CheckpointLabel(s.Checkpoint) + "</color></size>";
                ((RectTransform)b.transform).sizeDelta = new Vector2(480, 84);
                UIKit.ButtonText(b).supportRichText = true;
            }
            UIKit.Button(col, "Nueva partida", () => OpenSlots(true));
            var load = UIKit.Button(col, "Cargar partida", () => OpenSlots(false));
            load.interactable = last >= 0;
            UIKit.Button(col, "Opciones", OpenOptions);
            UIKit.Button(col, "Créditos", OpenCredits);
            UIKit.Button(col, "Salir", Quit);

            ShowOnly(mainPage);
        }

        static int MostRecentSlot()
        {
            int best = -1;
            System.DateTime bestTime = System.DateTime.MinValue;
            for (int i = 0; i < SaveSystem.SlotCount; i++)
            {
                if (!SaveSystem.Exists(i)) continue;
                var t = SaveSystem.LastPlayed(i);
                if (t > bestTime) { bestTime = t; best = i; }
            }
            return best;
        }

        void OpenSlots(bool newGame)
        {
            if (slotsPage != null) Destroy(slotsPage);
            slotsPage = UIKit.Panel("Slots", canvas.transform, new Color(0, 0, 0, 0.92f)).gameObject;
            var title = UIKit.Label(slotsPage.transform, newGame ? "NUEVA PARTIDA · elegí un lugar" : "CARGAR PARTIDA", 48, TextAnchor.MiddleCenter, UIKit.TextColor, FontStyle.Bold);
            title.rectTransform.sizeDelta = new Vector2(1400, 80);
            title.rectTransform.anchoredPosition = new Vector2(0, 330);

            var col = UIKit.Column("Lista", slotsPage.transform, new Vector2(1120, 520), new Vector2(0, -20), 22);
            for (int i = 0; i < SaveSystem.SlotCount; i++)
            {
                int slot = i;
                var data = SaveSystem.Load(slot);
                string name = SaveSystem.NameOf(slot, data);
                string label = data == null
                    ? $"Partida {slot + 1}  ·  <color=#888>vacía</color>"
                    : $"{name}  ·  {GameState.CheckpointLabel(data.Checkpoint)}\n<size=20><color=#999>guardada el {data.savedAt}</color></size>";

                var row = UIKit.Rect("Slot" + slot, col);
                row.sizeDelta = new Vector2(1120, 110);
                var btn = UIKit.Button(row, "", () =>
                {
                    if (newGame)
                    {
                        if (data != null) Confirm($"¿Empezar de nuevo en \"{name}\"? Se pierde lo guardado ahí.", () => AskName(slot, true));
                        else AskName(slot, true);
                    }
                    else if (data != null) LoadSlot(slot);
                }, 110, 32);
                var brt = (RectTransform)btn.transform;
                brt.anchorMin = new Vector2(0, 0);
                brt.anchorMax = new Vector2(0.66f, 1);
                brt.offsetMin = brt.offsetMax = Vector2.zero;
                var t = UIKit.ButtonText(btn);
                t.text = label;
                t.supportRichText = true;
                if (!newGame && data == null) btn.interactable = false;

                if (data != null)
                {
                    var ren = UIKit.Button(row, "Cambiar nombre", () => AskName(slot, false, newGame), 110, 24);
                    var rrt = (RectTransform)ren.transform;
                    rrt.anchorMin = new Vector2(0.675f, 0);
                    rrt.anchorMax = new Vector2(0.86f, 1);
                    rrt.offsetMin = rrt.offsetMax = Vector2.zero;
                    var del = UIKit.Button(row, "Borrar", () => Confirm($"¿Borrar \"{name}\"? No se puede deshacer.", () =>
                    {
                        SaveSystem.Delete(slot);
                        OpenSlots(newGame);
                    }), 110, 24);
                    var drt = (RectTransform)del.transform;
                    drt.anchorMin = new Vector2(0.875f, 0);
                    drt.anchorMax = new Vector2(1f, 1);
                    drt.offsetMin = drt.offsetMax = Vector2.zero;
                }
            }
            var back = UIKit.Button(slotsPage.transform, "Volver", BuildMain);
            ((RectTransform)back.transform).anchoredPosition = new Vector2(0, -380);
            ShowOnly(slotsPage);
        }

        void Confirm(string question, System.Action yes)
        {
            if (confirmPage != null) Destroy(confirmPage);
            var previous = slotsPage;
            confirmPage = UIKit.Panel("Confirmar", canvas.transform, new Color(0, 0, 0, 0.96f)).gameObject;
            var q = UIKit.Label(confirmPage.transform, question, 36);
            q.rectTransform.sizeDelta = new Vector2(1200, 160);
            q.rectTransform.anchoredPosition = new Vector2(0, 120);
            var col = UIKit.Column("Botones", confirmPage.transform, new Vector2(480, 200), new Vector2(0, -60));
            UIKit.Button(col, "Sí", () => { Destroy(confirmPage); yes(); });
            UIKit.Button(col, "No", () => { Destroy(confirmPage); if (previous != null) previous.SetActive(true); });
            if (previous != null) previous.SetActive(false);
        }

        /// <summary>Pantalla para ponerle nombre a la partida (al empezarla, o después con "Cambiar nombre").</summary>
        void AskName(int slot, bool starting, bool backToNewGame = true)
        {
            if (namePage != null) Destroy(namePage);
            namePage = UIKit.Panel("Nombre", canvas.transform, new Color(0, 0, 0, 0.96f)).gameObject;
            var title = UIKit.Label(namePage.transform, starting ? "¿Cómo se llama esta partida?" : "Nuevo nombre", 44);
            title.rectTransform.sizeDelta = new Vector2(1200, 80);
            title.rectTransform.anchoredPosition = new Vector2(0, 190);
            var help = UIKit.Label(namePage.transform, starting ? "Escribí un nombre, o dejalo así y apretá Enter." : "Escribí y apretá Enter.", 26, TextAnchor.MiddleCenter, UIKit.DimText);
            help.rectTransform.sizeDelta = new Vector2(1200, 50);
            help.rectTransform.anchoredPosition = new Vector2(0, 130);
            string current = starting ? "Partida " + (slot + 1) : SaveSystem.NameOf(slot, SaveSystem.Load(slot));
            var box = NameBox.Create(namePage.transform, current, "Partida " + (slot + 1));
            ((RectTransform)box.transform).anchoredPosition = new Vector2(0, 30);
            box.Accepted = name =>
            {
                if (leaving) return;
                if (starting) { StartNew(slot, name); return; }
                SaveSystem.Rename(slot, name);
                OpenSlots(backToNewGame);
            };
            box.Cancelled = () => { if (!leaving) OpenSlots(backToNewGame); };
            var col = UIKit.Column("Botones", namePage.transform, new Vector2(480, 200), new Vector2(0, -160));
            UIKit.Button(col, starting ? "Empezar" : "Guardar", box.Accept);
            UIKit.Button(col, "Volver", () => box.Cancelled());
            ShowOnly(namePage);
        }

        void OpenOptions()
        {
            if (optionsPage != null) Destroy(optionsPage);
            optionsPage = OptionsPanel.Build(canvas.transform, BuildMain);
            ShowOnly(optionsPage);
        }

        void OpenCredits()
        {
            if (creditsPage != null) Destroy(creditsPage);
            creditsPage = UIKit.Panel("Creditos", canvas.transform, new Color(0, 0, 0, 0.95f)).gameObject;
            var t = UIKit.Label(creditsPage.transform, Credits.Text, 30);
            t.supportRichText = true;
            t.rectTransform.sizeDelta = new Vector2(1200, 700);
            t.rectTransform.anchoredPosition = new Vector2(0, 60);
            var back = UIKit.Button(creditsPage.transform, "Volver", BuildMain);
            ((RectTransform)back.transform).anchoredPosition = new Vector2(0, -420);
            ShowOnly(creditsPage);
        }

        void StartNew(int slot, string name)
        {
            if (leaving) return;
            leaving = true;
            GameState.Current = GameState.NewGame();
            GameState.Current.nombre = name;
            GameState.CurrentSlot = slot;
            GameState.PendingLoad = false;
            SaveSystem.Save(slot, GameState.Current);
            StartCoroutine(Go());
        }

        void LoadSlot(int slot)
        {
            if (leaving) return;
            var s = SaveSystem.Load(slot);
            if (s == null) return;
            leaving = true;
            GameState.Current = s;
            GameState.CurrentSlot = slot;
            GameState.PendingLoad = true;
            StartCoroutine(Go());
        }

        IEnumerator Go()
        {
            yield return ScreenFader.Instance.FadeTo(1f, 1f);
            SceneManager.LoadScene(GameScene);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    public static class Credits
    {
        public const string Text =
            "<size=44><b>Créditos</b></size>\n\n" +
            "Idea, historia y dirección\n<b>Joaquín</b>\n\n" +
            "Idea del guardia y el paquete de Mercado Libre\n<b>Tiago</b>\n\n" +
            "Voces\n<b>a grabar por el equipo</b>\n\n" +
            "Código\n<b>Claude</b>\n\n" +
            "<color=#888>Los personajes todavía son muñecos de prueba. Las voces son provisorias.</color>\n\n" +
            "<size=22><color=#888>Sonidos: Sonniss GameAudioGDC, VSCO 2 Community Edition y LibriVox. Modelos y texturas: Poly Haven, ambientCG y MakeHuman.\nVideos: Wikimedia Commons (Moomin1, Three orange kittens, Howling Husky Dog, Drilling a gear wheel, Red fox, Black cat, Préparation des brochettes). Todos CC0.</color></size>";
    }
}
