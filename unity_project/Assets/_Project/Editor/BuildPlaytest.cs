using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CapyMergeDefense.EditorTools
{
    public static class BuildPlaytest
    {
        public static void Run()
        {
            string[] args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-capyBuildOutput");
            if (flag < 0 || flag + 1 >= args.Length)
                throw new ArgumentException("Provide an absolute -capyBuildOutput path.");

            var target = EditorUserBuildSettings.activeBuildTarget;
            bool playRelease = args.Contains("-capyPlayRelease");
            if (playRelease && target != BuildTarget.Android)
                throw new ArgumentException("Play release builds require Android.");
            string output = Path.GetFullPath(args[flag + 1]);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            if (target == BuildTarget.Android)
            {
                bool preview = args.Contains("-capyPreviewBundle");
                bool bundle = preview || playRelease;
                bool emulator = args.Contains("-capyEmulatorAbi");
                if (preview && playRelease) throw new ArgumentException("Choose either the preview bundle or the Play release.");
                if (!string.Equals(Path.GetExtension(output), bundle ? ".aab" : ".apk", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException(bundle ? "Bundle output must use .aab." : "Playtest output must use .apk.");
                if (bundle && emulator) throw new ArgumentException("The bundle only supports ARM64.");
                EditorUserBuildSettings.buildAppBundle = bundle;
                PlayerSettings.Android.optimizedFramePacing = true;
                PlayerSettings.Android.targetArchitectures = emulator
                    ? AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64
                    : AndroidArchitecture.ARM64;
            }
            else if (target != BuildTarget.StandaloneWindows64)
                throw new ArgumentException("Select Android or StandaloneWindows64 as the build target.");

            AssignAppIcon();
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("The project has no enabled scene.");
            BuildReport report;
            try
            {
                if (target == BuildTarget.Android) ConfigureAndroidSigning(playRelease);
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = target,
                    locationPathName = output,
                    scenes = scenes,
                    options = BuildOptions.None
                });
            }
            finally
            {
                if (playRelease)
                {
                    PlayerSettings.Android.keystorePass = string.Empty;
                    PlayerSettings.Android.keyaliasPass = string.Empty;
                    PlayerSettings.Android.keyaliasName = string.Empty;
                    PlayerSettings.Android.keystoreName = string.Empty;
                    PlayerSettings.Android.useCustomKeystore = false;
                }
            }
            UnityEngine.Debug.Log($"[CapyBuild] {report.summary.result} · {report.summary.totalSize} bytes · {output}");
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Build failed with {report.summary.totalErrors} errors.");
        }

        internal static void ValidateFullGame(string entry)
        {
            const string project = "Assets/_Project/";
            if (entry != project + "Scenes/ThermalGrove.unity" ||
                !AssetDatabase.GetDependencies(entry,true).Contains(project + "Scripts/Core/PortraitMatch.cs"))
                throw new BuildFailedException("La primera escena debe incluir la campaña y la cubierta de Unity.");
            string assets = Path.Combine(Application.dataPath,"_Project","Resources");
            foreach (var file in new[] { "CapyData/units_catalog.json", "CapyData/balance_curves.json",
                         "CapyData/shop_and_gacha.json", "Flight/PortWide.png", "Flight/Arsenal.bytes",
                         "Flight/Pilot.png", "Flight/DeckSkin.shader" }.Concat(
                         new[] { "Bruna","Rolo","Numa","Lila","Kiro","Yuna","Taro" }.Select(n=>"Flight/Deck"+n+".bytes")))
            {
                var asset = new FileInfo(Path.Combine(assets,file));
                if (!asset.Exists || asset.Length==0)
                    throw new BuildFailedException("Falta el recurso de Capy Battle " + file);
            }
        }

        internal static void ValidateFullAndroidBuild(string output)
        {
            using var apk = ZipFile.OpenRead(output);
            string prefix = output.EndsWith(".aab",StringComparison.OrdinalIgnoreCase) ? "base/" : "";
            string shared = prefix + "lib/arm64-v8a/libc++_shared.so";
            if (apk.Entries.Count(e => e.FullName == shared && e.Length > 0) != 1)
                throw new BuildFailedException("El paquete ARM64 debe incluir una sola biblioteca C++ compartida.");
            foreach (var path in new[] { "lib/arm64-v8a/libunity.so", "lib/arm64-v8a/libil2cpp.so",
                         "lib/arm64-v8a/libgodot_android.so", "assets/Alisios.zip", "assets/Godot.txt", "assets/Godot-terceros.txt" })
            {
                var entry = apk.GetEntry(prefix+path);
                if (entry == null || entry.Length == 0)
                    throw new BuildFailedException("Falta en la beta " + prefix+path);
            }
            // Compare in chunks, without holding a second copy of the island in memory.
            string zip = Path.Combine(Application.dataPath, "..", "Library", "Alisios", "Alisios.zip");
            using var local = File.OpenRead(zip);
            using var embedded = apk.GetEntry(prefix+"assets/Alisios.zip").Open();
            using var sha = System.Security.Cryptography.SHA256.Create();
            if (!sha.ComputeHash(local).SequenceEqual(sha.ComputeHash(embedded)))
                throw new BuildFailedException("El mapa del APK difiere del mapa empaquetado.");
            Debug.Log("Verificados la entrada de campaña, Unity, IL2CPP, Godot ARM64 y la integridad de Alisios.zip.");
        }

        private static void ConfigureAndroidSigning(bool playRelease)
        {
            if (!playRelease)
            {
                PlayerSettings.Android.useCustomKeystore = false;
                return;
            }

            string keystore = RequireSigningSetting("CAPY_UPLOAD_KEYSTORE");
            string alias = RequireSigningSetting("CAPY_UPLOAD_ALIAS");
            string storePassword = RequireSigningSetting("CAPY_UPLOAD_STORE_PASSWORD");
            string keyPassword = RequireSigningSetting("CAPY_UPLOAD_KEY_PASSWORD");
            if (!Path.IsPathFullyQualified(keystore) || !File.Exists(keystore))
                throw new InvalidOperationException("CAPY_UPLOAD_KEYSTORE must point to an existing absolute path.");
            if (string.Equals(Path.GetFileName(keystore), "debug.keystore", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(alias, "androiddebugkey", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Use the registered upload key for Google Play.");

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keystorePass = storePassword;
            PlayerSettings.Android.keyaliasPass = keyPassword;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)Math.Max(36, (int)PlayerSettings.Android.targetSdkVersion);
        }

        private static string RequireSigningSetting(string name)
        {
            string value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"Missing Play upload signing configuration: {name}.");
            return value;
        }

        [MenuItem("CAPY-BATTLE/Aplicar iconos de CAPY-BATTLE")]
        private static void AssignAppIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Resources/CapyStory/Brand/CapyIcon.png");
            if (icon == null) return;
            foreach (var target in new[] { NamedBuildTarget.Unknown, NamedBuildTarget.Standalone, NamedBuildTarget.Android })
            {
                int count = PlayerSettings.GetIconSizes(target, IconKind.Application).Length;
                if (count > 0)
                    PlayerSettings.SetIcons(target, Enumerable.Repeat(icon, count).ToArray(), IconKind.Application);
            }
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Resources/CapyStory/Brand/Adaptive/ic_launcher_foreground.png");
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Resources/CapyStory/Brand/Adaptive/ic_launcher_background.png");
            if (fg != null && bg != null)
            {
                var adaptiveKind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
                var adaptiveIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, adaptiveKind);
                for (int i = 0; i < adaptiveIcons.Length; i++)
                {
                    adaptiveIcons[i].SetTextures(bg, fg);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, adaptiveKind, adaptiveIcons);
            }
        }
    }
}
