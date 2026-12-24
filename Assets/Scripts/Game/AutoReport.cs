using System.IO;
using UnityEngine;

namespace HoverRacer
{
    /// While auto drive runs: tries each ray tracing level, writes fps and errors to Logs/auto-drive.txt
    /// and saves full-size pictures next to it.
    public class AutoReport : MonoBehaviour
    {
        const float Warm = 3f, Measure = 9f;

        public NightLook look;
        string folder;
        float clock;
        int frames, level = -1, shots;
        bool done;
        RenderTexture full;

        void Start()
        {
            folder = Path.Combine(Application.dataPath, "../Logs");
            Directory.CreateDirectory(folder);
            File.WriteAllText(LogFile, SystemInfo.graphicsDeviceName + ", measured at 1920x1080, Game panel " + Screen.width + "x" + Screen.height + "\n");
            full = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            look.camera.targetTexture = full; // always test at real 1080p, whatever size the panel is
            Application.logMessageReceived += OnLog;
            QualitySettings.vSyncCount = 0;
            Next();
        }

        string LogFile { get { return Path.Combine(folder, "auto-drive.txt"); } }

        void OnDestroy() { Application.logMessageReceived -= OnLog; }

        void OnLog(string text, string stack, LogType type)
        {
            if (type != LogType.Log) File.AppendAllText(LogFile, type + ": " + text + "\n");
        }

        void Next() { level++; clock = 0f; frames = 0; shots = 0; if (level < 3) look.SetLevel(level); else { look.SetLevel(1); look.camera.targetTexture = null; done = true; } }

        void Save(string path)
        {
            RenderTexture old = RenderTexture.active;
            RenderTexture.active = full;
            var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            RenderTexture.active = old;
            File.WriteAllBytes(path, t.EncodeToPNG());
            Destroy(t);
        }

        void Update()
        {
            if (done) return;
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.25f); // ignore one-time shader loading
            if (clock > Warm) frames++;
            if (clock > Warm + 2f + shots * 3f && shots < 3)
                Save(Path.Combine(folder, "auto-" + level + "-" + shots++ + ".png"));
            if (clock < Warm + Measure) return;
            File.AppendAllText(LogFile, look.LevelName + ": " + (frames / (clock - Warm)).ToString("0") + " fps\n");
            Next();
        }
    }
}
