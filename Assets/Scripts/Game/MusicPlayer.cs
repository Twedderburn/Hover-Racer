using UnityEngine;

namespace HoverRacer
{
    /// A title track and one track for each course, with a smooth change between them. Files are in Resources/Music.
    public class MusicPlayer : MonoBehaviour
    {
        const float RaceLevel = 0.6f; // the race track is mastered much louder than the title track
        const string VolumeKey = "HoverRacer.Music";

        AudioSource title, intro, race;
        bool racing;
        float level;

        public bool Muffled { get; set; }

        /// 0 to 1, remembered between sessions.
        public float Volume
        {
            get { return level; }
            set { level = Mathf.Clamp01(value); PlayerPrefs.SetFloat(VolumeKey, level); }
        }

        void Awake()
        {
            level = PlayerPrefs.GetFloat(VolumeKey, 0.7f);
            title = Add("Music/Title");
            intro = Add("Music/RaceIntro");
            intro.loop = false;
            race = Add("Music/Race");
        }

        AudioSource Add(string path)
        {
            var g = new GameObject(path);
            g.transform.SetParent(transform, false);
            var a = g.AddComponent<AudioSource>();
            a.clip = Resources.Load<AudioClip>(path);
            a.loop = true;
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.volume = 0f;
            var f = g.AddComponent<AudioLowPassFilter>();
            f.cutoffFrequency = 22000f;
            return a;
        }

        public string Describe()
        {
            return "title " + (title.isPlaying ? title.time.ToString("0.0") + "s" : "off") + ", race " + (race.isPlaying ? race.time.ToString("0.00") + "s" : "off");
        }

        public void PlayTitle() { racing = false; if (title.clip != null && !title.isPlaying) title.Play(); }

        /// Each course has its own music. Shibuya keeps the first race track.
        public void PlayRace(string course)
        {
            racing = true;
            var own = Resources.Load<AudioClip>("Music/Race_" + course);
            race.clip = own != null ? own : Resources.Load<AudioClip>("Music/Race");
            if (race.clip == null || intro.clip == null) return;
            // The intro is as long as the countdown, so the drop lands on GO
            intro.Stop(); race.Stop();
            double start = AudioSettings.dspTime + 0.05;
            intro.volume = race.volume = level * RaceLevel;
            intro.PlayScheduled(start);
            race.PlayScheduled(start + (double)intro.clip.samples / intro.clip.frequency);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Fade(title, racing ? 0f : level, dt * 0.8f);
            Fade(race, racing ? level * RaceLevel : 0f, dt * 1.2f);
            Fade(intro, racing ? level * RaceLevel : 0f, dt * 1.2f);
            // Paused: the race track sounds as if it plays behind a wall
            var f = race.GetComponent<AudioLowPassFilter>();
            f.cutoffFrequency = Mathf.Lerp(f.cutoffFrequency, Muffled ? 650f : 22000f, 1f - Mathf.Exp(-6f * dt));
        }

        static void Fade(AudioSource a, float to, float step)
        {
            a.volume = Mathf.MoveTowards(a.volume, to, step);
            if (a.isPlaying && to <= 0f && a.volume <= 0f) a.Stop();
        }
    }
}
