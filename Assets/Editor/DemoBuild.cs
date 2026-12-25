using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoverRacer
{
    /// Makes the full-screen Windows demo in a folder next to the project.
    public static class DemoBuild
    {
        const string MaterialFolder = "Assets/Resources/BuildMaterials";
        const string ScenePath = "Assets/Scenes/Demo.unity";

        static string OutFolder { get { return Path.GetFullPath("../HoverRacer Demo"); } }
        static string LogFile { get { return Path.GetFullPath("Logs/demo-build.txt"); } }

        /// Also used by "Rebuild Hover Racer.bat", with Unity closed.
        [MenuItem("Hover Racer/Build Full-Screen Demo")]
        public static void Start()
        {
            File.WriteAllText(LogFile, "started " + System.DateTime.Now + "\n");
            Run();
        }

        [MenuItem("Hover Racer/Run Full-Screen Demo")]
        static void Play() { Open(""); }

        /// Opens the demo in a window, lets it test itself, then it closes. Report: HoverRacer Demo/check
        [MenuItem("Hover Racer/Self-Check Demo")]
        static void Check() { Open("-check"); }

        static void Open(string arguments)
        {
            string exe = Path.Combine(OutFolder, "HoverRacer.exe");
            if (!File.Exists(exe)) { EditorUtility.DisplayDialog("Hover Racer", "Build the demo first.", "OK", ""); return; }
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, arguments) { WorkingDirectory = OutFolder });
        }

        static void Run()
        {
            try { Build(); }
            catch (System.Exception e) { File.AppendAllText(LogFile, "FAILED " + e + "\n"); Debug.LogException(e); }
        }

        static void Build()
        {
            SaveMaterials();
            MakeScene();

            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.SplashScreen.show = false;
            // The default (Windows.Gaming.Input) sometimes locks up at start, before a window opens
            PlayerSettings.windowsGamepadBackendHint = WindowsGamepadBackendHint.WindowsGamepadBackendHintXInput;
            PlayerSettings.bundleVersion = "1.1.0";
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Icon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            Directory.CreateDirectory(OutFolder);
            var o = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(OutFolder, "HoverRacer.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(o);
            BuildSummary sum = report.summary;
            File.AppendAllText(LogFile, sum.result + "  errors " + sum.totalErrors + "  size " + sum.totalSize / 1048576 + " MB  time " + sum.totalTime + "\n");
            foreach (BuildStep step in report.steps)
                foreach (BuildStepMessage m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) File.AppendAllText(LogFile, m.content + "\n");
        }

        /// Without these, Unity would leave out the shader versions that the game picks at run time.
        static void SaveMaterials()
        {
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            foreach (KeyValuePair<string, Material> m in new Mats().All())
            {
                string path = MaterialFolder + "/" + m.Key + ".mat";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(m.Value, path);
            }
            AssetDatabase.SaveAssets();
        }

        /// An almost empty scene. RaceGame builds everything when it starts.
        static void MakeScene()
        {
            if (File.Exists(ScenePath)) return;
            Directory.CreateDirectory("Assets/Scenes");
            Scene open = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(open.path))
            {
                // Unity cannot add a scene next to an unsaved one, so use a copy of the default scene
                EditorSceneManager.SaveScene(open, ScenePath, true);
                return;
            }
            Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(s, ScenePath);
            EditorSceneManager.CloseScene(s, true);
        }
    }
}
