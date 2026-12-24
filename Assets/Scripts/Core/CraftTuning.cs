using UnityEngine;

namespace HoverRacer
{
    /// Every number that changes how the craft feels.
    /// Edit Assets/Resources/CraftTuning in the Inspector. Changes made in Play mode are kept.
    [CreateAssetMenu(menuName = "Hover Racer/Craft Tuning")]
    public class CraftTuning : ScriptableObject
    {
        [Header("Speed (metres and seconds; 135 m/s = 486 km/h)")]
        public float topSpeed = 135f;
        public float thrust = 48f;
        public float coastDrag = 0.12f;

        [Header("Steering")]
        public float turnRate = 0.52f;
        public float steerResponse = 6f;
        [Tooltip("How fast sideways sliding dies. Lower = more drift.")]
        public float grip = 4.5f;
        [Tooltip("Share of the lost slide that becomes forward speed.")]
        [Range(0f, 1f)] public float slideRecovery = 0.55f;
        [Tooltip("Gently lines the nose up with the track when you are not steering.")]
        public float autoAlign = 0.8f;

        [Header("Airbrakes")]
        public float airbrakeTurnRate = 1.0f;
        public float airbrakeDrag = 0.32f;
        public float airbrakeGrip = 2.6f;

        [Header("Boost pads")]
        public float boostThrust = 75f;
        public float boostTime = 0.9f;

        [Header("Nitro (the tank goes from 0 to 1)")]
        public float nitroThrust = 28f;
        [Tooltip("Seconds that a full tank burns.")]
        public float nitroTime = 3f;
        [Range(0f, 1f)] public float nitroStart = 0.5f;
        [Range(0f, 1f)] public float nitroFromPad = 0.15f;
        [Tooltip("Per second of airbrake slide.")]
        public float nitroFromSlide = 0.2f;
        [Tooltip("Sideways speed in m/s that counts as a slide.")]
        public float nitroSlideSpeed = 6f;
        [Tooltip("Per second, always.")]
        public float nitroTrickle = 0.012f;
        [Tooltip("Smallest tank that can be lit.")]
        [Range(0f, 1f)] public float nitroMinimum = 0.1f;
        [Range(0f, 1f)] public float nitroWallLoss = 0.1f;

        [Header("Walls")]
        public float wallBounce = 0.35f;
        [Tooltip("Forward speed lost for each m/s of sideways impact.")]
        public float wallImpactLoss = 0.9f;
        public float wallScrapeDrag = 0.9f;

        [Header("Hover")]
        public float hoverHeight = 1.6f;
        public float gravity = 25f;
        [Range(0f, 1f)] public float slopeEffect = 0.6f;
        [Range(0f, 1f)] public float bankEffect = 0.35f;
    }
}
