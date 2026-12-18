using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// El celular de Luis: Tab lo saca o lo guarda, F prende la linterna.
    /// Adentro se maneja con las flechitas: arriba y abajo para moverse, Enter para entrar o elegir, Retroceso para volver.
    /// También andan los atajos: 1 Tiago, 2 Abu, 3 videos. Si no se toca nada, los chats y los videos pasan solos.
    /// La pantalla se arma por código sobre el canvas "Pantalla_UI" del celular.
    /// </summary>
    public class PhoneController : MonoBehaviour
    {
        public enum Page { Bloqueo, ChatTiago, ChatAbu, Videos }

        [Header("Partes del celular")]
        public Transform phone;
        public Light flashlight;
        public Light screenGlow;

        [Header("Posiciones (relativas a la cámara)")]
        [Tooltip("Mirando la pantalla: bien cerca, para leer.")]
        public Vector3 readingPosition = new Vector3(0.036f, -0.012f, 0.138f);
        public Vector3 readingEuler = new Vector3(-3f, 4f, 0f);
        [Tooltip("Caminando o alumbrando con la linterna: más lejos, para ver por dónde va.")]
        public Vector3 raisedPosition = new Vector3(0.125f, -0.095f, 0.28f);
        public Vector3 raisedEuler = new Vector3(-8f, -6f, 0f);
        public Vector3 loweredPosition = new Vector3(0.16f, -0.45f, 0.25f);
        public Vector3 loweredEuler = new Vector3(40f, -6f, 0f);
        [Tooltip("Acostado va a la izquierda, así se ve la puerta por el costado.")]
        public Vector3 lyingPosition = new Vector3(-0.034f, -0.014f, 0.142f);
        public float moveSpeed = 7f;

        [Header("Batería")]
        [Range(0, 100)] public float battery = 64f;
        public float drainPerMinute = 0.5f;
        public float flashlightDrainMultiplier = 3f;

        public string dateLabel = "domingo, 14 de diciembre";

        public bool IsRaised { get; private set; }
        public bool FlashlightOn => flashlight != null && flashlight.enabled;
        public Page CurrentPage { get; private set; } = Page.Bloqueo;
        /// <summary>Si Luis tiene el celular encima. Si no, Tab no hace nada.</summary>
        public bool HasPhone { get; set; } = true;
        public string NoPhoneThought { get; set; } = "Lo dejé en la mesa de luz.";
        public bool Wifi { get; set; } = true;
        /// <summary>Segundos seguidos mirando videos.</summary>
        public float VideoSeconds { get; private set; }
        /// <summary>Segundos totales con el celular en la mano (desde el último Reset).</summary>
        public float RaisedSeconds { get; private set; }
        public PhoneClips Clips { get; private set; }

        /// <summary>Elección del audio de Abu: true = reproducir.</summary>
        public event Action<bool> AbuAudioChoice;
        public bool AbuChoicePending
        {
            get => abuPending;
            set { abuPending = value; pageSince = Time.time; choice = 0; dirty = true; }
        }
        /// <summary>Cuánto va del audio de Abu (0 a 1). Negativo = no está sonando.</summary>
        public float AudioProgress { get; set; } = -1f;

        bool abuPending;
        float pageSince; // cuándo se abrió la página: un doble toque de "2" no tiene que elegir "no reproducir"
        bool ChoiceReady => Time.time - pageSince > 1.2f;

        // ---- Lo que hay en los chats
        class Msg { public string from, text, time; }
        const string OldDate = "#fecha", Sticker = "[Sticker", Audio = "[Audio";
        readonly List<Msg> tiago = new(), abu = new();
        int unreadTiago, unreadAbu;
        bool tiagoTyping;
        string notification = "";
        float notifTimer;

        // ---- Lo que Luis está por contestar
        string[] replies;
        int choice;
        float replyUntil, replyTotal;
        bool replySent;

        PlayerController player;
        float blend, near, navigatedAt = -99f;
        int selected;

        // ---- Pantalla
        const float W = 660f, H = 1420f, ListTop = 500f, ListBottom = -500f;
        static readonly Color Back = new(0.045f, 0.05f, 0.065f), Panel = new(0.1f, 0.112f, 0.14f), Mine = new(0.09f, 0.36f, 0.33f), Theirs = new(0.17f, 0.19f, 0.235f), Accent = new(0.35f, 0.85f, 0.7f), Dim = new(1, 1, 1, 0.55f);
        RectTransform screenRoot, homePage, chatPage, videoPage, content, choiceBar;
        Text clockSmall, percent, bigClock, date, notifText, chatName, chatState, footer, hint;
        Image wifiIcon, batteryFill, notifCard, chatAvatar, replyTimer;
        readonly Image[] rows = new Image[4], badges = new Image[4], choiceBoxes = new Image[2];
        readonly Text[] rowSub = new Text[4], badgeText = new Text[4], choiceText = new Text[2];
        readonly List<Image> wave = new();
        Text typingText;
        bool dirty = true;
        float scroll, scrollMax, contentHeight;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            BuildScreen();
        }

        void Start()
        {
            IsRaised = false;
            blend = 0f;
            if (flashlight != null) flashlight.enabled = false;
            ApplyPose();
            phone.gameObject.SetActive(false);
        }

        // =====================================================================
        // Armado de la pantalla
        // =====================================================================

        void BuildScreen()
        {
            var canvasT = phone.Find("Pantalla_UI");
            if (canvasT == null) return;
            foreach (Transform c in canvasT) Destroy(c.gameObject);
            screenRoot = (RectTransform)canvasT;
            screenRoot.gameObject.AddComponent<RectMask2D>();

            BuildHome();
            BuildChat();
            videoPage = NewPage("Videos");
            Clips = gameObject.AddComponent<PhoneClips>();
            Clips.Build(videoPage, phone);

            // Barra de arriba: hora, wifi y batería (siempre visible)
            var bar = UIKit.Rect("Barra", screenRoot);
            bar.sizeDelta = new Vector2(W, 70);
            bar.anchoredPosition = new Vector2(0, H / 2 - 48);
            clockSmall = PhoneArt.Txt(bar, "", 34, new Vector2(-215, 0), new Vector2(160, 50), TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            wifiIcon = PhoneArt.Img(bar, "Wifi", PhoneArt.Wifi, Color.white, new Vector2(96, 2), new Vector2(38, 38));
            percent = PhoneArt.Txt(bar, "", 30, new Vector2(170, 0), new Vector2(90, 50), TextAnchor.MiddleRight, Color.white);
            PhoneArt.Img(bar, "Bateria_Borde", PhoneArt.Rounded, new Color(1, 1, 1, 0.35f), new Vector2(256, 0), new Vector2(64, 32));
            batteryFill = PhoneArt.Img(bar, "Bateria", null, Color.white, new Vector2(230, 0), new Vector2(52, 20));
            batteryFill.rectTransform.pivot = new Vector2(0, 0.5f);

            // Ayuda de abajo: qué teclas se pueden usar acá
            footer = PhoneArt.Txt(screenRoot, "", 31, new Vector2(0, -H / 2 + 52), new Vector2(W - 30, 80), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.75f));
            ShowPage(Page.Bloqueo);
        }

        RectTransform NewPage(string name)
        {
            var rt = UIKit.Rect(name, screenRoot);
            rt.sizeDelta = new Vector2(W, H);
            return rt;
        }

        void BuildHome()
        {
            homePage = NewPage("Inicio");
            // Fondo azul noche con una luna
            for (int i = 0; i < 8; i++)
                PhoneArt.Img(homePage, "Fondo", null, Color.Lerp(new Color(0.02f, 0.03f, 0.07f), new Color(0.09f, 0.13f, 0.24f), i / 7f), new Vector2(0, H / 2 - (i + 0.5f) * H / 8f), new Vector2(W, H / 8f + 1f));
            PhoneArt.Img(homePage, "Luna", PhoneArt.Circle, new Color(0.9f, 0.92f, 1f, 0.16f), new Vector2(225, 520), new Vector2(150, 150));
            bigClock = PhoneArt.Txt(homePage, "", 168, new Vector2(0, 430), new Vector2(W, 190), TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            date = PhoneArt.Txt(homePage, "", 40, new Vector2(0, 318), new Vector2(W, 60), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.8f));

            notifCard = PhoneArt.Img(homePage, "Aviso", PhoneArt.Rounded, new Color(1, 1, 1, 0.14f), new Vector2(0, 190), new Vector2(W - 60, 150));
            notifText = PhoneArt.Txt(notifCard.transform, "", 36, Vector2.zero, new Vector2(W - 120, 130), TextAnchor.MiddleLeft, Color.white);
            notifText.verticalOverflow = VerticalWrapMode.Truncate;

            (string, Color, Sprite)[] apps = { ("Tiago", new(0.85f, 0.5f, 0.2f), null), ("Abu", new(0.35f, 0.5f, 0.8f), null), ("Clips", new(0.85f, 0.15f, 0.35f), PhoneArt.Play), ("Linterna", new(0.75f, 0.7f, 0.35f), PhoneArt.Torch) };
            for (int i = 0; i < 4; i++)
            {
                var (title, color, icon) = apps[i];
                rows[i] = PhoneArt.Img(homePage, "Fila_" + title, PhoneArt.Rounded, Panel, new Vector2(0, 20 - i * 152), new Vector2(W - 50, 138));
                var t = rows[i].transform;
                var circle = PhoneArt.Img(t, "Icono", PhoneArt.Circle, color, new Vector2(-240, 0), new Vector2(96, 96));
                if (icon != null) PhoneArt.Img(circle.transform, "Dibujo", icon, Color.white, Vector2.zero, new Vector2(56, 56));
                else PhoneArt.Txt(circle.transform, title.Substring(0, 1), 56, Vector2.zero, new Vector2(96, 96), TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
                PhoneArt.Txt(t, title, 46, new Vector2(60, 26), new Vector2(440, 56), TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
                rowSub[i] = PhoneArt.Txt(t, "", 33, new Vector2(40, -28), new Vector2(400, 44), TextAnchor.MiddleLeft, Dim);
                rowSub[i].verticalOverflow = VerticalWrapMode.Truncate;
                badges[i] = PhoneArt.Img(t, "Globito", PhoneArt.Circle, Accent, new Vector2(258, 0), new Vector2(54, 54));
                badgeText[i] = PhoneArt.Txt(badges[i].transform, "", 34, Vector2.zero, new Vector2(54, 54), TextAnchor.MiddleCenter, Color.black, FontStyle.Bold);
            }
        }

        void BuildChat()
        {
            chatPage = NewPage("Chat");
            PhoneArt.Img(chatPage, "Fondo", null, Back, Vector2.zero, new Vector2(W, H));
            // Zona de mensajes, recortada
            var view = UIKit.Rect("Mensajes", chatPage);
            view.anchoredPosition = new Vector2(0, (ListTop + ListBottom) / 2);
            view.sizeDelta = new Vector2(W, ListTop - ListBottom);
            view.gameObject.AddComponent<RectMask2D>();
            content = UIKit.Rect("Contenido", view);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(W, 100);
            // Arriba: quién es
            PhoneArt.Img(chatPage, "Cabecera", null, Panel, new Vector2(0, 572), new Vector2(W, 144));
            chatAvatar = PhoneArt.Img(chatPage, "Foto", PhoneArt.Circle, Color.white, new Vector2(-255, 562), new Vector2(88, 88));
            PhoneArt.Txt(chatAvatar.transform, "", 50, Vector2.zero, new Vector2(88, 88), TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            chatName = PhoneArt.Txt(chatPage, "", 48, new Vector2(50, 584), new Vector2(480, 58), TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            chatState = PhoneArt.Txt(chatPage, "", 32, new Vector2(50, 536), new Vector2(480, 44), TextAnchor.MiddleLeft, Dim);
            // Abajo: lo que se puede contestar
            choiceBar = UIKit.Rect("Respuestas", chatPage);
            choiceBar.sizeDelta = new Vector2(W, 200);
            choiceBar.anchoredPosition = new Vector2(0, -530);
            PhoneArt.Img(choiceBar, "Fondo", null, Panel, new Vector2(0, -40), new Vector2(W, 320));
            hint = PhoneArt.Txt(choiceBar, "", 31, new Vector2(0, 94), new Vector2(W - 40, 44), TextAnchor.MiddleCenter, Accent);
            replyTimer = PhoneArt.Img(choiceBar, "Tiempo", null, Accent, new Vector2(0, 118), new Vector2(W, 4));
            for (int i = 0; i < 2; i++)
            {
                choiceBoxes[i] = PhoneArt.Img(choiceBar, "Opcion_" + i, PhoneArt.Rounded, Theirs, new Vector2(i == 0 ? -160 : 160, -4), new Vector2(304, 140));
                choiceText[i] = PhoneArt.Txt(choiceBoxes[i].transform, "", 36, Vector2.zero, new Vector2(280, 130), TextAnchor.MiddleCenter, Color.white);
            }
        }

        // =====================================================================
        // Mensajes
        // =====================================================================

        void RebuildChat()
        {
            dirty = false;
            wave.Clear();
            typingText = null;
            foreach (Transform c in content) Destroy(c.gameObject);
            bool isAbu = CurrentPage == Page.ChatAbu;
            float y = -24f;
            foreach (var msg in isAbu ? abu : tiago)
            {
                if (msg.from == OldDate)
                {
                    var pill = PhoneArt.Img(content, "Fecha", PhoneArt.Rounded, new Color(1, 1, 1, 0.1f), Vector2.zero, new Vector2(270, 52));
                    Top(pill.rectTransform, 0, y);
                    PhoneArt.Txt(pill.transform, msg.text, 30, Vector2.zero, new Vector2(270, 52), TextAnchor.MiddleCenter, Dim);
                    y -= 74f;
                    continue;
                }
                bool mine = msg.from == "Luis";
                if (msg.text.StartsWith(Sticker))
                {
                    var s = PhoneArt.Img(content, "Sticker", PhoneArt.Thumb, new Color(1f, 0.78f, 0.25f), Vector2.zero, new Vector2(170, 170));
                    Top(s.rectTransform, mine ? 215 : -215, y);
                    y -= 190f;
                    continue;
                }
                bool audio = msg.text.StartsWith(Audio);
                const float pad = 26f, maxText = 440f;
                var bubble = PhoneArt.Img(content, "Globo", PhoneArt.Rounded, mine ? Mine : Theirs, Vector2.zero, Vector2.one * 100f);
                float w, h;
                if (audio) { w = 500f; h = 128f; BuildWave(bubble.transform, msg.text); }
                else
                {
                    var t = PhoneArt.Txt(bubble.transform, msg.text, 44, Vector2.zero, new Vector2(maxText, 60), TextAnchor.UpperLeft, Color.white);
                    float tw = Mathf.Min(maxText, t.preferredWidth + 2f);
                    t.rectTransform.sizeDelta = new Vector2(tw, 60);
                    float th = t.preferredHeight;
                    t.rectTransform.sizeDelta = new Vector2(tw, th);
                    w = Mathf.Max(tw, 110f) + pad * 2f;
                    h = th + 62f;
                    t.rectTransform.anchoredPosition = new Vector2(-(w - pad * 2f - tw) / 2f, 14f);
                }
                bubble.rectTransform.sizeDelta = new Vector2(w, h);
                Top(bubble.rectTransform, mine ? W / 2 - 22 - w / 2 : -W / 2 + 22 + w / 2, y);
                PhoneArt.Txt(bubble.transform, msg.time, 26, new Vector2(0, -h / 2 + 24), new Vector2(w - pad * 2f, 32), TextAnchor.MiddleRight, Dim);
                y -= h + 16f;
            }
            if (!isAbu && tiagoTyping)
            {
                var b = PhoneArt.Img(content, "Escribiendo", PhoneArt.Rounded, Theirs, Vector2.zero, new Vector2(140, 84));
                Top(b.rectTransform, -W / 2 + 92, y);
                typingText = PhoneArt.Txt(b.transform, "...", 60, new Vector2(0, 14), new Vector2(140, 84), TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
                y -= 100f;
            }
            contentHeight = -y + 10f;
            content.sizeDelta = new Vector2(W, contentHeight);
        }

        static void Top(RectTransform rt, float x, float y)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
        }

        void BuildWave(Transform bubble, string text)
        {
            var circle = PhoneArt.Img(bubble, "Boton", PhoneArt.Circle, Accent, new Vector2(-196, 6), new Vector2(74, 74));
            PhoneArt.Img(circle.transform, "Play", PhoneArt.Play, Color.black, new Vector2(3, 0), new Vector2(42, 42));
            for (int i = 0; i < 34; i++)
            {
                float k = Mathf.Abs(Mathf.Sin(i * 0.9f) * 0.6f + Mathf.Sin(i * 2.3f + 1f) * 0.4f);
                wave.Add(PhoneArt.Img(bubble, "Onda", null, Dim, new Vector2(-134 + i * 10.6f, 10), new Vector2(5, 12 + 50 * k)));
            }
            PhoneArt.Txt(bubble, text.Replace(Audio, "").Trim(' ', ']'), 26, new Vector2(-104, -42), new Vector2(120, 32), TextAnchor.MiddleLeft, Dim);
        }

        // =====================================================================
        // Para la historia
        // =====================================================================

        string Clock => NightClock.Instance != null ? NightClock.Instance.Formatted : "--:--";

        public void AddMessage(bool fromTiagoChat, string from, string text, bool ping = true)
        {
            (fromTiagoChat ? tiago : abu).Add(new Msg { from = from, text = text, time = ping ? Clock : "21:4" + Mathf.Min(9, tiago.Count) });
            if (fromTiagoChat && from != "Luis") tiagoTyping = false;
            dirty = true;
            scroll = 0f;
            bool reading = IsRaised && CurrentPage == (fromTiagoChat ? Page.ChatTiago : Page.ChatAbu);
            if (from == "Luis") { if (ping && reading) GameAudio.PlayAt(SynthSounds.Get("click"), phone.position, SoundCategory.Efectos, 0.25f, 1f, 1.6f); return; }
            if (reading) { if (ping) GameAudio.PlayAt(SynthSounds.Get("notificacion"), phone.position, SoundCategory.Efectos, 0.25f, 1f, 1.2f); return; }
            if (fromTiagoChat) unreadTiago++; else unreadAbu++;
            if (!ping || !HasPhone) return;
            notification = "<b>" + from + "</b>\n" + text;
            notifTimer = 9f;
            GameAudio.PlayAt(SynthSounds.Get("vibra"), phone.position, SoundCategory.Efectos, 0.5f);
            GameAudio.PlayAt(SynthSounds.Get("notificacion"), phone.position, SoundCategory.Efectos, 0.5f);
        }

        /// <summary>Un mensaje viejo: no suena ni avisa, y lleva arriba de cuándo es (o null si es del mismo día que el anterior).</summary>
        public void AddOld(bool fromTiagoChat, string from, string text, string when)
        {
            var list = fromTiagoChat ? tiago : abu;
            if (!string.IsNullOrEmpty(when)) list.Add(new Msg { from = OldDate, text = when });
            list.Add(new Msg { from = from, text = text, time = "18:2" + Mathf.Min(9, list.Count) });
            dirty = true;
        }

        /// <summary>Tiago está escribiendo: aparecen los puntitos.</summary>
        public void TiagoTyping(bool on) { tiagoTyping = on; dirty = true; }

        /// <summary>
        /// Luis contesta: aparecen dos respuestas y el jugador elige con las flechitas. Si no elige (o no está mirando),
        /// después de unos segundos se manda sola la que está marcada.
        /// </summary>
        public IEnumerator Reply(float seconds, params string[] options)
        {
            replies = options;
            choice = 0;
            replySent = false;
            replyTotal = seconds;
            replyUntil = Time.time + seconds;
            while (!replySent && Time.time < replyUntil) yield return null;
            string text = options[Mathf.Clamp(choice, 0, options.Length - 1)];
            replies = null;
            AddMessage(true, "Luis", text);
        }

        public void ClearChats()
        {
            tiago.Clear();
            abu.Clear();
            unreadAbu = unreadTiago = 0;
            replies = null;
            tiagoTyping = false;
            notifTimer = 0f;
            AudioProgress = -1f;
            Clips.StopLive();
            dirty = true;
        }

        public void SetBattery(float pct) => battery = pct;

        /// <summary>Lo levanta o lo baja desde la historia (por ejemplo, para mirar la hora).</summary>
        public void ShowBriefly(bool raised)
        {
            if (raised) { ShowPage(Page.Bloqueo); navigatedAt = Time.time; }
            SetRaised(raised);
        }

        public void ForceLower() => SetRaised(false);

        public void ResetCounters()
        {
            RaisedSeconds = 0f;
            VideoSeconds = 0f;
        }

        // =====================================================================
        // Cada cuadro
        // =====================================================================

        void ShowPage(Page p)
        {
            if (p != CurrentPage) { pageSince = Time.time; scroll = 0f; if (Clips != null) Clips.StopLive(); }
            CurrentPage = p;
            navigatedAt = Time.time;
            if (homePage == null) return;
            homePage.gameObject.SetActive(p == Page.Bloqueo);
            chatPage.gameObject.SetActive(p == Page.ChatTiago || p == Page.ChatAbu);
            videoPage.gameObject.SetActive(p == Page.Videos);
            if (p == Page.ChatTiago) unreadTiago = 0;
            if (p == Page.ChatAbu) unreadAbu = 0;
            dirty = true;
            VideoSeconds = 0f;
        }

        void Update()
        {
            if (PauseMenu.IsPaused) return;
            bool canUse = (Inp.Robot || Keyboard.current != null) && Inp.CursorOk && (player == null || !player.InputLocked);
            if (canUse)
            {
                if (Inp.Down(Key.Tab))
                {
                    if (!HasPhone && !IsRaised) Subtitles.Comment(NoPhoneThought);
                    else { SetRaised(!IsRaised); navigatedAt = Time.time; }
                }
                if (Inp.Down(Key.F) && HasPhone) ToggleTorch();
                if (IsRaised)
                {
                    // El pulgar acompaña cada tecla
                    if (Inp.Down(Key.UpArrow)) PulgarMano.Tap(Vector2.up);
                    else if (Inp.Down(Key.DownArrow)) PulgarMano.Tap(Vector2.down);
                    else if (Inp.Down(Key.LeftArrow)) PulgarMano.Tap(Vector2.left);
                    else if (Inp.Down(Key.RightArrow)) PulgarMano.Tap(Vector2.right);
                    else if (Inp.Down(Key.Enter) || Inp.Down(Key.NumpadEnter) || Inp.Down(Key.Backspace) || Inp.Down(Key.Digit1) || Inp.Down(Key.Digit2) || Inp.Down(Key.Digit3) || Inp.Down(Key.F)) PulgarMano.Tap(Vector2.zero);
                    HandleKeys();
                }
            }

            blend = Mathf.MoveTowards(blend, IsRaised ? 1f : 0f, Time.deltaTime * moveSpeed * 0.5f);
            // De cerca para leer; si camina o la está usando de linterna, se aleja sola
            bool walking = player != null && player.IsPushing && !player.IsLying;
            bool read = !walking && (CurrentPage != Page.Bloqueo || Time.time < navigatedAt + 6f) || player != null && player.IsLying;
            near = Mathf.MoveTowards(near, read ? 1f : 0f, Time.deltaTime * 2.6f);
            ApplyPose();
            if (!IsRaised && blend <= 0f && phone.gameObject.activeSelf) phone.gameObject.SetActive(false);

            if (IsRaised) RaisedSeconds += Time.deltaTime;
            bool clips = IsRaised && CurrentPage == Page.Videos && battery > 0;
            if (clips && Wifi) VideoSeconds += Time.deltaTime;
            if (Clips != null) { Clips.Wifi = Wifi; Clips.Tick(clips, canUse); }
            if (notifTimer > 0) notifTimer -= Time.deltaTime;

            UpdateBattery();
            UpdateScreen();
        }

        void ToggleTorch()
        {
            if (!IsRaised) SetRaised(true);
            if (battery <= 0f) return;
            flashlight.enabled = !flashlight.enabled;
            if (flashlight.enabled) navigatedAt = -99f; // la baja para ver por dónde va
            GameAudio.PlayAt(SynthSounds.Get("click"), phone.position, SoundCategory.Efectos, 0.3f, 1f, 1.5f);
        }

        void Tick() => GameAudio.PlayAt(SynthSounds.Get("click"), phone.position, SoundCategory.Efectos, 0.16f, 1f, 1.9f);

        void HandleKeys()
        {
            bool enter = Inp.Down(Key.Enter) || Inp.Down(Key.NumpadEnter);
            bool one = Inp.Down(Key.Digit1) || Inp.Down(Key.Numpad1), two = Inp.Down(Key.Digit2) || Inp.Down(Key.Numpad2), three = Inp.Down(Key.Digit3) || Inp.Down(Key.Numpad3);
            bool back = Inp.Down(Key.Backspace);
            int side = (Inp.Down(Key.RightArrow) ? 1 : 0) - (Inp.Down(Key.LeftArrow) ? 1 : 0);

            if (AbuChoicePending && CurrentPage == Page.ChatAbu)
            {
                if (back) { ShowPage(Page.Bloqueo); return; }
                if (!ChoiceReady) return;
                if (side != 0) { choice = side > 0 ? 1 : 0; Tick(); }
                if (one || two) choice = two ? 1 : 0;
                if (one || two || enter) { AbuChoicePending = false; AbuAudioChoice?.Invoke(choice == 0); }
                return;
            }
            if (replies != null && CurrentPage == Page.ChatTiago)
            {
                if (side != 0) { choice = Mathf.Clamp(side > 0 ? 1 : 0, 0, replies.Length - 1); Tick(); }
                if (enter) { replySent = true; return; }
            }
            if (one) { ShowPage(Page.ChatTiago); Tick(); }
            else if (two) { ShowPage(Page.ChatAbu); Tick(); }
            else if (three) { ShowPage(Page.Videos); Tick(); }
            else if (back && CurrentPage != Page.Bloqueo) { ShowPage(Page.Bloqueo); Tick(); }
            else if (CurrentPage == Page.Bloqueo)
            {
                int d = (Inp.Down(Key.DownArrow) ? 1 : 0) - (Inp.Down(Key.UpArrow) ? 1 : 0);
                if (d != 0) { selected = (selected + d + 4) % 4; navigatedAt = Time.time; Tick(); }
                if (enter || side > 0)
                {
                    if (selected == 3) ToggleTorch();
                    else { ShowPage((Page)(selected + 1)); Tick(); }
                }
            }
            else if (CurrentPage != Page.Videos)
            {
                // Las flechas suben por la charla
                float v = (Inp.Held(Key.UpArrow) ? 1f : 0f) - (Inp.Held(Key.DownArrow) ? 1f : 0f);
                scroll = Mathf.Clamp(scroll + v * 900f * Time.deltaTime, 0f, scrollMax);
            }
        }

        void SetRaised(bool raised)
        {
            IsRaised = raised;
            if (raised) phone.gameObject.SetActive(true);
            else
            {
                if (flashlight != null) flashlight.enabled = false;
                if (Clips != null) Clips.StopLive();
            }
        }

        void ApplyPose()
        {
            float t = Mathf.SmoothStep(0f, 1f, blend), n = Mathf.SmoothStep(0f, 1f, near);
            bool lying = player != null && player.IsLying;
            Vector3 up = lying ? lyingPosition : Vector3.Lerp(raisedPosition, readingPosition, n);
            Quaternion rot = lying ? Quaternion.Euler(-3f, -6f, 0f) : Quaternion.Slerp(Quaternion.Euler(raisedEuler), Quaternion.Euler(readingEuler), n);
            // El pulso: nadie tiene la mano quieta
            float s = Time.time;
            up += new Vector3(Mathf.Sin(s * 0.9f), Mathf.Sin(s * 1.3f + 1f), 0f) * 0.0009f;
            // Con miedo le tiembla la mano
            float fear = Sobresalto.Angustia;
            up += new Vector3(Mathf.PerlinNoise(s * 11f, 3f) - 0.5f, Mathf.PerlinNoise(5f, s * 11f) - 0.5f, 0f) * (0.006f * fear);
            phone.localPosition = Vector3.Lerp(loweredPosition, up, t);
            phone.localRotation = Quaternion.Slerp(Quaternion.Euler(loweredEuler), rot, t);
        }

        void UpdateBattery()
        {
            if (!IsRaised) return;
            float rate = drainPerMinute * (FlashlightOn ? flashlightDrainMultiplier : 1f);
            battery = Mathf.Max(0f, battery - rate * Time.deltaTime / 60f);
            if (battery <= 0f && flashlight != null) flashlight.enabled = false;
        }

        void UpdateScreen()
        {
            if (!phone.gameObject.activeSelf || screenRoot == null) return;
            bool dead = battery <= 0f;
            screenRoot.gameObject.SetActive(!dead);
            if (screenGlow != null) screenGlow.enabled = !dead;
            if (dead) return;

            int pct = Mathf.CeilToInt(battery);
            clockSmall.text = Clock;
            percent.text = pct + "%";
            wifiIcon.color = Wifi ? Color.white : new Color(1f, 0.35f, 0.35f, 0.5f);
            batteryFill.color = pct <= 15 ? new Color(1f, 0.3f, 0.3f) : Color.white;
            batteryFill.rectTransform.sizeDelta = new Vector2(52f * battery / 100f, 20);

            if (CurrentPage == Page.Bloqueo) UpdateHome();
            else if (CurrentPage == Page.Videos) footer.text = Clips.LiveOn ? "" : Wifi ? "Flechas: pasar     Enter: me gusta" : "Retroceso: volver";
            else UpdateChat();
        }

        void UpdateHome()
        {
            bigClock.text = Clock;
            date.text = dateLabel;
            bool show = notifTimer > 0 && !string.IsNullOrEmpty(notification);
            notifCard.gameObject.SetActive(show);
            if (show) notifText.text = notification;
            for (int i = 0; i < 4; i++)
            {
                bool on = i == selected;
                rows[i].color = on ? new Color(0.2f, 0.42f, 0.4f) : Panel;
                rows[i].rectTransform.localScale = Vector3.one * (on ? 1.02f : 1f);
                int unread = i == 0 ? unreadTiago : i == 1 ? unreadAbu : 0;
                badges[i].gameObject.SetActive(unread > 0);
                badgeText[i].text = unread.ToString();
            }
            rowSub[0].text = tiagoTyping ? "<color=#59d9b3>escribiendo...</color>" : Last(tiago);
            rowSub[1].text = Last(abu);
            rowSub[2].text = Wifi ? "Videos para vos" : "Sin conexión";
            rowSub[3].text = FlashlightOn ? "Prendida" : "Apagada";
            footer.text = "Flechas: elegir     Enter: abrir\nTab: guardar     F: linterna";
        }

        static string Last(List<Msg> list)
        {
            if (list.Count == 0) return "";
            var msg = list[^1];
            string t = msg.text.StartsWith(Audio) ? "Audio " + msg.text.Replace(Audio, "").Trim(' ', ']') : msg.text.StartsWith(Sticker) ? "Sticker" : msg.text;
            t = (msg.from == "Luis" ? "Vos: " : "") + t;
            return t.Length > 25 ? t.Substring(0, 24) + "..." : t;
        }

        void UpdateChat()
        {
            bool isAbu = CurrentPage == Page.ChatAbu;
            if (dirty) RebuildChat();
            chatName.text = isAbu ? "Abu" : "Tiago";
            chatAvatar.color = isAbu ? new Color(0.35f, 0.5f, 0.8f) : new Color(0.85f, 0.5f, 0.2f);
            chatAvatar.GetComponentInChildren<Text>().text = isAbu ? "A" : "T";
            chatState.text = isAbu ? "últ. vez hace 2 meses" : !Wifi ? "sin conexión" : tiagoTyping ? "<color=#59d9b3>escribiendo...</color>" : "en línea";
            if (typingText != null) typingText.text = new string('.', 1 + (int)(Time.time * 3f) % 3);

            bool ask = isAbu ? AbuChoicePending && ChoiceReady : replies != null;
            choiceBar.gameObject.SetActive(ask);
            if (ask)
            {
                string[] options = isAbu ? new[] { "Reproducir", "No reproducir" } : replies;
                for (int i = 0; i < 2; i++)
                {
                    choiceBoxes[i].gameObject.SetActive(i < options.Length);
                    if (i >= options.Length) continue;
                    choiceText[i].text = options[i];
                    choiceBoxes[i].color = i == choice ? new Color(0.12f, 0.5f, 0.45f) : Theirs;
                    choiceBoxes[i].rectTransform.localScale = Vector3.one * (i == choice ? 1.03f : 0.97f);
                }
                hint.text = isAbu ? "¿Escuchar el audio?" : "Contestar";
                replyTimer.enabled = !isAbu;
                replyTimer.rectTransform.sizeDelta = new Vector2(W * Mathf.Clamp01((replyUntil - Time.time) / Mathf.Max(0.1f, replyTotal)), 4);
            }
            footer.text = ask ? "Flechas: elegir     Enter: " + (isAbu ? "confirmar" : "mandar") : "Flechas: subir y bajar     Retroceso: volver";

            for (int i = 0; i < wave.Count; i++) if (wave[i] != null) wave[i].color = AudioProgress >= 0f && i <= AudioProgress * wave.Count ? Accent : Dim;

            // Los mensajes se apoyan abajo, arriba de las respuestas. Solos van siempre al último
            float bottom = ask ? 100f : 0f, view = ListTop - ListBottom;
            scrollMax = Mathf.Max(0f, contentHeight + bottom - view);
            scroll = Mathf.Min(scroll, scrollMax);
            float target = scrollMax - scroll;
            var at = content.anchoredPosition;
            content.anchoredPosition = new Vector2(0, Mathf.Lerp(at.y, target, 1f - Mathf.Exp(-12f * Time.deltaTime)));
        }
    }
}
