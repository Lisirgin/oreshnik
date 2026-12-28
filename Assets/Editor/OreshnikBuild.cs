using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Oreshnik.EditorTools
{
    /// <summary>
    /// Полный конвейер сборки «Орешника»: настройка Android SDK/NDK/JDK, PlayerSettings,
    /// создание сцены и сборка APK.
    /// Вызывается из командной строки:
    /// Unity.exe -batchmode -quit -projectPath ... -buildTarget Android -executeMethod Oreshnik.EditorTools.OreshnikBuild.Build
    /// </summary>
    public static class OreshnikBuild
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ApkDir = @"D:\MultiBasa\Dev\Oreshnik-Build";
        const string ApkPath = @"D:\MultiBasa\Dev\Oreshnik-Build\Oreshnik.apk";
        const string SdkPath = @"D:\AndroidTools\sdk";
        const string JdkPath = @"D:\UNITY\6000.3.0f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK";

        public static void Build()
        {
            Debug.Log("ORESHNIK: build start");
            ConfigureAndroid();
            SetupPlayerSettings();
            SetupIcons();
            CreateScene();
            BuildApk();
            Debug.Log("ORESHNIK: build done");
        }

        /// <summary>Иконка приложения — ракета «Орешник» из Assets/Icon (генератор OreshnikIconGen).</summary>
        static void SetupIcons()
        {
            string[] paths = {
                "Assets/Icon/icon_48.png", "Assets/Icon/icon_72.png", "Assets/Icon/icon_96.png",
                "Assets/Icon/icon_144.png", "Assets/Icon/icon_192.png", "Assets/Icon/icon_512.png"
            };
            System.Collections.Generic.List<Texture2D> list = new System.Collections.Generic.List<Texture2D>();
            for (int i = 0; i < paths.Length; i++)
            {
                Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(paths[i]);
                if (t != null) list.Add(t);
            }
            if (list.Count == 0)
            {
                Debug.LogWarning("ORESHNIK: иконки не найдены в Assets/Icon");
                return;
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Android, list.ToArray(), IconKind.Application);
            Debug.Log("ORESHNIK: иконки приложения установлены (" + list.Count + " шт.)");
        }

        static void ConfigureAndroid()
        {
            EditorPrefs.SetString("AndroidSdkRoot", SdkPath);
            EditorPrefs.SetString("AndroidJdkRoot", JdkPath);
            EditorPrefs.SetString("JdkPath", JdkPath);
            EditorPrefs.SetString("AndroidNdkRoot", "");
            try
            {
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type t = asm.GetType("UnityEditor.Android.AndroidExternalToolsSettings", false);
                    if (t == null) continue;
                    SetStatic(t, "sdkRootPath", SdkPath);
                    SetStatic(t, "jdkRootPath", JdkPath);
                    SetStatic(t, "ndkRootPath", "");
                    Debug.Log("ORESHNIK: AndroidExternalToolsSettings настроен через " + asm.GetName().Name);
                    break;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("ORESHNIK: настройка AndroidExternalToolsSettings через reflection: " + e.Message);
            }
            Debug.Log("ORESHNIK: sdk=" + SdkPath + " exists=" + Directory.Exists(SdkPath) + ", jdk=" + JdkPath + " exists=" + Directory.Exists(JdkPath));
        }

        static void SetStatic(Type t, string name, string value)
        {
            PropertyInfo p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
            if (p != null && p.CanWrite) { p.SetValue(null, value); return; }
            FieldInfo f = t.GetField(name, BindingFlags.Public | BindingFlags.Static);
            if (f != null) f.SetValue(null, value);
        }

        static void SetupPlayerSettings()
        {
            PlayerSettings.companyName = "Angry Cat Game Prod";
            PlayerSettings.productName = "ОРЕШНИК";
            PlayerSettings.bundleVersion = "2.14";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.angrycatgameprod.oreshnik");
            PlayerSettings.Android.bundleVersionCode = 26;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // ARM64 есть только у IL2CPP (Mono в Unity 6000.3 несёт лишь armeabi-v7a).
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;

            // Подпись релизным ключом Angry Cat Game Prod (пути/пароли — в D:\AndroidTools\keystores\keystore.properties).
            const string ksPath = @"D:\AndroidTools\keystores\angrycatgameprod.jks";
            if (File.Exists(ksPath))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = "AngryCatProd#2026";
                PlayerSettings.Android.keyaliasName = "angrycatgameprod";
                PlayerSettings.Android.keyaliasPass = "AngryCatProd#2026";
                Debug.Log("ORESHNIK: подпись — angrycatgameprod");
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.LogWarning("ORESHNIK: keystore не найден — будет debug-подпись");
            }

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.SplashScreen.backgroundColor = new Color(0.024f, 0.039f, 0.11f, 1f);
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            AssetDatabase.SaveAssets();
            Debug.Log("ORESHNIK: player settings ok");
        }

        static void CreateScene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts"))
                AssetDatabase.CreateFolder("Assets", "Scripts");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.024f, 0.039f, 0.11f, 1f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            GameObject gameGo = new GameObject("OreshnikGame");
            gameGo.AddComponent<Oreshnik.OreshnikGame>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("ORESHNIK: scene created " + ScenePath);
        }

        static void BuildApk()
        {
            Directory.CreateDirectory(ApkDir);
            if (File.Exists(ApkPath)) File.Delete(ApkPath);

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport rep = BuildPipeline.BuildPlayer(opts);
            BuildSummary s = rep.summary;
            Debug.Log("ORESHNIK_BUILD_RESULT: " + s.result + " errors=" + s.totalErrors + " warnings=" + s.totalWarnings
                      + " size=" + s.totalSize + " time=" + s.totalTime);
            if (s.result != BuildResult.Succeeded)
                throw new Exception("ORESHNIK_BUILD_FAILED " + s.result + " errors=" + s.totalErrors);
            Debug.Log("ORESHNIK: apk exists=" + File.Exists(ApkPath) + " bytes=" + (File.Exists(ApkPath) ? new FileInfo(ApkPath).Length : 0));
        }
    }
}
