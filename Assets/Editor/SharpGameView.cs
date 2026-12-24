using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace HoverRacer
{
    /// On screens with Windows scaling, Unity's Game panel draws at a lower resolution and stretches it.
    /// This turns that off, so the panel shows real pixels.
    [InitializeOnLoad]
    static class SharpGameView
    {
        static SharpGameView() { EditorApplication.playModeStateChanged += Apply; }

        static void Apply(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode) return;
            System.Type type = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
            PropertyInfo low = type == null ? null : type.GetProperty("lowResolutionForAspectRatios",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (low == null || !low.CanWrite) return;
            foreach (Object view in Resources.FindObjectsOfTypeAll(type))
            {
                low.SetValue(view, false);
                ((EditorWindow)view).Repaint();
            }
        }
    }
}
