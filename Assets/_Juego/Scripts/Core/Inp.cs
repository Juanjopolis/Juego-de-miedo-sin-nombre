using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Lectura de teclas en un solo lugar. Normalmente lee el teclado; cuando juega el robot de prueba
    /// (RobotPlayer), lee las teclas que "aprieta" el robot y no hace caso al teclado de verdad.
    /// </summary>
    public static class Inp
    {
        public static bool Robot;
        public static Vector2 Move;
        static readonly Dictionary<Key, int> pressedAt = new Dictionary<Key, int>();
        static readonly HashSet<Key> held = new HashSet<Key>();

        /// <summary>El robot aprieta una tecla: cuenta como apretada en el próximo cuadro.</summary>
        public static void Press(Key k) => pressedAt[k] = Time.frameCount + 1;
        public static void Hold(Key k, bool on) { if (on) held.Add(k); else held.Remove(k); }

        public static bool Down(Key k)
        {
            if (Robot) return pressedAt.TryGetValue(k, out int f) && f == Time.frameCount;
            var kb = Keyboard.current;
            return kb != null && kb[k].wasPressedThisFrame;
        }

        public static bool Held(Key k)
        {
            if (Robot) return held.Contains(k);
            var kb = Keyboard.current;
            return kb != null && kb[k].isPressed;
        }

        /// <summary>El mouse está tomado por el juego (o juega el robot).</summary>
        public static bool CursorOk => Robot || Cursor.lockState == CursorLockMode.Locked;
    }
}
