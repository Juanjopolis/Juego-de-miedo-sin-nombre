using System;
using System.IO;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>Los momentos de la noche donde el juego se guarda solo.</summary>
    public enum Checkpoint
    {
        Cena = 0,            // 22:30
        Rituales = 1,        // 23:00
        NoPuedoDormir = 2,   // 00:00 (celular, audio de Abu, vaso, figura en la puerta)
        Silueta = 3,         // 00:30
        Paquete = 4,         // 01:00
        PorUnaCabeza = 5,    // 01:45
        AguaYCampera = 6,    // 02:15 (+ foco quemado, pensamiento de las 2:45)
        Tormenta = 7,        // 03:00 (Gordito, pis)
        Gotera = 8,          // 03:45 (bowl, mamá atrás, rituales rotos)
        MamaDesaparece = 9,  // 04:30
        Pasillo = 10,        // 04:45
        CalmaFalsa = 11,     // 05:15 (screamer y final)
    }

    /// <summary>
    /// Todo lo que pasó en la partida. Es lo que se guarda en cada slot.
    /// </summary>
    [Serializable]
    public class GameState
    {
        public string nombre;       // el que le puso el jugador ("" = "Partida 1")
        public int checkpoint;
        public string savedAt;      // fecha real en la que se guardó
        public float playSeconds;   // tiempo jugado

        // Rituales (bien = true)
        public bool espejoTapado;
        public bool sillaConCosas;
        public bool cortinaCerrada;

        // Detalles para el final alternativo
        public bool escuchoAudioAbu;
        public bool decidioAudioAbu;
        public bool vioPaquete;
        public bool abrioVentanaGordito;
        public bool seSacoMedias;
        public bool bowlBajoGotera;

        // Final
        public bool eligioMama;

        public Checkpoint Checkpoint => (Checkpoint)checkpoint;

        public static GameState Current { get; set; }
        public static int CurrentSlot { get; set; } = -1;

        /// <summary>Partida que el menú pidió cargar al entrar a la escena de la casa.</summary>
        public static bool PendingLoad { get; set; }

        public static GameState NewGame() => new GameState { checkpoint = 0 };

        public static string CheckpointLabel(Checkpoint c) => c switch
        {
            Checkpoint.Cena => "22:30 · La cena",
            Checkpoint.Rituales => "23:00 · Los rituales",
            Checkpoint.NoPuedoDormir => "00:00 · No puedo dormir",
            Checkpoint.Silueta => "00:30 · La ventana",
            Checkpoint.Paquete => "01:00 · El paquete",
            Checkpoint.PorUnaCabeza => "01:45 · La tele",
            Checkpoint.AguaYCampera => "02:15 · Agua",
            Checkpoint.Tormenta => "03:00 · Tormenta",
            Checkpoint.Gotera => "03:45 · La gotera",
            Checkpoint.MamaDesaparece => "04:30 · Mamá",
            Checkpoint.Pasillo => "04:45 · El pasillo",
            Checkpoint.CalmaFalsa => "05:15 · Calma",
            _ => c.ToString(),
        };
    }

    /// <summary>Guarda y carga partidas en 3 slots (archivos JSON en la carpeta de datos del juego).</summary>
    public static class SaveSystem
    {
        public const int SlotCount = 3;

        static string PathFor(int slot) => Path.Combine(Folder, $"partida_{slot + 1}.json");

        static string folder;
        /// <summary>La carpeta de guardados ("-guardados carpeta" la cambia, para probar sin tocar las partidas de verdad).</summary>
        public static string Folder
        {
            get
            {
                if (folder != null) return folder;
                var args = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(args, "-guardados");
                return folder = i >= 0 && i + 1 < args.Length ? args[i + 1] : Application.persistentDataPath;
            }
        }

        static string BackupFor(int slot) => PathFor(slot) + ".bak";

        /// <summary>Hay una partida que se puede leer en ese lugar.</summary>
        public static bool Exists(int slot) => Load(slot) != null;

        /// <summary>El nombre que le puso el jugador, o "Partida 1".</summary>
        public static string NameOf(int slot, GameState s) => s == null || string.IsNullOrWhiteSpace(s.nombre) ? "Partida " + (slot + 1) : s.nombre;

        /// <summary>Lee la partida. Si el archivo quedó roto (un corte de luz), usa la copia anterior.</summary>
        public static GameState Load(int slot) => Read(PathFor(slot)) ?? Read(BackupFor(slot));

        static GameState Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (json.IndexOf('{') < 0) { Debug.LogWarning("[Guardado] Archivo vacío o roto: " + Path.GetFileName(path)); return null; }
                var s = JsonUtility.FromJson<GameState>(json);
                if (s != null) s.checkpoint = Mathf.Clamp(s.checkpoint, 0, (int)Checkpoint.CalmaFalsa);
                return s;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Guardado] No se pudo leer " + Path.GetFileName(path) + ": " + e.Message);
                return null;
            }
        }

        public static DateTime LastPlayed(int slot)
        {
            string p = Read(PathFor(slot)) != null ? PathFor(slot) : BackupFor(slot);
            return File.Exists(p) ? File.GetLastWriteTime(p) : DateTime.MinValue;
        }

        public static void Save(int slot, GameState state)
        {
            if (slot < 0 || state == null) return;
            state.savedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            if (Write(slot, state)) Debug.Log($"[Guardado] Slot {slot + 1}: {GameState.CheckpointLabel(state.Checkpoint)}");
        }

        public static void Rename(int slot, string name)
        {
            var s = Load(slot);
            if (s == null) return;
            s.nombre = name;
            Write(slot, s);
        }

        /// <summary>
        /// Escribe primero en un archivo aparte y recién cuando está entero en el disco lo cambia por el bueno:
        /// si se corta la luz en el medio, la partida anterior sigue estando.
        /// </summary>
        static bool Write(int slot, GameState state)
        {
            string path = PathFor(slot), temp = path + ".tmp";
            try
            {
                byte[] data = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(state, true));
                using (var f = new FileStream(temp, FileMode.Create, FileAccess.Write))
                {
                    f.Write(data, 0, data.Length);
                    f.Flush(true);
                }
                bool good = Read(path) != null; // una copia rota no pisa a la buena
                if (good) File.Copy(path, BackupFor(slot), true);
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Guardado] No se pudo guardar el slot " + (slot + 1) + ": " + e.Message);
                return false;
            }
        }

        public static void Delete(int slot)
        {
            foreach (var p in new[] { PathFor(slot), BackupFor(slot), PathFor(slot) + ".tmp" })
                if (File.Exists(p)) File.Delete(p);
        }

        /// <summary>Guarda la partida actual en su slot, en el punto indicado.</summary>
        public static void SaveCheckpoint(Checkpoint c)
        {
            var s = GameState.Current;
            if (s == null) return;
            s.checkpoint = (int)c;
            Save(GameState.CurrentSlot, s);
        }
    }
}
