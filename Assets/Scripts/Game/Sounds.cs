using UnityEngine;

namespace HoverRacer
{
    /// Menu, nitro and voice sounds from Resources/Sfx.
    public class Sounds : MonoBehaviour
    {
        const string VolumeKey = "HoverRacer.Effects";
        AudioSource once, burn;
        AudioClip move, accept, start, go, best;
        bool burning;
        float level;

        /// 0 to 1, remembered between sessions.
        public float Volume
        {
            get { return level; }
            set { level = Mathf.Clamp01(value); PlayerPrefs.SetFloat(VolumeKey, level); }
        }

        void Awake()
        {
            level = PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            once = gameObject.AddComponent<AudioSource>();
            burn = gameObject.AddComponent<AudioSource>();
            once.playOnAwake = burn.playOnAwake = false;
            burn.clip = Load("NitroLoop"); burn.loop = true; burn.volume = 0f;
            move = Load("MenuMove"); accept = Load("MenuAccept"); start = Load("NitroStart"); go = Load("VoiceGo"); best = Load("VoiceNewBest");
        }

        static AudioClip Load(string name) { return Resources.Load<AudioClip>("Sfx/" + name); }
        void Play(AudioClip c, float v) { if (c != null) once.PlayOneShot(c, v * level); }

        public void Move() { Play(move, 0.5f); }
        public void Accept() { Play(accept, 0.7f); }
        public void Go() { Play(go, 1f); }
        public void NewBest() { Play(best, 1f); }

        public void Nitro(bool on)
        {
            if (on && !burning) { Play(start, 0.8f); burn.Play(); }
            burning = on;
        }

        void Update()
        {
            burn.volume = Mathf.MoveTowards(burn.volume, burning ? 0.55f * level : 0f, Time.unscaledDeltaTime * 4f);
            if (!burning && burn.volume <= 0f && burn.isPlaying) burn.Stop();
        }
    }
}
