using System;
using UnityEngine;

namespace JuegoDeMiedo
{
    /// <summary>
    /// Pantalla de Opciones (la usan el menú principal y el menú de pausa).
    /// Volumen por canal, mouse y subtítulos. Sin opciones gráficas, a propósito.
    /// </summary>
    public static class OptionsPanel
    {
        public static GameObject Build(Transform parent, Action onBack)
        {
            var root = UIKit.Panel("Opciones", parent, new Color(0, 0, 0, 0.92f)).gameObject;

            var title = UIKit.Label(root.transform, "OPCIONES", 52, TextAnchor.MiddleCenter, UIKit.TextColor, FontStyle.Bold);
            title.rectTransform.anchoredPosition = new Vector2(0, 455);
            title.rectTransform.sizeDelta = new Vector2(900, 80);

            var col = UIKit.Column("Lista", root.transform, new Vector2(820, 800), new Vector2(0, -15), 2);

            var sub = UIKit.Label(col, "Sonido", 30, TextAnchor.MiddleLeft, UIKit.DimText, FontStyle.Bold);
            sub.rectTransform.sizeDelta = new Vector2(820, 44);
            UIKit.Slider(UIKit.Row(col, "Volumen general"), 0, 1, GameSettings.MasterVolume, v => GameSettings.MasterVolume = v);
            UIKit.Slider(UIKit.Row(col, "Ambiente"), 0, 1, GameSettings.AmbienceVolume, v => GameSettings.AmbienceVolume = v);
            UIKit.Slider(UIKit.Row(col, "Efectos y sustos"), 0, 1, GameSettings.EffectsVolume, v => GameSettings.EffectsVolume = v);
            UIKit.Slider(UIKit.Row(col, "Voces"), 0, 1, GameSettings.VoiceVolume, v => GameSettings.VoiceVolume = v);
            UIKit.Slider(UIKit.Row(col, "Música"), 0, 1, GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);

            var sub2 = UIKit.Label(col, "Controles", 30, TextAnchor.MiddleLeft, UIKit.DimText, FontStyle.Bold);
            sub2.rectTransform.sizeDelta = new Vector2(820, 56);
            UIKit.Slider(UIKit.Row(col, "Sensibilidad del mouse"), 0.02f, 0.25f, GameSettings.MouseSensitivity, v => GameSettings.MouseSensitivity = v);
            UIKit.Cycle(UIKit.Row(col, "Invertir mouse vertical"), new[] { "No", "Sí" }, GameSettings.InvertY ? 1 : 0, i => GameSettings.InvertY = i == 1);

            var sub3 = UIKit.Label(col, "Pantalla", 30, TextAnchor.MiddleLeft, UIKit.DimText, FontStyle.Bold);
            sub3.rectTransform.sizeDelta = new Vector2(820, 56);
            UIKit.Slider(UIKit.Row(col, "Brillo"), 0, 1, GameSettings.Brightness, v => GameSettings.Brightness = v);
            UIKit.Cycle(UIKit.Row(col, "Tamaño de los subtítulos"), new[] { "Chico", "Mediano", "Grande" }, GameSettings.SubtitleSize, i => GameSettings.SubtitleSize = i);
            UIKit.Cycle(UIKit.Row(col, "Mostrar qué hacer"), new[] { "No", "Sí" }, GameSettings.ShowObjectives ? 1 : 0, i => GameSettings.ShowObjectives = i == 1);

            var back = UIKit.Button(root.transform, "Volver", onBack);
            ((RectTransform)back.transform).anchoredPosition = new Vector2(0, -470);
            return root;
        }
    }
}
