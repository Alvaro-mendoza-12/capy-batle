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
            string values = Path.Combine(path, "src", "main", "res", "values");
            Directory.CreateDirectory(values);
            // Keep the deck on screen while Android creates the other rendering surface.
            File.WriteAllText(Path.Combine(values, "capy_at_sea.xml"), @"<resources>
  <style name=""CapyAtSea"" parent=""@android:style/Theme.Material.NoActionBar.Fullscreen"">
    <item name=""android:windowDisablePreview"">true</item>
    <item name=""android:windowAnimationStyle"">@null</item>
    <item name=""android:windowBackground"">@android:color/transparent</item>
    <item name=""android:windowNoTitle"">true</item>
  </style>
</resources>");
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
                // Respect higher version codes supplied by release automation.
                const int androidVersionCode = 53;
                if (PlayerSettings.Android.bundleVersionCode < androidVersionCode)
                {
                    PlayerSettings.Android.bundleVersionCode = androidVersionCode;
                    if (PlayerSettings.bundleVersion == "2.0.0-beta.26")
                        PlayerSettings.bundleVersion = "2.0.0-beta.27";
                }
            }
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
            string source=Path.Combine(root,"godot_alisios");
            string folder=Path.Combine(root,"unity_project","Library","Alisios");
            Directory.CreateDirectory(folder);
            string zip=Path.Combine(folder,"Alisios.zip");
            Pack(source,zip,target==BuildTarget.Android);
            context.AddAdditionalPathToStreamingAssets(zip,"Alisios.zip");
            if(target==BuildTarget.Android)
            {
                var art=Path.Combine(Application.dataPath,"_Project","Resources","Flight");
                context.AddAdditionalPathToStreamingAssets(Path.Combine(art,"Cover.png"),"Embarque.png");
                context.AddAdditionalPathToStreamingAssets(Path.Combine(art,"BarlowCondensed-ExtraBoldItalic.ttf"),"Embarque.ttf");
                context.AddAdditionalPathToStreamingAssets(Path.Combine(art,"OFL.txt"),"Barlow-OFL.txt");
            }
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

        public static void Pack(string source,string path,bool mobile=false)
        {
            foreach(string f in new[]{"project.godot","Puerto.tscn","Puerto.gd","Villas.bin","Villas.json","Cota.bin",
                "Nivel.bin","Acabados.bin","Ambar.bin","Ambar.gd","Arboleda.gdshader","Carta.bin","Royale.tscn","Royale.gd","Horizonte.gd","RendimientoMovil.gd","AlaAzul.bin","AlaAzul.gd"})
                if(!File.Exists(Path.Combine(source,f))) throw new BuildFailedException("Falta Alisios/"+f);
            if(Directory.GetFiles(Path.Combine(source,"modelos"),"*.glb").Length!=7)
                throw new BuildFailedException("Se requieren los siete modelos de Alisios.");
            if(mobile)
            {
                string folder=Path.Combine(source,"movil");
                foreach(string hero in new[]{"Bruna","Rolo","Numa","Lila","Kiro","Yuna","Taro","Villas","Tejados"})
                    if(!File.Exists(Path.Combine(folder,hero+".scn")))
                        throw new BuildFailedException("Falta la escena móvil de "+hero);
                for(int i=0;i<45;i++)
                    if(!File.Exists(Path.Combine(folder,i.ToString("00")+".bin")))
                        throw new BuildFailedException("Falta la ficha móvil "+i);
            }
            using var file=File.Create(path);
            using var zip=new ZipArchive(file,ZipArchiveMode.Create);
            foreach(string f in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories))
            {
                string name=f.Substring(source.Length+1).Replace('\\','/');
                if(name.StartsWith(".") || name.Contains("/.") || name.EndsWith(".uid") ||
                   name.EndsWith(".import") || name.EndsWith(".tmp")) continue;
                if(mobile && (name=="Villas.bin" || name.StartsWith("modelos/") || name.StartsWith("fichas/"))) continue;
                if(!mobile && name.StartsWith("movil/")) continue;
                // Godot scenes and WebP thumbnails are already compressed. Keep random access cheap.
                var entry=zip.CreateEntry(name,name.StartsWith("movil/") ?
                    System.IO.Compression.CompressionLevel.NoCompression : System.IO.Compression.CompressionLevel.Optimal);
                using var output=entry.Open();
                using var input=File.OpenRead(f);
                input.CopyTo(output);
            }
        }
    }
}
