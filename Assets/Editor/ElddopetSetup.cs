using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Elddopet.EditorTools
{
    /// <summary>
    /// First time the project opens: creates Assets/Scenes/Main.unity, adds it to Build Settings and
    /// configures Android (package name, portrait, IL2CPP + ARM64). Re-run from the menu: Elddopet → Konfigurera projektet.
    /// The game itself is built entirely from code (see Game.cs), so the scene stays empty.
    /// </summary>
    [InitializeOnLoad]
    public static class ElddopetSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static ElddopetSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(ScenePath) || PlayerSettings.productName != "Elddopet" || !SessionState.GetBool("elddopet_icon", false))
                {
                    SessionState.SetBool("elddopet_icon", true);
                    Configure();
                }
            };
        }

        [MenuItem("Elddopet/Konfigurera projektet")]
        public static void Configure()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var cam = new GameObject("Main Camera") { tag = "MainCamera" };
                var c = cam.AddComponent<Camera>();
                c.orthographic = true;
                c.orthographicSize = 10f;
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = Color.black;
                cam.transform.position = new Vector3(0, 0, -10);
                cam.AddComponent<AudioListener>();
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "Gublijare Production";
            PlayerSettings.productName = "Elddopet";
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gublijare.elddopet");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.gublijare.elddopet");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.iOS.microphoneUsageDescription = "Elddopet lyssnar när du blåser på kolen.";
            PlayerSettings.runInBackground = false;

            // App icon: kettle grill with flames, a burger and the grill chef's hat
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/elddopet_icon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            if (!EditorSceneManager.GetActiveScene().path.Equals(ScenePath))
                EditorSceneManager.OpenScene(ScenePath);

            Debug.Log("Elddopet: projektet är konfigurerat. Tryck Play (Space = blås, piltangenter = luta, F = flippa, Q/E = vrid).");
        }
    }

    /// <summary>Pixel art must stay crisp: no resizing to power of two, no mipmaps, no compression, point filtering.</summary>
    public class ElddopetImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Art/") && !assetPath.StartsWith("Assets/Icon/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
