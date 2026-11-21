using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CapyMergeDefense.EditorTools
{
    internal static class CaptureGameView
    {
        [MenuItem("Capy Merge Defense/Guardar captura del juego _F10")]
        private static void Capture()
        {
            if (!EditorApplication.isPlaying) return;
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "playtest", "capturas"));
            Directory.CreateDirectory(directory);
            string name = $"Capy-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png";
            int scale = Screen.width <= 540 && Screen.height <= 960 ? 2 : 1;
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, name), scale);
        }

        [MenuItem("Capy Merge Defense/Guardar captura del juego _F10", true)]
        private static bool CanCapture() => EditorApplication.isPlaying;
    }
}
