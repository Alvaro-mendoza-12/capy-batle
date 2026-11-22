using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Audio;

namespace CapyMergeDefense.EditorTools
{
    /// <summary>
    /// Batch Studio Mobile Optimizer:
    /// 1. Creates the real Resources/CapyAudio/CapyMixer.mixer with Master -> Music / SFX / Ambience / UI groups.
    /// 2. Reimports all project PNGs and WAVs so CapyArtImporter writes Android ASTC_4x4/6x6
    ///    and Streaming/Vorbis/ADPCM overrides directly to every .meta file.
    /// </summary>
    public static class StudioMobileOptimizer
    {
        private const string MixerPath = "Assets/_Project/Resources/CapyAudio/CapyMixer.mixer";

        [MenuItem("CAPY-BATTLE/Optimizar Audio, Mixer y Texturas Móviles")]
        public static void Run()
        {
            EnsureAudioMixerAsset();
            OptimizeAudioClips();
            OptimizeTextures();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            VerifyResults();
        }

        public static void EnsureAudioMixerAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (existing != null &&
                existing.FindMatchingGroups("Music").Length > 0 &&
                existing.FindMatchingGroups("SFX").Length > 0 &&
                existing.FindMatchingGroups("Ambience").Length > 0 &&
                existing.FindMatchingGroups("UI").Length > 0)
            {
                Debug.Log("[StudioOptimizer] CapyMixer.mixer already valid with all 4 child buses.");
                return;
            }

            if (File.Exists(MixerPath))
                AssetDatabase.DeleteAsset(MixerPath);

            Assembly editorAsm = typeof(AssetDatabase).Assembly;
            Type controllerType = editorAsm.GetType("UnityEditor.Audio.AudioMixerController");
            if (controllerType == null)
                throw new InvalidOperationException("UnityEditor.Audio.AudioMixerController type not found.");

            MethodInfo createMethod = controllerType.GetMethod("CreateMixerControllerAtPath",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (createMethod == null)
                throw new InvalidOperationException("CreateMixerControllerAtPath method not found.");

            object controller = createMethod.Invoke(null, new object[] { MixerPath });
            if (controller == null)
                throw new InvalidOperationException("Failed to create AudioMixerController at " + MixerPath);

            PropertyInfo masterProp = controllerType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            object masterGroup = masterProp?.GetValue(controller);

            MethodInfo createGroupMethod = controllerType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == "CreateNewGroup" && m.GetParameters().Length == 2);
            MethodInfo addChildMethod = controllerType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == "AddChildToParent" && m.GetParameters().Length == 2);

            if (masterGroup == null || createGroupMethod == null || addChildMethod == null)
                throw new InvalidOperationException("Missing AudioMixerController group creation APIs.");

            foreach (string busName in new[] { "Music", "SFX", "Ambience", "UI" })
            {
                object child = createGroupMethod.Invoke(controller, new object[] { busName, false });
                addChildMethod.Invoke(controller, new object[] { child, masterGroup });
            }

            EditorUtility.SetDirty((UnityEngine.Object)controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath, ImportAssetOptions.ForceUpdate);
            Debug.Log("[StudioOptimizer] Created CapyMixer.mixer with Master -> Music / SFX / Ambience / UI.");
        }

        private static void OptimizeAudioClips()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Resources/CapyAudio" });
            int count = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) continue;
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    count++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            Debug.Log($"[StudioOptimizer] Reimported {count} audio clips with Streaming/Vorbis & ADPCM.");
        }

        private static void OptimizeTextures()
        {
            string[] roots =
            {
                "Assets/_Project/Resources/CapyV2",
                "Assets/_Project/Resources/CapyStory",
                "Assets/_Project/Resources/CapyArt"
            };
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", roots);
            int reimported = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                    if (AssetImporter.GetAtPath(path) is TextureImporter ti)
                    {
                        ti.SaveAndReimport();
                        reimported++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            Debug.Log($"[StudioOptimizer] Optimized and reimported {reimported} PNG textures with Android ASTC overrides.");
        }

        private static void VerifyResults()
        {
            var mixer = Resources.Load<AudioMixer>("CapyAudio/CapyMixer");
            if (mixer == null)
                throw new InvalidOperationException("Verification failed: Resources.Load<AudioMixer>('CapyAudio/CapyMixer') returned null!");
            foreach (string bus in new[] { "Music", "SFX", "Ambience", "UI" })
            {
                if (mixer.FindMatchingGroups(bus).Length == 0)
                    throw new InvalidOperationException($"Verification failed: AudioMixer missing group '{bus}'!");
            }

            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[]
            {
                "Assets/_Project/Resources/CapyV2",
                "Assets/_Project/Resources/CapyStory",
                "Assets/_Project/Resources/CapyArt"
            });
            int astc4 = 0, astc6 = 0, nonAstc = 0;
            foreach (string g in texGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (AssetImporter.GetAtPath(p) is TextureImporter ti)
                {
                    var android = ti.GetPlatformTextureSettings("Android");
                    if (android.overridden && android.format == TextureImporterFormat.ASTC_4x4) astc4++;
                    else if (android.overridden && android.format == TextureImporterFormat.ASTC_6x6) astc6++;
                    else nonAstc++;
                }
            }

            string[] audGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Resources/CapyAudio" });
            int streaming = 0, adpcm = 0;
            foreach (string g in audGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (AssetImporter.GetAtPath(p) is AudioImporter ai)
                {
                    var s = ai.GetOverrideSampleSettings("Android");
                    if (s.loadType == AudioClipLoadType.Streaming && s.compressionFormat == AudioCompressionFormat.Vorbis) streaming++;
                    else if (s.compressionFormat == AudioCompressionFormat.ADPCM) adpcm++;
                }
            }
            Debug.Log($"[StudioOptimizer] VERIFIED: Mixer=OK(4 buses), Textures ASTC_4x4={astc4}, ASTC_6x6={astc6}, Other={nonAstc}; Audio Streaming/Vorbis={streaming}, ADPCM={adpcm}");
        }
    }

    /// <summary>
    /// Strips unused Hidden/Sentis/* neural-network shader variants pulled indirectly by
    /// Editor AI packages (0 runtime references in CAPY-BATTLE), cutting Android build
    /// shader compile time, .aab size, and runtime shader memory overhead.
    /// </summary>
    internal sealed class SentisUnusedShaderStripper : IPreprocessShaders, IPreprocessComputeShaders
    {
        public int callbackOrder => 0;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (shader == null || data == null || data.Count == 0) return;
            string path = AssetDatabase.GetAssetPath(shader);
            if (shader.name.StartsWith("Hidden/Sentis/", StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(path) && path.StartsWith("Packages/com.unity.ai.inference/", StringComparison.OrdinalIgnoreCase)))
            {
                data.Clear();
            }
        }

        public void OnProcessComputeShader(ComputeShader shader, string kernelName, IList<ShaderCompilerData> data)
        {
            if (shader == null || data == null || data.Count == 0) return;
            string path = AssetDatabase.GetAssetPath(shader);
            if (shader.name.IndexOf("Sentis", StringComparison.OrdinalIgnoreCase) >= 0 ||
                (!string.IsNullOrEmpty(path) && path.StartsWith("Packages/com.unity.ai.inference/", StringComparison.OrdinalIgnoreCase)))
            {
                data.Clear();
            }
        }
    }
}
