using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Renglón para escribir un nombre (el de la partida). Escribe directo, sin tener que hacer clic antes.
    /// Enter acepta y Esc cancela.
    /// </summary>
    public class NameBox : MonoBehaviour
    {
        public const int MaxLength = 24;

        public System.Action<string> Accepted;
        public System.Action Cancelled;

        Text text;
        string value = "", empty = "";
        bool untouched = true; // lo primero que se escribe reemplaza el nombre viejo, como cuando está seleccionado
        float eraseAt;
        Keyboard listening;

        public string Value => value.Trim();

        public static NameBox Create(Transform parent, string current, string placeholder)
        {
            var back = UIKit.Rect("Nombre", parent).gameObject.AddComponent<Image>();
            back.color = new Color(1f, 1f, 1f, 0.07f);
            back.rectTransform.sizeDelta = new Vector2(820, 90);
            var line = UIKit.Rect("Linea", back.transform).gameObject.AddComponent<Image>();
            line.color = new Color(0.85f, 0.8f, 0.7f, 0.6f);
            line.rectTransform.anchorMin = Vector2.zero;
            line.rectTransform.anchorMax = new Vector2(1, 0);
            line.rectTransform.sizeDelta = new Vector2(0, 3);
            var box = back.gameObject.AddComponent<NameBox>();
            box.value = current ?? "";
            box.empty = placeholder;
            box.text = UIKit.Label(back.transform, "", 40);
            box.text.supportRichText = true;
            UIKit.Stretch(box.text.rectTransform, 10);
            return box;
        }

        void OnEnable()
        {
            listening = Keyboard.current;
            if (listening != null) listening.onTextInput += Typed;
        }

        void OnDisable()
        {
            if (listening != null) listening.onTextInput -= Typed;
            listening = null;
        }

        void Typed(char c)
        {
            if (char.IsControl(c) || c == '<' || c == '>') return; // < y > romperían los colores del texto
            if (untouched) value = "";
            untouched = false;
            if (value.Length < MaxLength) value += c;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.backspaceKey.wasPressedThisFrame) { Erase(); eraseAt = Time.unscaledTime + 0.4f; }
                else if (kb.backspaceKey.isPressed && Time.unscaledTime > eraseAt) { Erase(); eraseAt = Time.unscaledTime + 0.05f; }
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { Accept(); return; }
                if (kb.escapeKey.wasPressedThisFrame) { Cancelled?.Invoke(); return; }
            }
            string cursor = Time.unscaledTime % 1f < 0.55f ? "|" : "<color=#0000>|</color>";
            text.text = value.Length > 0 ? value + cursor : "<color=#777>" + empty + "</color>" + cursor;
        }

        void Erase()
        {
            untouched = false;
            if (value.Length > 0) value = value.Substring(0, value.Length - 1);
        }

        public void Accept() => Accepted?.Invoke(Value);
    }
}
