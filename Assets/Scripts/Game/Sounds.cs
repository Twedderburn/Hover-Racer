using UnityEngine;

namespace HoverRacer
{
    /// Menu, driving and voice sounds from Resources/Sfx. A sound whose file is missing stays silent.
    public class Sounds : MonoBehaviour
    {
        const string VolumeKey = "HoverRacer.Effects";
        AudioSource once, burn, voice, engine, wind, flaps, side;
        AudioClip move, turn, accept, back, tvOff, tvFade, tvOn, tvWarm, start, go, best, wall, bump, pass;
        float rush, push, brake, heard = -1f, lastHit, lastPass;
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
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            once.playOnAwake = burn.playOnAwake = false;
            burn.clip = Load("NitroLoop"); burn.loop = true; burn.volume = 0f;
            move = Load("TapeMove"); turn = Load("TapeTurn"); accept = Load("TapeAccept"); back = Load("TapeBack");
            tvOff = Load("TvOff"); tvFade = Load("TvFade"); tvOn = Load("TvOn"); tvWarm = Load("TvWarm"); start = Load("NitroStart"); go = Load("VoiceGo"); best = Load("VoiceNewBest");
            wall = Load("HitWall"); bump = Load("HitCar"); pass = Load("PassBy");
            engine = Loop("EngineLoop"); wind = Loop("WindLoop"); flaps = Loop("AirbrakeLoop");
            side = gameObject.AddComponent<AudioSource>(); side.playOnAwake = false;
        }

        AudioSource Loop(string name)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false; a.clip = Load(name); a.loop = true; a.volume = 0f;
            return a;
        }

        /// Call it in every frame of a race. Without the call the driving sounds fade out by themselves.
        public void Drive(float speed, CraftInput input)
        {
            rush = Mathf.Clamp01(speed / 140f);
            push = Mathf.Clamp01(input.thrust); brake = Mathf.Max(input.brakeLeft, input.brakeRight);
            heard = Time.unscaledTime;
        }

        /// strength: 0 to 1.
        public void Hit(float strength, bool car)
        {
            if (Time.unscaledTime - lastHit < 0.18f) return;
            lastHit = Time.unscaledTime; hits++;
            Play(car ? bump : wall, Mathf.Lerp(0.25f, 1f, strength));
        }

        /// pan: -1 = on the left, 1 = on the right.
        public void Pass(float pan, float strength)
        {
            if (pass == null || Time.unscaledTime - lastPass < 0.35f) return;
            lastPass = Time.unscaledTime; passes++;
            side.panStereo = Mathf.Clamp(pan, -0.8f, 0.8f);
            side.PlayOneShot(pass, Mathf.Lerp(0.2f, 0.7f, strength) * level);
        }

        static void Fade(AudioSource a, float to, float dt)
        {
            if (a.clip == null) return;
            a.volume = Mathf.MoveTowards(a.volume, to, dt * 2.5f);
            if (a.volume > 0f && !a.isPlaying) a.Play();
            if (a.volume <= 0f && a.isPlaying) a.Stop();
        }

        static AudioClip Load(string name) { return Resources.Load<AudioClip>("Sfx/" + name); }
        void Play(AudioClip c, float v) { if (c != null) once.PlayOneShot(c, v * level); }

        // The tape deck and the television, made by Art/make_tape_sounds.py
        public void Move() { Play(move, 0.6f); }
        public void Turn() { Play(turn, 0.6f); }
        public void Accept() { Play(accept, 0.7f); }
        public void Back() { Play(back, 0.7f); }
        public void TvOff() { Play(tvOff, 0.9f); }
        public void TvFade() { Play(tvFade, 0.7f); }
        public void TvOn() { Play(tvOn, 0.75f); }
        public void TvWarm() { Play(tvWarm, 0.6f); }
        /// The announcer reads the next step of the first drive, and stops talking about the last one.
        public void Teach(Lesson.Part part)
        {
            voice.Stop();
            voice.clip = Load("Lesson" + part); voice.volume = level;
            if (voice.clip != null) voice.Play();
        }

        public void Hush() { voice.Stop(); }

        public void Go() { Play(go, 1f); }
        public void NewBest() { Play(best, 1f); }

        public void Nitro(bool on)
        {
            if (on && !burning) { Play(start, 0.8f); burn.Play(); }
            burning = on;
        }

        /// For the self-check.
        public string State
        {
            get
            {
                return "engine " + engine.isPlaying + " " + engine.volume.ToString("0.00") + " pitch " + engine.pitch.ToString("0.00") + "  wind " + wind.volume.ToString("0.00") + "  flaps " + flaps.volume.ToString("0.00") + " loudest " + most.ToString("0.00")
                    + "  missing " + (engine.clip == null || wind.clip == null || flaps.clip == null || wall == null || bump == null || pass == null || move == null || turn == null || accept == null || back == null || tvOff == null || tvFade == null || tvOn == null || tvWarm == null) + "  hits " + hits + "  passes " + passes;
            }
        }
        int hits, passes;
        float most;

        void Update()
        {
            float dt = Time.unscaledDeltaTime, on = Time.unscaledTime - heard < 0.1f && heard >= 0f ? level : 0f;
            Fade(engine, on * (0.20f + 0.14f * push + 0.12f * rush), dt);
            engine.pitch = Mathf.Lerp(engine.pitch, 0.6f + 0.95f * rush + 0.08f * push, 1f - Mathf.Exp(-6f * dt));
            Fade(wind, on * 0.5f * rush * rush, dt);
            wind.pitch = 0.8f + 0.4f * rush;
            Fade(flaps, on * 0.45f * brake * rush, dt);
            most = Mathf.Max(most, flaps.volume);
            burn.volume = Mathf.MoveTowards(burn.volume, burning ? 0.55f * level : 0f, Time.unscaledDeltaTime * 4f);
            if (!burning && burn.volume <= 0f && burn.isPlaying) burn.Stop();
        }
    }
}
