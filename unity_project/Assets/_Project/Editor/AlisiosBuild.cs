using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CapyMergeDefense.EditorTools
{
#if UNITY_ANDROID
    // Unity's mainTemplate.gradle configures unityLibrary. The application
    // module performs the final JNI merge, including transitive AARs.
    public sealed class AlisiosLauncher : UnityEditor.Android.IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string launcher = Path.GetFullPath(Path.Combine(path, "..", "launcher", "build.gradle"));
            const string rule = "android { packaging { jniLibs.pickFirsts.add('**/libc++_shared.so') } }";
            if (!File.Exists(launcher))
                throw new BuildFailedException("No se encontró el módulo launcher para Android.");
            if (!File.ReadAllText(launcher).Contains(rule))
                File.AppendAllText(launcher, Environment.NewLine + rule + Environment.NewLine);
        }
    }
#endif

    // Stage outside Assets to avoid Unity re-importing GLB, GDScript or WAV files.
    public sealed class AlisiosBuild : BuildPlayerProcessor, IPostprocessBuildWithReport
    {
        public override void PrepareForBuild(BuildPlayerContext context)
        {
            var target=context.BuildPlayerOptions.target;
            if(target!=BuildTarget.Android && target!=BuildTarget.StandaloneWindows64) return;
            if(target==BuildTarget.Android)
            {
                string[] scenes=context.BuildPlayerOptions.scenes;
                BuildPlaytest.ValidateFullGame(scenes!=null && scenes.Length>0 ? scenes[0] : null);
            }
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
            string source=Path.Combine(root,"godot_alisios");
            string folder=Path.Combine(root,"unity_project","Library","Alisios");
            Directory.CreateDirectory(folder);
            string zip=Path.Combine(folder,"Alisios.zip");
            Pack(source,zip);
            context.AddAdditionalPathToStreamingAssets(zip,"Alisios.zip");
            foreach(string file in new[]{"Godot.txt","Godot-terceros.txt"})
                context.AddAdditionalPathToStreamingAssets(Path.Combine(root,"docs","licencias",file),file);
            if(target==BuildTarget.StandaloneWindows64)
            {
                var exe=Environment.GetEnvironmentVariable("CAPY_GODOT_WINDOWS");
                if(string.IsNullOrWhiteSpace(exe))
                {
                    var app=Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                    exe=Path.Combine(app,"Godot","export_templates","4.8.stable","windows_release_x86_64.exe");
                }
                if(!File.Exists(exe)) throw new BuildFailedException(
                    "Instala las plantillas oficiales de Godot 4.8 o indica la plantilla Windows x64 en CAPY_GODOT_WINDOWS.");
                context.AddAdditionalPathToStreamingAssets(exe,"Alisios.exe");
            }
        }

        // Runs for builds initiated by Unity Build Automation as well as local builds.
        public void OnPostprocessBuild(BuildReport report)
        {
            if(report.summary.platform!=BuildTarget.Android) return;
            string output=report.summary.outputPath;
            if(!output.EndsWith(".apk",StringComparison.OrdinalIgnoreCase) &&
               !output.EndsWith(".aab",StringComparison.OrdinalIgnoreCase)) return;
            BuildPlaytest.ValidateFullAndroidBuild(output);
        }

        public static void Pack(string source,string path)
        {
            foreach(string f in new[]{"project.godot","Puerto.tscn","Puerto.gd","Villas.bin","Villas.json","Cota.bin",
                "Nivel.bin","Carta.bin","Royale.tscn","Royale.gd","Horizonte.gd","RendimientoMovil.gd","AlaAzul.bin","AlaAzul.gd"})
                if(!File.Exists(Path.Combine(source,f))) throw new BuildFailedException("Falta Alisios/"+f);
            if(Directory.GetFiles(Path.Combine(source,"modelos"),"*.glb").Length!=7)
                throw new BuildFailedException("Se requieren los siete modelos de Alisios.");
            using var file=File.Create(path);
            using var zip=new ZipArchive(file,ZipArchiveMode.Create);
            foreach(string f in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories))
            {
                string name=f.Substring(source.Length+1).Replace('\\','/');
                if(name.StartsWith(".") || name.Contains("/.") || name.EndsWith(".uid") ||
                   name.EndsWith(".import") || name.EndsWith(".tmp")) continue;
                var entry=zip.CreateEntry(name,System.IO.Compression.CompressionLevel.Optimal);
                using var output=entry.Open();
                using var input=File.OpenRead(f);
                input.CopyTo(output);
            }
        }
    }
}
