using System.IO;
using UnityEditor;
using UnityEngine;

namespace HoverRacer
{
    /// Creates the tuning file the first time the project opens, and adds a menu.
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string TuningPath = "Assets/Resources/CraftTuning.asset";

        static ProjectSetup() { EditorApplication.delayCall += CreateTuning; }

        static void CreateTuning()
        {
            if (File.Exists(TuningPath)) return;
            Directory.CreateDirectory("Assets/Resources");
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CraftTuning>(), TuningPath);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Hover Racer/Select Craft Tuning")]
        static void SelectTuning() { CreateTuning(); Selection.activeObject = AssetDatabase.LoadAssetAtPath<CraftTuning>(TuningPath); }

        [MenuItem("Hover Racer/Auto Drive")]
        static void ToggleAuto() { PlayerPrefs.SetInt(RaceGame.AutoKey, 1 - PlayerPrefs.GetInt(RaceGame.AutoKey, 0)); }

        [MenuItem("Hover Racer/Auto Drive", true)]
        static bool ShowAuto() { Menu.SetChecked("Hover Racer/Auto Drive", PlayerPrefs.GetInt(RaceGame.AutoKey, 0) == 1); return true; }

        [MenuItem("Hover Racer/Delete Saved Ghosts")]
        static void DeleteGhosts()
        {
            foreach (string f in Directory.GetFiles(Application.persistentDataPath, "ghost-*.json")) File.Delete(f);
        }
    }
}
