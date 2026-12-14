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

        static string PathFor(int slot) => Path.Combine(Application.persistentDataPath, $"partida_{slot + 1}.json");

        public static bool Exists(int slot) => File.Exists(PathFor(slot));

        public static GameState Load(int slot)
        {
            try
            {
                if (!Exists(slot)) return null;
                return JsonUtility.FromJson<GameState>(File.ReadAllText(PathFor(slot)));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Guardado] No se pudo leer el slot " + (slot + 1) + ": " + e.Message);
                return null;
            }
        }

        public static void Save(int slot, GameState state)
        {
            if (slot < 0 || state == null) return;
            state.savedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            File.WriteAllText(PathFor(slot), JsonUtility.ToJson(state, true));
            Debug.Log($"[Guardado] Slot {slot + 1}: {GameState.CheckpointLabel(state.Checkpoint)}");
        }

        public static void Delete(int slot)
        {
            if (Exists(slot)) File.Delete(PathFor(slot));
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
