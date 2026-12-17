using System;
using System.Collections.Generic;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// El resto del juego pide los sonidos por nombre a esta clase. Primero busca la grabación en
    /// Resources/Sonidos ("puerta.ogg", o variantes "puerta_1.ogg", "puerta_2.ogg"... que se van alternando).
    /// Si no está, la reemplaza con un sonido generado por código.
    /// </summary>
    public static class SynthSounds
    {
        const int Rate = 44100;
        static readonly Dictionary<string, AudioClip> cache = new();

        static readonly Dictionary<string, AudioClip[]> recorded = new();
        static readonly Dictionary<string, int> last = new();

        /// <summary>Las grabaciones que hay con ese nombre (vacío si no hay).</summary>
        /// <summary>La grabación, o null si no está en Resources/Sonidos.</summary>
        public static AudioClip RecordedOrNull(string name) { var l = Recorded(name); return l != null && l.Length > 0 ? l[0] : null; }

        static AudioClip[] Recorded(string name)
        {
            if (recorded.TryGetValue(name, out var list)) return list;
            var found = new List<AudioClip>();
            var one = Resources.Load<AudioClip>("Sonidos/" + name);
            if (one != null) found.Add(one);
            for (int i = 1; i < 20; i++)
            {
                var v = Resources.Load<AudioClip>("Sonidos/" + name + "_" + i);
                if (v == null) break;
                found.Add(v);
            }
            return recorded[name] = found.ToArray();
        }

        /// <summary>Una variante puntual (para cosas sincronizadas, como los golpes de la puerta).</summary>
        public static AudioClip Get(string name, int variant)
        {
            var list = Recorded(name);
            return list.Length == 0 ? Get(name) : list[variant % list.Length];
        }

        /// <summary>Deja todo en memoria al empezar, así ningún susto se traba.</summary>
        public static void Preload() => Resources.LoadAll<AudioClip>("Sonidos");

        public static AudioClip Get(string name)
        {
            var list = Recorded(name);
            if (list.Length > 0)
            {
                // Al azar, pero nunca dos veces seguidas la misma
                last.TryGetValue(name, out int prev);
                int pick = list.Length == 1 ? 0 : (prev + 1 + UnityEngine.Random.Range(0, list.Length - 1)) % list.Length;
                last[name] = pick;
                return list[pick];
            }
            if (cache.TryGetValue(name, out var clip) && clip != null) return clip;
            clip = Build(name);
            if (clip != null) cache[name] = clip;
            return clip;
        }

        static AudioClip Build(string name)
        {
            switch (name)
            {
                case "vaso": return Glass();
                case "golpes_puerta": return DoorKnocks();
                case "golpes_ventana": return WindowKnocks();
                case "trueno": return Thunder(0);
                case "trueno2": return Thunder(1);
                case "lluvia": return Rain();
                case "gota": return Drip();
                case "bowl": return BowlCrash();
                case "violonchelo": return CelloHit();
                case "chistido": return Chistido();
                case "screamer": return Scream();
                case "musica_tele": return TvMusic();
                case "tele_off": return TvOff();
                case "paso": return Step(0);
                case "paso_madera": return Step(1);
                case "crujido": return Creak();
                case "maullido": return Meow();
                case "pis": return Squish();
                case "notificacion": return Ping();
                case "latido": return Heartbeat();
                case "tension": return Tension();
                case "reloj": return ClockTicks();
                case "voz_hombre_extrana": return Murmur(85f, 2.6f, 57, whisper: true);
                case "respiracion": return Breathing();
                case "puerta_abrir": return DoorOpen();
                case "puerta_cerrar": return DoorClose();
                case "click": return Click();
                case "foco_quemado": return BulbPop();
                case "video": return VideoChip();
                case "voz_grave": return Murmur(110f, 9f, 11);
                case "voz_mujer": return Murmur(210f, 9f, 23);
                case "voz_abu": return Murmur(120f, 9.0f, 31);
                case "balbuceo": return Murmur(190f, 9f, 41, whisper: true);
                case "perro": return Dog();
                case "moto": return Moto();
                case "heladera": return FridgeHum();
                case "zumbido_tele": return TvHum();
                case "silencio": return MakeClip("silencio", new float[Rate / 4]);
                case "agua": return WaterPour();
                case "bostezo": return Yawn();
                case "cortina": return CurtainSlide();
                case "picaporte": return Handle();
                case "tela": return Cloth();
                case "canilla": return TapLoop();
                case "cisterna": return Flush();
                case "acorde": return Chord();
                case "heladera_abrir": return FridgeSeal();
                case "trago": return Gulp();
                case "estatica": return Static();
                default:
                    Debug.LogWarning("[SynthSounds] No existe el sonido " + name);
                    return null;
            }
        }

        // ---------- Helpers ----------

        static float[] Buf(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        static AudioClip MakeClip(string name, float[] data, bool normalize = true, float peak = 0.9f)
        {
            if (normalize)
            {
                float max = 0.0001f;
                foreach (var v in data) max = Mathf.Max(max, Mathf.Abs(v));
                float k = peak / max;
                for (int i = 0; i < data.Length; i++) data[i] *= k;
            }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Noise(System.Random r) => (float)(r.NextDouble() * 2 - 1);

        /// <summary>Filtro pasa-bajos simple (suaviza el ruido).</summary>
        static void LowPass(float[] d, float cutoff)
        {
            float rc = 1f / (2 * Mathf.PI * cutoff);
            float a = (1f / Rate) / (rc + 1f / Rate);
            float y = 0;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = y; }
        }

        static void HighPass(float[] d, float cutoff)
        {
            float rc = 1f / (2 * Mathf.PI * cutoff);
            float a = rc / (rc + 1f / Rate);
            float prevX = 0, prevY = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float y = a * (prevY + d[i] - prevX);
                prevX = d[i]; prevY = y; d[i] = y;
            }
        }

        static void AddTone(float[] d, float start, float dur, float freq, float amp, float decay, float freqEnd = -1)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            double phase = 0;
            for (int i = 0; i < n && s0 + i < d.Length; i++)
            {
                if (s0 + i < 0) continue;
                float t = (float)i / Rate;
                float f = freqEnd > 0 ? Mathf.Lerp(freq, freqEnd, t / dur) : freq;
                phase += 2 * Math.PI * f / Rate;
                float env = Mathf.Exp(-t * decay) * Mathf.Min(1f, t * 400f);
                d[s0 + i] += (float)Math.Sin(phase) * amp * env;
            }
        }

        static void AddNoiseBurst(float[] d, System.Random r, float start, float dur, float amp, float decay)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            for (int i = 0; i < n && s0 + i < d.Length; i++)
            {
                float t = (float)i / Rate;
                d[s0 + i] += Noise(r) * amp * Mathf.Exp(-t * decay) * Mathf.Min(1f, t * 1000f);
            }
        }

        static float Saw(double phase) => (float)(2 * (phase / (2 * Math.PI) - Math.Floor(phase / (2 * Math.PI) + 0.5)));

        static float[] Mix(params float[][] parts)
        {
            int len = 0;
            foreach (var p in parts) len = Mathf.Max(len, p.Length);
            var o = new float[len];
            foreach (var p in parts) for (int i = 0; i < p.Length; i++) o[i] += p[i];
            return o;
        }

        // ---------- Sonidos ----------

        static AudioClip Glass()
        {
            var r = new System.Random(3);
            var d = Buf(1.6f);
            var n = Buf(1.6f);
            AddNoiseBurst(n, r, 0f, 0.5f, 1f, 9f);
            HighPass(n, 2500);
            for (int i = 0; i < d.Length; i++) d[i] += n[i];
            // Pedacitos que tintinean
            for (int k = 0; k < 14; k++)
            {
                float t = 0.02f + (float)r.NextDouble() * 0.9f;
                AddTone(d, t, 0.4f, 2500 + (float)r.NextDouble() * 4500, 0.25f * (1f - t), 14f);
            }
            AddNoiseBurst(d, r, 0f, 0.05f, 0.8f, 40f);
            return MakeClip("vaso", d);
        }

        static AudioClip DoorKnocks()
        {
            var r = new System.Random(5);
            var d = Buf(4.2f);
            float[] times = { 0f, 0.28f, 0.5f, 1.3f, 1.5f, 1.62f, 1.8f, 2.6f, 2.75f, 2.9f, 3.05f, 3.2f };
            foreach (var t in times)
            {
                float amp = 0.8f + (float)r.NextDouble() * 0.4f;
                AddTone(d, t, 0.35f, 75f, amp, 14f, 55f);
                AddTone(d, t, 0.2f, 160f, amp * 0.5f, 22f);
                var n = Buf(0.1f);
                AddNoiseBurst(n, r, 0, 0.08f, amp, 60f);
                LowPass(n, 1500);
                int s0 = (int)(t * Rate);
                for (int i = 0; i < n.Length && s0 + i < d.Length; i++) d[s0 + i] += n[i];
                // Traqueteo de la puerta
                AddNoiseBurst(d, r, t + 0.02f, 0.15f, 0.08f, 30f);
            }
            return MakeClip("golpes_puerta", d, peak: 1f);
        }

        static AudioClip WindowKnocks()
        {
            var r = new System.Random(7);
            var d = Buf(2.6f);
            float[] times = { 0f, 0.35f, 0.55f, 1.4f, 1.6f, 1.75f, 2.1f };
            foreach (var t in times)
            {
                AddTone(d, t, 0.12f, 420f + (float)r.NextDouble() * 80f, 0.6f, 45f);
                AddTone(d, t, 0.25f, 1300f, 0.2f, 30f);
                AddNoiseBurst(d, r, t, 0.02f, 0.5f, 200f);
            }
            return MakeClip("golpes_ventana", d);
        }

        static AudioClip Thunder(int variant)
        {
            var r = new System.Random(11 + variant);
            float len = 6f;
            var d = Buf(len);
            double brown = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                brown = brown * 0.998 + Noise(r) * 0.06;
                float env = Mathf.Exp(-t * (variant == 0 ? 0.7f : 0.5f)) * (1f + 0.6f * Mathf.Sin(t * 5.3f + variant) * Mathf.Sin(t * 1.7f));
                env *= Mathf.Min(1f, t * 3f);
                d[i] = (float)brown * env;
            }
            LowPass(d, 300);
            // El "crack" del principio
            var crack = Buf(len);
            AddNoiseBurst(crack, r, 0.05f, 0.6f, 0.5f, 6f);
            LowPass(crack, 2500);
            return MakeClip(variant == 0 ? "trueno" : "trueno2", Mix(d, crack), peak: 1f);
        }

        static AudioClip Rain()
        {
            var r = new System.Random(13);
            float len = 8f;
            var d = Buf(len);
            for (int i = 0; i < d.Length; i++) d[i] = Noise(r);
            LowPass(d, 3500);
            HighPass(d, 300);
            for (int i = 0; i < d.Length; i++) d[i] *= 0.35f;
            for (int k = 0; k < 900; k++)
            {
                float t = (float)r.NextDouble() * (len - 0.05f);
                AddNoiseBurst(d, r, t, 0.012f, 0.12f + (float)r.NextDouble() * 0.15f, 300f);
            }
            Loopify(d, Rate / 2);
            return MakeClip("lluvia", d, peak: 0.7f);
        }

        static void Loopify(float[] d, int fade)
        {
            int len = d.Length;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                d[len - fade + i] = d[len - fade + i] * (1f - k) + d[i] * k;
            }
        }

        static AudioClip Drip()
        {
            var r = new System.Random(17);
            var d = Buf(0.5f);
            AddTone(d, 0, 0.15f, 1400, 0.8f, 30f, 700);
            AddTone(d, 0.01f, 0.3f, 900, 0.2f, 18f);
            AddNoiseBurst(d, r, 0, 0.01f, 0.3f, 400f);
            return MakeClip("gota", d, peak: 0.6f);
        }

        static AudioClip BowlCrash()
        {
            var r = new System.Random(19);
            var d = Buf(3.2f);
            float[] partials = { 520f, 1347f, 2210f, 3480f, 4710f };
            // Golpe fuerte y rebotes cada vez más rápidos
            float t = 0f, gap = 0.35f, amp = 1f;
            for (int k = 0; k < 9; k++)
            {
                foreach (var p in partials) AddTone(d, t, 2.4f, p * (1f + (float)r.NextDouble() * 0.01f), amp * 0.25f, 2.2f + k * 0.3f);
                AddNoiseBurst(d, r, t, 0.03f, amp * 0.6f, 150f);
                t += gap; gap *= 0.7f; amp *= 0.62f;
            }
            // Que gire en el piso (wobble)
            for (int i = (int)(t * Rate); i < d.Length; i++)
            {
                float tt = (float)i / Rate - t;
                d[i] += Mathf.Sin(2 * Mathf.PI * 1347f * tt) * 0.05f * Mathf.Exp(-tt * 1.2f) * (0.5f + 0.5f * Mathf.Sin(tt * 40f * Mathf.Exp(-tt)));
            }
            return MakeClip("bowl", d, peak: 1f);
        }

        static AudioClip CelloHit()
        {
            var r = new System.Random(23);
            var d = Buf(3f);
            float[] freqs = { 65.4f, 69.3f, 98f, 130.8f }; // cluster grave y disonante
            foreach (var f in freqs)
            {
                double ph = r.NextDouble() * 6;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    ph += 2 * Math.PI * f * (1 + 0.004 * Math.Sin(t * 33)) / Rate;
                    float env = Mathf.Min(1f, t * 60f) * Mathf.Exp(-t * 1.1f);
                    d[i] += Saw(ph) * env * 0.3f;
                }
            }
            LowPass(d, 1800);
            AddNoiseBurst(d, r, 0, 0.08f, 0.6f, 40f);
            return MakeClip("violonchelo", d, peak: 1f);
        }

        static AudioClip Chistido()
        {
            var r = new System.Random(29);
            var d = Buf(1.1f);
            for (int b = 0; b < 2; b++)
            {
                float start = 0.05f + b * 0.32f;
                int s0 = (int)(start * Rate), n = (int)(0.18f * Rate);
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / n;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.6f));
                    d[s0 + i] += Noise(r) * env;
                }
            }
            HighPass(d, 2800);
            LowPass(d, 7000);
            return MakeClip("chistido", d, peak: 0.8f);
        }

        static AudioClip Scream()
        {
            var r = new System.Random(31);
            var d = Buf(2.4f);
            float[] bases = { 520f, 610f, 733f, 410f };
            foreach (var b in bases)
            {
                double ph = 0;
                for (int i = 0; i < d.Length; i++)
                {
                    float t = (float)i / Rate;
                    float f = b * (1f + 0.25f * t) * (1 + 0.03f * Mathf.Sin(t * 37f));
                    ph += 2 * Math.PI * f / Rate;
                    float env = Mathf.Min(1f, t * 80f) * (t < 1.8f ? 1f : Mathf.Exp(-(t - 1.8f) * 6f));
                    d[i] += Saw(ph) * 0.25f * env;
                }
            }
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                d[i] += Noise(r) * 0.4f * Mathf.Exp(-t * 0.8f);
                d[i] = (float)Math.Tanh(d[i] * 3f); // distorsión
            }
            return MakeClip("screamer", d, peak: 1f);
        }

        /// <summary>Música fuerte y "aguda" de la tele. Provisoria: después va la grabación de "Por una cabeza".</summary>
        static AudioClip TvMusic()
        {
            float len = 16f;
            var d = Buf(len);
            float beat = 0.5f; // 120 bpm
            // Melodía (notas MIDI) en La menor, ritmo de habanera abajo
            int[] melody = { 76, 77, 76, 75, 76, 81, 79, 77, 76, 74, 72, 71, 72, 74, 76, 69, 76, 77, 76, 75, 76, 84, 83, 81, 79, 77, 76, 74, 76, 72, 69, 69 };
            for (int k = 0; k < melody.Length; k++)
            {
                float f = 440f * Mathf.Pow(2f, (melody[k] - 69) / 12f);
                float st = k * beat;
                AddViolin(d, st, beat * 0.95f, f, 0.35f);
            }
            int[] bass = { 45, 45, 52, 45, 41, 41, 48, 41, 43, 43, 50, 43, 40, 40, 47, 40 };
            for (int bar = 0; bar < 8; bar++)
            {
                for (int k = 0; k < 4; k++)
                {
                    int note = bass[(bar % 4) * 4 + k];
                    float f = 440f * Mathf.Pow(2f, (note - 69) / 12f);
                    float st = bar * 2f + (k switch { 0 => 0f, 1 => 0.75f, 2 => 1f, _ => 1.5f });
                    AddTone(d, st, 0.45f, f, 0.5f, 6f);
                    AddTone(d, st, 0.45f, f * 2, 0.2f, 8f);
                }
            }
            return MakeClip("musica_tele", d, peak: 1f);
        }

        static void AddViolin(float[] d, float start, float dur, float freq, float amp)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            double ph = 0;
            for (int i = 0; i < n && s0 + i < d.Length; i++)
            {
                float t = (float)i / Rate;
                float vib = 1f + 0.006f * Mathf.Sin(2 * Mathf.PI * 5.5f * t) * Mathf.Min(1f, t * 4f);
                ph += 2 * Math.PI * freq * vib / Rate;
                float env = Mathf.Min(1f, t * 25f) * Mathf.Min(1f, (dur - t) * 20f);
                d[s0 + i] += (Saw(ph) * 0.6f + (float)Math.Sin(ph) * 0.4f) * amp * env;
            }
        }

        static AudioClip TvOff()
        {
            var r = new System.Random(37);
            var d = Buf(0.4f);
            AddNoiseBurst(d, r, 0, 0.25f, 0.5f, 15f);
            AddTone(d, 0, 0.3f, 15000, 0.2f, 10f);
            AddTone(d, 0, 0.05f, 120, 0.8f, 60f);
            return MakeClip("tele_off", d, peak: 0.7f);
        }

        static AudioClip Step(int variant)
        {
            var r = new System.Random(41 + variant);
            var d = Buf(0.25f);
            AddNoiseBurst(d, r, 0, 0.2f, 1f, 35f);
            LowPass(d, variant == 0 ? 900 : 600);
            AddTone(d, 0, 0.15f, variant == 0 ? 110 : 80, 0.4f, 40f);
            return MakeClip(variant == 0 ? "paso" : "paso_madera", d, peak: 0.5f);
        }

        static AudioClip Creak()
        {
            var d = Buf(0.9f);
            double ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                float f = 180f + 60f * Mathf.Sin(t * 9f) + 40f * t;
                ph += 2 * Math.PI * f / Rate;
                float pulses = 0.5f + 0.5f * Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 38f * t));
                float env = Mathf.Sin(Mathf.PI * t / 0.9f);
                d[i] = Saw(ph) * pulses * env;
            }
            LowPass(d, 1500);
            return MakeClip("crujido", d, peak: 0.5f);
        }

        static AudioClip Meow()
        {
            var d = Buf(0.9f);
            double ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                float x = t / 0.9f;
                float f = x < 0.35f ? Mathf.Lerp(480, 820, x / 0.35f) : Mathf.Lerp(820, 430, (x - 0.35f) / 0.65f);
                ph += 2 * Math.PI * f / Rate;
                float env = Mathf.Sin(Mathf.PI * x);
                float s = (float)(Math.Sin(ph) + 0.5 * Math.Sin(2 * ph) + 0.3 * Math.Sin(3 * ph));
                d[i] = s * env;
            }
            LowPass(d, 3000);
            return MakeClip("maullido", d, peak: 0.6f);
        }

        static AudioClip Squish()
        {
            var r = new System.Random(43);
            var d = Buf(0.5f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                d[i] = Noise(r) * Mathf.Exp(-t * 7f) * (0.6f + 0.4f * Mathf.Sin(t * 90f));
            }
            LowPass(d, 700);
            return MakeClip("pis", d, peak: 0.5f);
        }

        static AudioClip Ping()
        {
            var d = Buf(0.5f);
            AddTone(d, 0, 0.2f, 1318, 0.5f, 12f);
            AddTone(d, 0.12f, 0.35f, 1760, 0.5f, 10f);
            return MakeClip("notificacion", d, peak: 0.4f);
        }

        /// <summary>Colchón grave y desafinado que se repite sin cortes, para subir la tensión.</summary>
        static AudioClip Tension()
        {
            const float len = 8f;
            var d = Buf(len);
            float[] f = { 55f, 58.27f, 82.41f, 87.31f, 116.54f };
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, v = 0f;
                for (int k = 0; k < f.Length; k++)
                {
                    // frecuencias redondeadas al largo del loop para que empalme
                    float fr = Mathf.Round(f[k] * len) / len;
                    float trem = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * t * (k + 1) / len);
                    v += Mathf.Sin(2 * Mathf.PI * fr * t) * trem / (k + 1.5f);
                }
                d[i] = v;
            }
            return MakeClip("tension", d, peak: 0.8f);
        }

        static AudioClip Heartbeat()
        {
            var d = Buf(1.0f);
            AddTone(d, 0, 0.2f, 55, 1f, 18f);
            AddTone(d, 0.22f, 0.2f, 50, 0.7f, 18f);
            return MakeClip("latido", d, peak: 0.8f);
        }

        static AudioClip Breathing()
        {
            var r = new System.Random(47);
            var d = Buf(4f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                float cyc = t % 2f;
                float env = cyc < 0.9f ? Mathf.Sin(Mathf.PI * cyc / 0.9f) : 0.6f * Mathf.Sin(Mathf.PI * (cyc - 0.9f) / 1.1f);
                d[i] = Noise(r) * env * env;
            }
            LowPass(d, 1200);
            HighPass(d, 200);
            return MakeClip("respiracion", d, peak: 0.5f);
        }

        static AudioClip DoorOpen()
        {
            var c = Creak();
            var d = new float[c.samples];
            c.GetData(d, 0);
            var o = Buf(1.0f);
            for (int i = 0; i < d.Length && i < o.Length; i++) o[i] = d[i];
            var r = new System.Random(53);
            AddNoiseBurst(o, r, 0, 0.03f, 0.4f, 100f);
            return MakeClip("puerta_abrir", o, peak: 0.6f);
        }

        static AudioClip DoorClose()
        {
            var r = new System.Random(59);
            var d = Buf(0.6f);
            AddTone(d, 0, 0.4f, 90, 1f, 14f);
            AddNoiseBurst(d, r, 0, 0.1f, 0.7f, 40f);
            LowPass(d, 1200);
            AddTone(d, 0.02f, 0.1f, 1800, 0.15f, 60f); // pestillo
            return MakeClip("puerta_cerrar", d, peak: 0.7f);
        }

        /// <summary>Reloj de pared: tic... tac... (2 segundos que se repiten).</summary>
        static AudioClip ClockTicks()
        {
            var r = new System.Random(77);
            var d = Buf(2f);
            AddNoiseBurst(d, r, 0f, 0.012f, 1f, 900f);
            AddTone(d, 0f, 0.03f, 3100, 0.35f, 160f);
            AddNoiseBurst(d, r, 1f, 0.012f, 0.8f, 900f);
            AddTone(d, 1f, 0.03f, 2600, 0.3f, 160f);
            return MakeClip("reloj", d, peak: 0.5f);
        }

        static AudioClip Click()
        {
            var r = new System.Random(61);
            var d = Buf(0.08f);
            AddNoiseBurst(d, r, 0, 0.01f, 1f, 600f);
            AddTone(d, 0, 0.05f, 2400, 0.4f, 120f);
            return MakeClip("click", d, peak: 0.4f);
        }

        static AudioClip BulbPop()
        {
            var r = new System.Random(67);
            var d = Buf(0.8f);
            AddNoiseBurst(d, r, 0, 0.03f, 1f, 150f);
            AddTone(d, 0, 0.5f, 3200, 0.2f, 12f);
            for (int k = 0; k < 6; k++) AddNoiseBurst(d, r, 0.05f + k * 0.06f, 0.02f, 0.2f, 200f);
            return MakeClip("foco_quemado", d, peak: 0.6f);
        }

        static AudioClip VideoChip()
        {
            var d = Buf(8f);
            int[] notes = { 72, 76, 79, 76, 74, 77, 81, 77, 72, 76, 79, 84, 83, 79, 76, 74 };
            for (int k = 0; k < 32; k++)
            {
                float f = 440f * Mathf.Pow(2f, (notes[k % notes.Length] - 69) / 12f);
                AddTone(d, k * 0.25f, 0.22f, f, 0.3f, 8f);
            }
            var laugh = Murmur(160f, 8f, 71);
            var l = new float[laugh.samples];
            laugh.GetData(l, 0);
            for (int i = 0; i < d.Length && i < l.Length; i++) d[i] += l[i] * 0.5f;
            return MakeClip("video", d, peak: 0.5f);
        }

        /// <summary>
        /// "Voz" provisoria: un murmullo con sílabas, para que se sepa de dónde viene quien habla.
        /// Se reemplaza con las grabaciones de voces.
        /// </summary>
        static AudioClip Murmur(float pitch, float seconds, int seed, bool whisper = false)
        {
            var r = new System.Random(seed);
            var d = Buf(seconds);
            double ph = 0;
            float syl = 0, sylLen = 0.18f, f1 = 600, f2 = 1200;
            var noise = Buf(seconds);
            for (int i = 0; i < noise.Length; i++) noise[i] = Noise(r);
            LowPass(noise, 2500);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                if (t >= syl + sylLen)
                {
                    syl = t;
                    sylLen = 0.09f + (float)r.NextDouble() * 0.17f;
                    if (r.NextDouble() < 0.12) sylLen += 0.25f; // pausas
                    f1 = 400 + (float)r.NextDouble() * 500;
                    f2 = 1000 + (float)r.NextDouble() * 1200;
                }
                float x = (t - syl) / sylLen;
                float env = x < 1 ? Mathf.Sin(Mathf.PI * x) : 0;
                if (sylLen > 0.3f && x > 0.4f) env = 0; // pausa
                float p = pitch * (1f + 0.08f * Mathf.Sin(t * 2.3f) + 0.05f * Mathf.Sin(t * 7.1f));
                ph += 2 * Math.PI * p / Rate;
                float voiced = whisper ? 0 : Saw(ph);
                float s = voiced * 0.6f + noise[i] * (whisper ? 1f : 0.15f);
                // Formantes aproximados
                s = s * (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * f1 * t)) + 0.3f * s * Mathf.Sin(2 * Mathf.PI * f2 * t);
                d[i] = s * env;
            }
            LowPass(d, whisper ? 3000 : 2200);
            HighPass(d, 120);
            return MakeClip("voz_" + seed, d, peak: 0.6f);
        }

        static AudioClip Dog()
        {
            var r = new System.Random(73);
            var d = Buf(2.2f);
            for (int b = 0; b < 3; b++)
            {
                float st = b * 0.55f + (float)r.NextDouble() * 0.1f;
                AddTone(d, st, 0.18f, 380, 0.6f, 12f, 260);
                AddTone(d, st, 0.18f, 760, 0.3f, 14f, 500);
                AddNoiseBurst(d, r, st, 0.15f, 0.3f, 15f);
            }
            LowPass(d, 1800);
            return MakeClip("perro", d, peak: 0.5f);
        }

        static AudioClip Moto()
        {
            var r = new System.Random(79);
            float len = 6f;
            var d = Buf(len);
            double ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                float x = t / len;
                float f = Mathf.Lerp(95f, 70f, x) * (1 + 0.02f * Mathf.Sin(t * 25f));
                ph += 2 * Math.PI * f / Rate;
                float env = Mathf.Exp(-Mathf.Pow((x - 0.45f) * 3.2f, 2));
                d[i] = (Saw(ph) + Noise(r) * 0.3f) * env;
            }
            LowPass(d, 900);
            return MakeClip("moto", d, peak: 0.5f);
        }

        static AudioClip FridgeHum()
        {
            var r = new System.Random(83);
            var d = Buf(4f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                d[i] = Mathf.Sin(2 * Mathf.PI * 50 * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 100 * t) * 0.3f + Noise(r) * 0.05f;
            }
            LowPass(d, 400);
            return MakeClip("heladera", d, peak: 0.3f);
        }

        static AudioClip TvHum()
        {
            var d = Buf(2f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                d[i] = Mathf.Sin(2 * Mathf.PI * 15734 * t) * 0.2f + Mathf.Sin(2 * Mathf.PI * 60 * t) * 0.3f;
            }
            return MakeClip("zumbido_tele", d, peak: 0.15f);
        }

        static AudioClip WaterPour()
        {
            var r = new System.Random(89);
            var d = Buf(2.2f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                d[i] = Noise(r) * Mathf.Min(1f, t * 5f) * Mathf.Min(1f, (2.2f - t) * 4f) * (0.7f + 0.3f * Mathf.Sin(t * 60f));
            }
            LowPass(d, 2500);
            HighPass(d, 400);
            AddTone(d, 0, 2.2f, 500, 0.05f, 0.5f, 1100); // se va llenando el vaso
            return MakeClip("agua", d, peak: 0.5f);
        }

        /// <summary>Argollas que corren por el barral y la tela atrás.</summary>
        static AudioClip CurtainSlide()
        {
            var r = new System.Random(101);
            var d = Buf(0.95f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                d[i] = Noise(r) * 0.5f * Mathf.Sin(Mathf.Clamp01(t / 0.9f) * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(t * 70f));
            }
            LowPass(d, 2200);
            HighPass(d, 300);
            for (int i = 0; i < 11; i++)
            {
                float s = 0.04f + i * 0.068f + (float)r.NextDouble() * 0.03f;
                AddTone(d, s, 0.08f, 2600 + (float)r.NextDouble() * 1600, 0.16f, 60f);
                AddNoiseBurst(d, r, s, 0.01f, 0.2f, 400f);
            }
            return MakeClip("cortina", d, peak: 0.5f);
        }

        static AudioClip Handle()
        {
            var r = new System.Random(103);
            var d = Buf(0.5f);
            foreach (float s in new[] { 0f, 0.13f, 0.3f })
            {
                AddNoiseBurst(d, r, s, 0.02f, 0.8f, 250f);
                AddTone(d, s, 0.06f, 1450, 0.3f, 70f);
                AddTone(d, s, 0.08f, 420, 0.4f, 50f);
            }
            return MakeClip("picaporte", d, peak: 0.6f);
        }

        static AudioClip Cloth()
        {
            var r = new System.Random(107);
            var d = Buf(0.45f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate / 0.45f;
                d[i] = Noise(r) * Mathf.Sin(t * Mathf.PI) * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(t * 9f)));
            }
            LowPass(d, 1800);
            HighPass(d, 250);
            return MakeClip("tela", d, peak: 0.5f);
        }

        /// <summary>Chorro parejo que se repite sin cortes.</summary>
        static AudioClip TapLoop()
        {
            var r = new System.Random(109);
            const float loop = 2f, fade = 0.2f;
            var raw = Buf(loop + fade);
            for (int i = 0; i < raw.Length; i++) raw[i] = Noise(r) * (0.8f + 0.2f * Mathf.Sin((float)i / Rate * 31f));
            LowPass(raw, 3200);
            HighPass(raw, 500);
            var d = Buf(loop);
            int f = (int)(fade * Rate);
            for (int i = 0; i < d.Length; i++) d[i] = i < f ? Mathf.Lerp(raw[d.Length + i < raw.Length ? d.Length + i : i], raw[i], (float)i / f) : raw[i];
            return MakeClip("canilla", d, peak: 0.4f);
        }

        static AudioClip Flush()
        {
            var r = new System.Random(113);
            var d = Buf(5.5f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                float rush = Mathf.Clamp01(t * 6f) * Mathf.Exp(-Mathf.Max(0f, t - 1.4f) * 1.6f);
                float fill = 0.16f * Mathf.Clamp01((t - 1.5f) * 2f) * Mathf.Clamp01((5.4f - t) * 2f);
                d[i] = Noise(r) * (rush * (0.75f + 0.25f * Mathf.Sin(t * 38f + Mathf.Sin(t * 9f) * 3f)) + fill);
            }
            LowPass(d, 1900);
            HighPass(d, 120);
            AddNoiseBurst(d, r, 0, 0.02f, 0.5f, 200f);
            return MakeClip("cisterna", d, peak: 0.6f);
        }

        /// <summary>Mi menor rasgueado despacio, con la guitarra desenchufada.</summary>
        static AudioClip Chord()
        {
            var r = new System.Random(127);
            var d = Buf(3.5f);
            float[] notes = { 82.4f, 123.5f, 164.8f, 196f, 246.9f, 329.6f };
            for (int s = 0; s < notes.Length; s++)
            {
                // Cuerda pulsada (Karplus-Strong): ruido que da vueltas y se va apagando
                int n = Mathf.RoundToInt(Rate / notes[s]), start = (int)(s * 0.045f * Rate), p = 0;
                var line = new float[n];
                for (int i = 0; i < n; i++) line[i] = Noise(r);
                for (int i = start; i < d.Length; i++)
                {
                    float a = line[p], b = line[(p + 1) % n];
                    d[i] += a * 0.3f;
                    line[p] = (a + b) * 0.4985f;
                    p = (p + 1) % n;
                }
            }
            HighPass(d, 180);
            int tail = Rate / 2;
            for (int i = 0; i < tail; i++) d[d.Length - 1 - i] *= (float)i / tail;
            return MakeClip("acorde", d, peak: 0.5f);
        }

        static AudioClip FridgeSeal()
        {
            var r = new System.Random(131);
            var d = Buf(0.5f);
            AddNoiseBurst(d, r, 0, 0.12f, 0.5f, 35f);
            AddTone(d, 0.02f, 0.2f, 130, 0.8f, 22f, 90);
            LowPass(d, 1500);
            AddTone(d, 0.16f, 0.12f, 2900, 0.06f, 30f);
            AddTone(d, 0.2f, 0.15f, 3400, 0.05f, 30f);
            return MakeClip("heladera_abrir", d, peak: 0.5f);
        }

        static AudioClip Gulp()
        {
            var d = Buf(1.7f);
            foreach (float s in new[] { 0.05f, 0.6f, 1.15f })
            {
                AddTone(d, s, 0.12f, 210, 0.8f, 20f, 520);
                AddTone(d, s + 0.13f, 0.1f, 340, 0.5f, 30f, 160);
            }
            LowPass(d, 900);
            return MakeClip("trago", d, peak: 0.5f);
        }

        static AudioClip Yawn()
        {
            var r = new System.Random(97);
            var d = Buf(2.4f);
            double ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate;
                float x = t / 2.4f;
                float f = Mathf.Lerp(220, 140, x);
                ph += 2 * Math.PI * f / Rate;
                float env = Mathf.Sin(Mathf.PI * x);
                d[i] = (Saw(ph) * 0.4f + Noise(r) * 0.6f) * env;
            }
            LowPass(d, 1100);
            return MakeClip("bostezo", d, peak: 0.4f);
        }

        static AudioClip Static()
        {
            var r = new System.Random(101);
            var d = Buf(2f);
            for (int i = 0; i < d.Length; i++) d[i] = Noise(r);
            HighPass(d, 1500);
            return MakeClip("estatica", d, peak: 0.4f);
        }
    }
}
