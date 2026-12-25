using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace HoverRacer
{
    /// Turns recorded frames into looping videos for the web page. Each line of Logs/clips.txt:
    /// output, frame folder, first frame, frames, frames of cross-fade at the loop, width, height, kbit/s, and top or bottom for half a picture
    public static class ClipMaker
    {
        public static void Run()
        {
            // Lines that share their frames are written together, so each frame is read once
            var groups = new Dictionary<string, List<string[]>>();
            foreach (string line in File.ReadAllLines("Logs/clips.txt"))
            {
                if (line.Trim() == "" || line[0] == '#') continue;
                string[] p = line.Split(',');
                string key = p[1] + p[2] + p[3] + p[4] + (p.Length > 8 ? p[8] : "");
                if (!groups.ContainsKey(key)) groups[key] = new List<string[]>();
                groups[key].Add(p);
            }
            foreach (List<string[]> g in groups.Values) Make(g);
        }

        static Color32[] Load(Texture2D t, string folder, int n)
        {
            t.LoadImage(File.ReadAllBytes(folder + "/" + n.ToString("0000") + ".jpg"));
            return t.GetPixels32();
        }

        /// Average of the covered pixels: clean at any smaller size.
        static Color32[] Shrink(Color32[] from, int tw, int th, int w, int h, string half)
        {
            var to = new Color32[w * h];
            float kx = tw / (float)w, ky = th * (half == "" ? 1f : 0.5f) / h;
            int up = half == "top" ? th / 2 : 0; // rows count from the bottom
            System.Threading.Tasks.Parallel.For(0, h, y =>
            {
                int y0 = up + (int)(y * ky), y1 = Mathf.Min(th, Mathf.Max(y0 + 1, up + (int)((y + 1) * ky)));
                for (int x = 0; x < w; x++)
                {
                    int x0 = (int)(x * kx), x1 = Mathf.Min(tw, Mathf.Max(x0 + 1, (int)((x + 1) * kx))), r = 0, g = 0, b = 0, c = 0;
                    for (int j = y0; j < y1; j++) for (int i = x0; i < x1; i++) { Color32 q = from[j * tw + i]; r += q.r; g += q.g; b += q.b; c++; }
                    to[y * w + x] = new Color32((byte)(r / c), (byte)(g / c), (byte)(b / c), 255);
                }
            });
            return to;
        }

        static void Make(List<string[]> sizes)
        {
            string[] s = sizes[0];
            string folder = s[1].Trim(), half = s.Length > 8 ? s[8].Trim() : "";
            int first = int.Parse(s[2]), count = int.Parse(s[3]), fade = int.Parse(s[4]);
            var encoders = new List<MediaEncoder>();
            var frames = new List<Texture2D>();
            foreach (string[] p in sizes)
            {
                int w = int.Parse(p[5]), h = int.Parse(p[6]);
                Directory.CreateDirectory(Path.GetDirectoryName(p[0]));
                encoders.Add(new MediaEncoder(p[0], new VideoTrackEncoderAttributes(new H264EncoderAttributes { gopSize = 60, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High })
                {
                    frameRate = new MediaRational(30), width = (uint)w, height = (uint)h, includeAlpha = false, targetBitRate = uint.Parse(p[7]) * 1000u
                }));
                frames.Add(new Texture2D(w, h, TextureFormat.RGBA32, false));
            }
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            for (int i = 0; i < count; i++)
            {
                Color32[] a = Load(source, folder, first + i);
                int left = count - i; // the last frames melt into the ones before the first
                if (left <= fade && first - left >= 0)
                {
                    Color32[] b = Load(source, folder, first - left);
                    float k = 1f - left / (float)(fade + 1);
                    System.Threading.Tasks.Parallel.For(0, a.Length, n => a[n] = Color32.Lerp(a[n], b[n], k));
                }
                for (int e = 0; e < encoders.Count; e++)
                {
                    frames[e].SetPixels32(Shrink(a, source.width, source.height, frames[e].width, frames[e].height, half));
                    frames[e].Apply();
                    encoders[e].AddFrame(frames[e]);
                }
            }
            for (int e = 0; e < encoders.Count; e++)
            {
                encoders[e].Dispose(); Object.DestroyImmediate(frames[e]);
                Debug.Log("CLIP " + sizes[e][0] + " " + new FileInfo(sizes[e][0]).Length / 1024 + " KB");
            }
            Object.DestroyImmediate(source);
        }
    }
}
