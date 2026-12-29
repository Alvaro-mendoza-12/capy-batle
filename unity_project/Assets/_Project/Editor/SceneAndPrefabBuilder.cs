using System.IO;
using CapyMergeDefense.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CapyMergeDefense.EditorTools
{
    public static class SceneAndPrefabBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/ThermalGrove.unity";

        [MenuItem("Capy Merge Defense/Preparar escena de Aguas de Junco")]
        public static void BuildMvpScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            ImportCatalogs();
            Directory.CreateDirectory("Assets/_Project/Scenes");
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Cámara", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(23, 44, 39, 255);
            camera.orthographic = true;

            var match = new GameObject("Defensa de Aguas de Junco");
            match.AddComponent<GameBootstrap>();
            match.AddComponent<PortraitMatch>();

            PlayerSettings.productName = "Capy Merge Defense";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.defaultScreenWidth = 960;
            PlayerSettings.defaultScreenHeight = 540;
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            string androidId = PlayerSettings.GetApplicationIdentifier(android);
            if (string.IsNullOrEmpty(androidId) || androidId.StartsWith("com.DefaultCompany") || androidId == "com.Company.ProductName")
                PlayerSettings.SetApplicationIdentifier(android, "com.capymergedefense.game");

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("No se pudo guardar " + ScenePath);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Capy Merge Defense] Escena preparada en " + ScenePath);
        }

        private static void ImportCatalogs()
        {
            string source = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "data"));
            const string output = "Assets/_Project/Resources/CapyData";
            Directory.CreateDirectory(output);
            foreach (string name in new[] { "units_catalog.json", "balance_curves.json", "shop_and_gacha.json" })
                File.Copy(Path.Combine(source, name), Path.Combine(output, name), true);
        }
    }
}
