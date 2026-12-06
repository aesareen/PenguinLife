using UnityEngine;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(SleddingHealth))]
    public class RacerProgress : MonoBehaviour
    {
        [SerializeField] private float healthySpeed = 3f;

        [Min(0f)]
        [SerializeField] private float downhillAcceleration = 0f;

        [Min(0f)]
        [SerializeField] private float maxDownhillSpeed = 6.5f;

        private float downhillSpeed;
        private float sledMultiplier = 1f;
        private float difficultyMultiplier = 1f;

        public void SetOpponentDifficulty(Difficulty difficulty)
        {
            difficultyMultiplier = GameSettings.OpponentSpeed(difficulty);
        }

        public void ApplySledUpgrade(int level)
        {
            sledMultiplier = PenguinLife.Persistence.UpgradeRules.SledSpeed(level);
        }

        [Range(0f, 1f)]
        [SerializeField] private float hurtSpeedMultiplier = 0.88f;

        [SerializeField] private float distanceTraveled;

        private SleddingHealth health;
        private SleddingAppetite appetite;

        public float DistanceTraveled => distanceTraveled;

        public bool Finished { get; private set; }
        public bool WipedOut { get; private set; }
        public bool HasEnded => Finished || WipedOut;

        public float FinishTime { get; private set; }

        private const float IceBoostDuration = 1.5f;
        private const float IceSpeedMultiplier = 1.20f;
        private float iceBoostRemaining;


        public float CurrentSpeed
        {
            get
            {
                if (HasEnded || health == null)
                    return 0f;

                if (health.CurrentState == PenguinHealthState.Kaput)
                    return 0f;

                float conditionMultiplier = health.CurrentState == PenguinHealthState.Hurt
     ? hurtSpeedMultiplier
     : (appetite != null ? appetite.SpeedMultiplier : 1f);

                float boostMultiplier = iceBoostRemaining > 0f ? IceSpeedMultiplier : 1f;

                return downhillSpeed * sledMultiplier * difficultyMultiplier * conditionMultiplier * boostMultiplier;
            }
        }

        private void Awake()
        {
            health = GetComponent<SleddingHealth>();
            appetite = GetComponent<SleddingAppetite>();
            downhillSpeed = healthySpeed;
        }

        public void Advance(
            float deltaTime,
            float raceTime,
            float finishDistance)
        {
            if (HasEnded)
                return;

            if (health.CurrentState == PenguinHealthState.Kaput)
            {
                WipedOut = true;
                return;
            }

            float speed = CurrentSpeed;
            iceBoostRemaining = Mathf.Max(0f, iceBoostRemaining - deltaTime);
            float remainingDistance = finishDistance - distanceTraveled;

            if (speed > 0f && speed * deltaTime >= remainingDistance)
            {
                FinishTime =
                    raceTime - deltaTime + remainingDistance / speed;

                distanceTraveled = finishDistance;
                Finished = true;
            }
            else
            {
                distanceTraveled += speed * deltaTime;

                float speedCap = Mathf.Max(healthySpeed, maxDownhillSpeed); // Build speed as we progress through the race
                downhillSpeed = Mathf.MoveTowards(
                    downhillSpeed,
                    speedCap,
                    downhillAcceleration * deltaTime
                );
            }
        }

        public void ApplyIceBoost()
        {
            iceBoostRemaining = IceBoostDuration;
        }
    }
}
