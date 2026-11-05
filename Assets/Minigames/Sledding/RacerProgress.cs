using UnityEngine;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(SleddingHealth))]
    public class RacerProgress : MonoBehaviour
    {
        [SerializeField] private float healthySpeed = 3f;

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

        public float CurrentSpeed
        {
            get
            {
                if (HasEnded || health == null)
                    return 0f;

                if (health.CurrentState == PenguinHealthState.Kaput)
                    return 0f;

                if (health.CurrentState == PenguinHealthState.Hurt)
                    return healthySpeed * hurtSpeedMultiplier;

                return healthySpeed * (appetite != null ? appetite.SpeedMultiplier : 1f);
            }
        }

        private void Awake()
        {
            health = GetComponent<SleddingHealth>();
            appetite = GetComponent<SleddingAppetite>();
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
            }
        }
    }
}
