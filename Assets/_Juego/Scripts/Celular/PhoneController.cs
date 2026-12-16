using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// El celular de Luis: Tab lo saca o lo guarda, F prende la linterna.
    /// Con el celular en la mano: 1 chat con Tiago, 2 chat con Abu, 3 videos, Retroceso vuelve.
    /// La pantalla se arma por código sobre el canvas "Pantalla_UI" del celular.
    /// </summary>
    public class PhoneController : MonoBehaviour
    {
        public enum Page { Bloqueo, ChatTiago, ChatAbu, Videos }

        [Header("Partes del celular")]
        public Transform phone;
        public Light flashlight;
        public Light screenGlow;

        [Header("Pantalla (prototipo viejo; si están vacíos se crean solos)")]
        public Text timeText;
        public Text dateText;
        public Text batteryText;
        public Text flashlightText;

        [Header("Posiciones (relativas a la cámara)")]
        public Vector3 raisedPosition = new Vector3(0.11f, -0.09f, 0.3f);
        public Vector3 raisedEuler = new Vector3(-8f, -6f, 0f);
        public Vector3 loweredPosition = new Vector3(0.16f, -0.45f, 0.25f);
        public Vector3 loweredEuler = new Vector3(40f, -6f, 0f);
        [Tooltip("Acostado el celular queda más abajo para que se vea la puerta detrás.")]
        public Vector3 lyingRaisedPosition = new Vector3(0.13f, -0.13f, 0.3f);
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

        /// <summary>Elección del audio de Abu: true = reproducir.</summary>
        public event Action<bool> AbuAudioChoice;
        public bool AbuChoicePending
        {
            get => abuPending;
            set { abuPending = value; pageSince = Time.time; }
        }
        bool abuPending;
        float pageSince; // cuándo se abrió la página: un doble toque de "2" no tiene que elegir "no reproducir"
        bool ChoiceReady => Time.time - pageSince > 1.2f;

        PlayerController player;
        float blend;
        RectTransform screenRoot;
        Text lockTime, lockDate, statusBar, footer, chatTitle, chatBody, notif;
        RectTransform lockPage, chatPage, videoPage;
        Image[] videoBlocks;
        AudioSource videoAudio;
        readonly List<(string from, string text)> tiago = new();
        readonly List<(string from, string text)> abu = new();
        int unreadTiago, unreadAbu;
        string notification = "";
        float notifTimer;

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

        // ---------- Pantalla ----------

        void BuildScreen()
        {
            var canvasT = phone.Find("Pantalla_UI");
            if (canvasT == null) return;
            // Borramos los textos viejos del prototipo: armamos todo de nuevo
            foreach (Transform c in canvasT) Destroy(c.gameObject);
            timeText = dateText = batteryText = flashlightText = null;

            screenRoot = (RectTransform)canvasT;
            statusBar = Txt(screenRoot, 34, new Vector2(0, 665), new Vector2(620, 50), TextAnchor.MiddleRight);
            footer = Txt(screenRoot, 30, new Vector2(0, -650), new Vector2(620, 100), TextAnchor.MiddleCenter);
            footer.color = new Color(1, 1, 1, 0.6f);

            lockPage = Page_("Bloqueo");
            lockTime = Txt(lockPage, 200, new Vector2(0, 380), new Vector2(640, 260), TextAnchor.MiddleCenter, FontStyle.Bold);
            lockDate = Txt(lockPage, 42, new Vector2(0, 230), new Vector2(640, 60), TextAnchor.MiddleCenter);
            notif = Txt(lockPage, 32, new Vector2(0, -40), new Vector2(600, 260), TextAnchor.UpperLeft);

            chatPage = Page_("Chat");
            chatTitle = Txt(chatPage, 44, new Vector2(0, 560), new Vector2(620, 70), TextAnchor.MiddleLeft, FontStyle.Bold);
            chatBody = Txt(chatPage, 30, new Vector2(0, -20), new Vector2(600, 1050), TextAnchor.LowerLeft);
            chatBody.supportRichText = true;

            videoPage = Page_("Videos");
            videoBlocks = new Image[6];
            for (int i = 0; i < videoBlocks.Length; i++)
            {
                var rt = UIKit.Rect("Bloque" + i, videoPage);
                rt.sizeDelta = new Vector2(160, 160);
                videoBlocks[i] = rt.gameObject.AddComponent<Image>();
            }
            var vt = Txt(videoPage, 30, new Vector2(0, -420), new Vector2(600, 120), TextAnchor.MiddleCenter);
            vt.name = "VideoTitulo";
            vt.text = "gatos que se asustan con pepinos (compilado)";

            var audioGo = new GameObject("Audio_Video");
            audioGo.transform.SetParent(phone, false);
            videoAudio = audioGo.AddComponent<AudioSource>();
            videoAudio.clip = SynthSounds.Get("video");
            videoAudio.loop = true;
            videoAudio.spatialBlend = 0.3f;
            var cat = audioGo.AddComponent<CategorizedSource>();
            cat.category = SoundCategory.Efectos;
            cat.baseVolume = 0.35f;

            ShowPage(Page.Bloqueo);
        }

        RectTransform Page_(string name)
        {
            var rt = UIKit.Rect(name, screenRoot);
            rt.sizeDelta = screenRoot.sizeDelta;
            return rt;
        }

        static Text Txt(RectTransform parent, int size, Vector2 pos, Vector2 box, TextAnchor align, FontStyle style = FontStyle.Normal)
        {
            var t = UIKit.Label(parent, "", size, align, Color.white, style);
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = box;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        void ShowPage(Page p)
        {
            if (p != CurrentPage) pageSince = Time.time;
            CurrentPage = p;
            if (lockPage == null) return;
            lockPage.gameObject.SetActive(p == Page.Bloqueo);
            chatPage.gameObject.SetActive(p == Page.ChatTiago || p == Page.ChatAbu);
            videoPage.gameObject.SetActive(p == Page.Videos);
            if (p == Page.ChatTiago) unreadTiago = 0;
            if (p == Page.ChatAbu) unreadAbu = 0;
            VideoSeconds = 0f;
        }

        // ---------- API para el director ----------

        public void AddMessage(bool fromTiagoChat, string from, string text, bool ping = true)
        {
            (fromTiagoChat ? tiago : abu).Add((from, text));
            if (from != "Luis")
            {
                if (fromTiagoChat) unreadTiago++; else unreadAbu++;
                notification = from + ": " + text;
                notifTimer = 6f;
                if (ping && HasPhone) GameAudio.PlayAt(SynthSounds.Get("notificacion"), phone.position, SoundCategory.Efectos, 0.5f);
            }
        }

        /// <summary>Un mensaje viejo: no suena ni avisa, y lleva arriba de cuándo es (o null si es del mismo día que el anterior).</summary>
        public void AddOld(bool fromTiagoChat, string from, string text, string when)
        {
            var list = fromTiagoChat ? tiago : abu;
            if (!string.IsNullOrEmpty(when)) list.Add((OldDate, when));
            list.Add((from, text));
        }
        const string OldDate = "#fecha";

        public void ClearChats()
        {
            tiago.Clear();
            abu.Clear();
            unreadAbu = unreadTiago = 0;
        }

        public void SetBattery(float pct) => battery = pct;

        /// <summary>Lo levanta o lo baja desde la historia (por ejemplo, para mirar la hora).</summary>
        public void ShowBriefly(bool raised)
        {
            if (raised) ShowPage(Page.Bloqueo);
            SetRaised(raised);
        }

        public void ForceLower()
        {
            SetRaised(false);
        }

        public void ResetCounters()
        {
            RaisedSeconds = 0f;
            VideoSeconds = 0f;
        }

        // ---------- Loop ----------

        void Update()
        {
            if (PauseMenu.IsPaused) return;
            var keyboard = Keyboard.current;
            bool canUse = (Inp.Robot || keyboard != null) && Inp.CursorOk && (player == null || !player.InputLocked);
            if (canUse)
            {
                if (Inp.Down(Key.Tab))
                {
                    if (!HasPhone && !IsRaised) Subtitles.Comment(NoPhoneThought);
                    else SetRaised(!IsRaised);
                }
                if (Inp.Down(Key.F) && HasPhone)
                {
                    if (!IsRaised) SetRaised(true);
                    if (battery > 0f)
                    {
                        flashlight.enabled = !flashlight.enabled;
                        GameAudio.PlayAt(SynthSounds.Get("click"), phone.position, SoundCategory.Efectos, 0.3f, 1f, 1.5f);
                    }
                }
                if (IsRaised) HandlePhoneKeys(keyboard);
            }

            float target = IsRaised ? 1f : 0f;
            blend = Mathf.MoveTowards(blend, target, Time.deltaTime * moveSpeed * 0.5f);
            ApplyPose();
            if (!IsRaised && blend <= 0f && phone.gameObject.activeSelf) phone.gameObject.SetActive(false);

            if (IsRaised) RaisedSeconds += Time.deltaTime;
            if (IsRaised && CurrentPage == Page.Videos && Wifi) VideoSeconds += Time.deltaTime;
            bool playVideo = IsRaised && CurrentPage == Page.Videos && Wifi && battery > 0;
            if (playVideo && !videoAudio.isPlaying) videoAudio.Play();
            if (!playVideo && videoAudio.isPlaying) videoAudio.Pause();
            if (notifTimer > 0) notifTimer -= Time.deltaTime;

            UpdateBattery();
            UpdateScreen();
        }

        void HandlePhoneKeys(Keyboard kb)
        {
            if (AbuChoicePending && CurrentPage == Page.ChatAbu)
            {
                if (!ChoiceReady) return;
                if (Inp.Down(Key.Digit1) || Inp.Down(Key.Numpad1)) { AbuChoicePending = false; AbuAudioChoice?.Invoke(true); return; }
                if (Inp.Down(Key.Digit2) || Inp.Down(Key.Numpad2)) { AbuChoicePending = false; AbuAudioChoice?.Invoke(false); return; }
                if (Inp.Down(Key.Backspace)) ShowPage(Page.Bloqueo);
                return;
            }
            if (Inp.Down(Key.Digit1) || Inp.Down(Key.Numpad1)) ShowPage(Page.ChatTiago);
            if (Inp.Down(Key.Digit2) || Inp.Down(Key.Numpad2)) ShowPage(Page.ChatAbu);
            if (Inp.Down(Key.Digit3) || Inp.Down(Key.Numpad3)) ShowPage(Page.Videos);
            if (Inp.Down(Key.Backspace)) ShowPage(Page.Bloqueo);
        }

        void SetRaised(bool raised)
        {
            IsRaised = raised;
            if (raised) phone.gameObject.SetActive(true);
            else if (flashlight != null) flashlight.enabled = false;
        }

        void ApplyPose()
        {
            float t = Mathf.SmoothStep(0f, 1f, blend);
            Vector3 up = player != null && player.IsLying ? lyingRaisedPosition : raisedPosition;
            phone.localPosition = Vector3.Lerp(loweredPosition, up, t);
            phone.localRotation = Quaternion.Slerp(Quaternion.Euler(loweredEuler), Quaternion.Euler(raisedEuler), t);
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

            string clock = NightClock.Instance != null ? NightClock.Instance.Formatted : "--:--";
            int pct = Mathf.CeilToInt(battery);
            statusBar.text = (Wifi ? "wifi   " : "<color=#f66>sin wifi</color>   ") + clock + "   " + (pct <= 15 ? $"<color=#f66>{pct}%</color>" : pct + "%");
            statusBar.supportRichText = true;

            switch (CurrentPage)
            {
                case Page.Bloqueo:
                    lockTime.text = clock;
                    lockDate.text = dateLabel;
                    string n = "";
                    if (unreadTiago > 0) n += $"<b>Tiago</b> ({unreadTiago})\n";
                    if (unreadAbu > 0) n += $"<b>Abu</b> ({unreadAbu})\n";
                    if (notifTimer > 0 && !string.IsNullOrEmpty(notification)) n += "\n" + notification;
                    notif.supportRichText = true;
                    notif.text = n;
                    footer.text = "1 Tiago   2 Abu   3 Videos\nF linterna" + (FlashlightOn ? " (prendida)" : "");
                    break;
                case Page.ChatTiago:
                case Page.ChatAbu:
                    bool isAbu = CurrentPage == Page.ChatAbu;
                    chatTitle.text = isAbu ? "Abu" : "Tiago";
                    var list = isAbu ? abu : tiago;
                    var sb = new System.Text.StringBuilder();
                    int start = Mathf.Max(0, list.Count - 9);
                    for (int i = start; i < list.Count; i++)
                    {
                        var (from, text) = list[i];
                        if (from == OldDate) { sb.Append("<color=#8a8f98>— ").Append(text).Append(" —</color>\n\n"); continue; }
                        sb.Append(from == "Luis" ? "<color=#9fd0ff>Yo:</color> " : $"<color=#ffd79f>{from}:</color> ");
                        sb.Append(text).Append("\n\n");
                    }
                    chatBody.text = sb.ToString();
                    footer.text = isAbu && AbuChoicePending && ChoiceReady
                        ? "<color=#ffd79f>1 Reproducir    2 No reproducir</color>"
                        : "Retroceso: volver";
                    footer.supportRichText = true;
                    break;
                case Page.Videos:
                    footer.text = Wifi ? "Retroceso: volver" : "<color=#f66>Sin conexión</color>\nRetroceso: volver";
                    footer.supportRichText = true;
                    float t = Time.time;
                    for (int i = 0; i < videoBlocks.Length; i++)
                    {
                        var b = videoBlocks[i];
                        b.enabled = Wifi;
                        float ph = t * (0.8f + i * 0.31f) + i;
                        b.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(ph) * 200f, 120f + Mathf.Cos(ph * 1.3f) * 260f);
                        b.color = Color.HSVToRGB((t * 0.1f + i / 6f) % 1f, 0.6f, 0.9f);
                    }
                    break;
            }
        }
    }
}
