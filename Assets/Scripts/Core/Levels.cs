namespace HoverRacer
{
    /// How good the eleven rivals are.
    public class Rivals
    {
        public readonly string name;
        /// Engine and courage of the worst and the best of them, 1 = the player's car at the limit.
        public readonly float skillLow, skillHigh, nerveLow, nerveHigh;
        /// Share of engine they gain when half a kilometre behind the player, and lose when as far ahead.
        public readonly float chase, wait;
        /// They leave the nitro alone while they are ahead of the player.
        public readonly bool polite;

        Rivals(string name, float skillLow, float skillHigh, float nerveLow, float nerveHigh, float chase, float wait, bool polite)
        {
            this.name = name; this.skillLow = skillLow; this.skillHigh = skillHigh; this.nerveLow = nerveLow; this.nerveHigh = nerveHigh;
            this.chase = chase; this.wait = wait; this.polite = polite;
        }

        public const int Default = 1;
        public static readonly Rivals[] All =
        {
            new Rivals("Easy", 0.80f, 0.90f, 0.70f, 0.82f, 0f, 0.16f, true),
            new Rivals("Normal", 0.86f, 0.95f, 0.77f, 0.90f, 0.03f, 0.13f, true),
            new Rivals("Hard", 0.90f, 0.985f, 0.84f, 0.97f, 0.09f, 0.09f, false),
            new Rivals("Expert", 0.95f, 1f, 0.90f, 0.98f, 0.09f, 0.03f, false)
        };
    }

    /// How fast everything on the road happens. The whole race runs slower or faster, so a car takes every corner the same way.
    public class Pace
    {
        public readonly string name;
        public readonly float rate;
        /// Part of the ghost file name: every pace has its own best laps.
        public readonly string mark;
        Pace(string name, float rate, string mark) { this.name = name; this.rate = rate; this.mark = mark; }

        public const int Default = 1;
        public static readonly Pace[] All = { new Pace("Cruise", 0.85f, "-cruise"), new Pace("Sport", 1f, ""), new Pace("Turbo", 1.15f, "-turbo") };
    }
}
