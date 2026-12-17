using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace JuegoDeMiedo
{
    /// <summary>
    /// "Clips": la red de videitos cortos. Flecha arriba y abajo pasa de video, Enter pone me gusta, y si no se toca nada
    /// sigue solo. Los videos están en Resources/Videos. Una sola vez aparece un "EN VIVO" que no tendría que existir.
    /// </summary>
    public class PhoneClips : MonoBehaviour
    {
        class Clip
        {
            public string file, user, caption, song, music;
            public int likes, comments, shares;
            public bool liked;
            public Color avatar;
        }

        // El texto de cada video. "file" es el nombre del archivo en Resources/Videos
        static Clip[] List() => new[]
        {
            C("clip_1", "lamichi.oficial", "cuando escuchás la lata de atún  #gatos #parati", "sonido original - lamichi", "clip_musica_1", 48210, 912, 3100, 0.07f),
            C("clip_2", "tresygordo", "tres hijos y ninguno hace caso  #mamá", "Vals del patio - Tía Norma", "clip_musica_2", 120400, 2033, 8700, 0.55f),
            C("clip_3", "el.perro.de.nico", "practicando para La Voz Argentina  #husky", "sonido original - el.perro.de.nico", "clip_musica_3", 91200, 1880, 12400, 0.9f),
            C("clip_4", "cosas.que.relajan", "mirá esto hasta que te dé sueño  #relax #dormir", "Siesta - Piano para dormir", "clip_musica_4", 300700, 5120, 22100, 0.33f),
            C("clip_5", "patio.deatras", "lo filmé desde la ventana de la cocina", "sonido original - patio.deatras", "clip_musica_1", 66012, 1204, 5400, 0.12f),
            C("clip_6", "noche.y.michi", "me mira así hace 20 minutos. ya comió.", "Travesura - Los Pizzicatos", "clip_musica_1", 21877, 340, 901, 0.7f),
            C("clip_7", "parrilla.chica", "brochette de emergencia a las 12 de la noche", "Quince segundos - DJ Pelusa", "clip_musica_3", 15400, 421, 760, 0.03f),
        };

        static Clip C(string f, string u, string cap, string song, string music, int l, int c, int s, float hue)
            => new Clip { file = f, user = u, caption = cap, song = song, music = music, likes = l, comments = c, shares = s, avatar = Color.HSVToRGB(hue, 0.55f, 0.85f) };

        public bool Wifi = true;
        /// <summary>Está mostrando el "EN VIVO".</summary>
        public bool LiveOn { get; private set; }
        public float LiveSeconds { get; private set; }

        const float W = 660f, H = 1420f;
        Clip[] clips;
        int index;
        VideoPlayer player;
        RenderTexture current, previous, liveRt;
        RawImage now, before;
        RectTransform info, liveBadge;
        Image heart, bigHeart, avatar, bar, disc;
        Text user, caption, song, likes, comments, shares, viewers;
        GameObject offline;
        AudioSource music;
        CategorizedSource musicCat;
        Camera liveCam;
        MirrorBody body;
        float heartPop = -9f, shownFor;
        bool sliding, active;

        public void Build(RectTransform page, Transform phone)
        {
            clips = List();
            current = new RenderTexture(336, 720, 0) { name = "Clip_Actual" };
            previous = new RenderTexture(336, 720, 0) { name = "Clip_Anterior" };
            page.gameObject.AddComponent<RectMask2D>();
            PhoneArt.Img(page, "Fondo", null, Color.black, Vector2.zero, new Vector2(W, H));
            before = Raw(page, previous);
            now = Raw(page, current);

            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = current;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.isLooping = true;
            player.skipOnDrop = true;

            // Degradé oscuro abajo para que se lea el texto
            for (int i = 0; i < 6; i++) PhoneArt.Img(page, "Sombra", null, new Color(0, 0, 0, 0.13f), new Vector2(0, -H / 2 + 200f - i * 34f), new Vector2(W, 400f - i * 66f));
            PhoneArt.Txt(page, "Siguiendo   <color=#ffffff><b>Para vos</b></color>", 38, new Vector2(0, 560), new Vector2(W, 60), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));

            info = UIKit.Rect("Info", page);
            info.sizeDelta = new Vector2(W, H);
            const float ix = W / 2 - 62f;
            avatar = PhoneArt.Img(info, "Avatar", PhoneArt.Circle, Color.white, new Vector2(ix, 130), new Vector2(92, 92));
            heart = PhoneArt.Img(info, "Corazon", PhoneArt.Heart, Color.white, new Vector2(ix, 0), new Vector2(78, 78));
            likes = Count(ix, -58);
            PhoneArt.Img(info, "Comentar", PhoneArt.Comment, Color.white, new Vector2(ix, -145), new Vector2(76, 76));
            comments = Count(ix, -203);
            PhoneArt.Img(info, "Compartir", PhoneArt.Share, Color.white, new Vector2(ix, -290), new Vector2(76, 76));
            shares = Count(ix, -348);
            user = PhoneArt.Txt(info, "", 42, new Vector2(-50, -408), new Vector2(W - 150, 56), TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            caption = PhoneArt.Txt(info, "", 36, new Vector2(-50, -490), new Vector2(W - 150, 100), TextAnchor.UpperLeft, Color.white);
            PhoneArt.Img(info, "Nota", PhoneArt.Note, Color.white, new Vector2(-W / 2 + 46, -572), new Vector2(32, 32));
            song = PhoneArt.Txt(info, "", 30, new Vector2(-20, -572), new Vector2(W - 190, 40), TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.85f));
            disc = PhoneArt.Img(info, "Disco", PhoneArt.Circle, new Color(0.12f, 0.12f, 0.12f), new Vector2(ix, -560), new Vector2(86, 86));
            PhoneArt.Img(disc.transform, "Centro", PhoneArt.Note, Color.white, Vector2.zero, new Vector2(40, 40));
            bar = PhoneArt.Img(page, "Avance", null, new Color(1, 1, 1, 0.85f), Vector2.zero, new Vector2(0, 5));
            bar.rectTransform.pivot = new Vector2(0, 0.5f);
            bar.rectTransform.anchoredPosition = new Vector2(-W / 2, -612);
            bigHeart = PhoneArt.Img(page, "Corazon_Grande", PhoneArt.Heart, new Color(1f, 0.2f, 0.3f), new Vector2(0, 60), new Vector2(260, 260));
            bigHeart.enabled = false;

            liveBadge = UIKit.Rect("En_Vivo", page);
            liveBadge.sizeDelta = new Vector2(W, H);
            PhoneArt.Img(liveBadge, "Rojo", PhoneArt.Rounded, new Color(0.9f, 0.1f, 0.15f), new Vector2(-195, 470), new Vector2(190, 62));
            PhoneArt.Txt(liveBadge, "EN VIVO", 34, new Vector2(-195, 470), new Vector2(190, 62), TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            viewers = PhoneArt.Txt(liveBadge, "1 persona mirando", 34, new Vector2(80, 470), new Vector2(340, 62), TextAnchor.MiddleLeft, Color.white);
            liveBadge.gameObject.SetActive(false);

            offline = PhoneArt.Img(page, "Sin_Conexion", null, new Color(0.04f, 0.04f, 0.05f), Vector2.zero, new Vector2(W, H)).gameObject;
            PhoneArt.Img(offline.transform, "Wifi", PhoneArt.Wifi, new Color(1, 1, 1, 0.25f), new Vector2(0, 120), new Vector2(170, 170));
            PhoneArt.Txt(offline.transform, "Sin conexión", 50, new Vector2(0, -40), new Vector2(W, 70), TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            PhoneArt.Txt(offline.transform, "No hay wifi. Fijate si hay luz.", 36, new Vector2(0, -110), new Vector2(W - 60, 60), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));

            var go = new GameObject("Audio_Clips");
            go.transform.SetParent(phone, false);
            music = go.AddComponent<AudioSource>();
            music.loop = true; music.spatialBlend = 0.25f; music.playOnAwake = false;
            musicCat = go.AddComponent<CategorizedSource>();
            musicCat.category = SoundCategory.Efectos; musicCat.baseVolume = 0.4f;
            Fill();
        }

        Text Count(float x, float y) => PhoneArt.Txt(info, "", 28, new Vector2(x, y), new Vector2(120, 40), TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);

        static RawImage Raw(Transform parent, Texture t)
        {
            var rt = UIKit.Rect("Video", parent);
            rt.sizeDelta = new Vector2(W, H);
            var r = rt.gameObject.AddComponent<RawImage>();
            r.texture = t; r.raycastTarget = false;
            return r;
        }

        static string Short(int n) => n < 1000 ? n.ToString() : (n / 1000f).ToString(n < 100000 ? "0.0" : "0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " mil";

        void Fill()
        {
            var c = clips[index];
            user.text = "@" + c.user; caption.text = c.caption; song.text = c.song;
            likes.text = Short(c.likes + (c.liked ? 1 : 0)); comments.text = Short(c.comments); shares.text = Short(c.shares);
            avatar.color = c.avatar;
            heart.color = c.liked ? new Color(1f, 0.2f, 0.3f) : Color.white;
        }

        void Play()
        {
            var c = clips[index];
            shownFor = 0f;
            Fill();
            player.Stop();
            player.clip = Resources.Load<VideoClip>("Videos/" + c.file);
            if (player.clip != null) player.Play();
            music.clip = SynthSounds.Get(c.music);
            music.time = 0f;
            music.Play();
        }

        /// <summary>Se llama cada cuadro desde el celular.</summary>
        public void Tick(bool on, bool keys)
        {
            on &= Wifi;
            offline.SetActive(!Wifi);
            if (on != active)
            {
                active = on;
                if (on && !LiveOn) { if (player.clip == null || music.clip == null) Play(); else { player.Play(); music.UnPause(); if (!music.isPlaying) music.Play(); } }
                else { player.Pause(); music.Pause(); }
            }
            if (!on) return;
            disc.rectTransform.localRotation = Quaternion.Euler(0, 0, -Time.time * 90f);
            float pop = Time.time - heartPop;
            bigHeart.enabled = pop < 0.7f;
            if (bigHeart.enabled)
            {
                bigHeart.rectTransform.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(Mathf.Clamp01(pop / 0.25f) * Mathf.PI));
                bigHeart.color = new Color(1f, 0.2f, 0.3f, Mathf.Clamp01((0.7f - pop) / 0.3f));
            }
            if (LiveOn)
            {
                LiveSeconds += Time.deltaTime;
                // La transmisión va a los saltos, como una cámara mala
                if (Time.frameCount % 5 == 0) liveCam.Render();
                bar.rectTransform.sizeDelta = new Vector2(0, 5);
                return;
            }
            shownFor += Time.deltaTime;
            float len = player.clip != null ? Mathf.Clamp((float)player.clip.length, 7f, 16f) : 8f;
            bar.rectTransform.sizeDelta = new Vector2(W * Mathf.Clamp01(shownFor / len), 5);
            if (sliding) return;
            if (shownFor > len) Swipe(1);
            if (!keys) return;
            if (Inp.Down(Key.DownArrow)) Swipe(1);
            else if (Inp.Down(Key.UpArrow)) Swipe(-1);
            else if (Inp.Down(Key.Enter) || Inp.Down(Key.RightArrow))
            {
                var c = clips[index];
                c.liked = !c.liked;
                if (c.liked) { heartPop = Time.time; GameAudio.Play2D(SynthSounds.Get("click"), SoundCategory.Efectos, 0.3f, 1.4f); }
                Fill();
            }
        }

        void Swipe(int dir) => StartCoroutine(Slide(dir, () => { index = (index + dir + clips.Length) % clips.Length; Play(); }));

        IEnumerator Slide(int dir, System.Action change)
        {
            sliding = true;
            Graphics.Blit(now.texture, previous);
            before.texture = previous;
            change();
            GameAudio.Play2D(SynthSounds.Get("tela"), SoundCategory.Efectos, 0.12f, 1.8f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.24f)
            {
                float e = 1f - (1f - t) * (1f - t) * (1f - t);
                before.rectTransform.anchoredPosition = new Vector2(0, dir * H * e);
                now.rectTransform.anchoredPosition = new Vector2(0, dir * H * (e - 1f));
                info.anchoredPosition = now.rectTransform.anchoredPosition;
                yield return null;
            }
            now.rectTransform.anchoredPosition = info.anchoredPosition = Vector2.zero;
            before.rectTransform.anchoredPosition = new Vector2(0, H * 2f);
            sliding = false;
        }

        /// <summary>El próximo video es una transmisión en vivo: alguien filma a Luis, ahora, desde la puerta.</summary>
        public void GoLive(Vector3 eye, Vector3 look, Camera like)
        {
            if (LiveOn) return;
            liveRt = new RenderTexture(240, 516, 16) { name = "En_Vivo" };
            liveCam = new GameObject("Camara_En_Vivo").AddComponent<Camera>();
            liveCam.CopyFrom(like);
            liveCam.enabled = false;
            liveCam.fieldOfView = 58f;
            liveCam.cullingMask |= 1 << MirrorView.BodyLayer;
            liveCam.targetTexture = liveRt;
            liveCam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
            liveCam.Render();
            StopAllCoroutines();
            body = FindAnyObjectByType<MirrorBody>();
            if (body != null) body.InBed = true;
            LiveSeconds = 0f;
            StartCoroutine(Slide(1, () =>
            {
                LiveOn = true;
                player.Pause();
                music.Stop();
                now.texture = liveRt;
                liveBadge.gameObject.SetActive(true);
                user.text = "@_______"; caption.text = "shhh"; song.text = "sonido ambiente";
                likes.text = "0"; comments.text = "0"; shares.text = "0";
                avatar.color = new Color(0.02f, 0.02f, 0.02f); heart.color = Color.white;
            }));
        }

        /// <summary>El que filma se mueve: tiembla y se acerca.</summary>
        public void MoveLive(Vector3 eye, Vector3 look)
        {
            if (liveCam != null) liveCam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
        }

        public void StopLive()
        {
            if (!LiveOn && liveCam == null) return;
            LiveOn = false;
            now.texture = current;
            liveBadge.gameObject.SetActive(false);
            if (body != null) body.InBed = false;
            if (liveCam != null) Destroy(liveCam.gameObject);
            if (liveRt != null) { liveRt.Release(); Destroy(liveRt); }
            liveCam = null; liveRt = null;
            Fill();
            active = false;
        }

        void OnDestroy()
        {
            foreach (var r in new[] { current, previous, liveRt }) if (r != null) r.Release();
        }
    }
}
