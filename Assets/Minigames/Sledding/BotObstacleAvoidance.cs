using UnityEngine;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(BotCoursePosition))]
    public class BotObstacleAvoidance : MonoBehaviour
    {
        [SerializeField] private CourseObstacle[] obstacles;
        [SerializeField] private Transform[] laneMarkers;
        [SerializeField] private float lookaheadSeconds = 1f; // Can set this to change how "good" the bot is at changing directions

        [Range(0f, 1f)]
        [SerializeField] private float jumpPreference = 0.5f;

        [SerializeField] private float jumpLeadTime = 0.4f;

        private enum DecisionState // The decisions for our FSM
        {
            Approaching, // Hasn't decided yet
            WaitingToJump, // Wants to jump, hasn't decided yet
            Committed // Already acted on this obstacle
        }

        private DecisionState state;
        private SleddingJump jump;
        private CourseObstacle currentObstacle;

        private RacerProgress bot;
        private BotCoursePosition movement;

        private void Awake()
        {
            bot = GetComponent<RacerProgress>();
            movement = GetComponent<BotCoursePosition>();
            jump = GetComponent<SleddingJump>();
        }

        private void Update()
        {
            float speed = bot.CurrentSpeed;
            if (bot.HasEnded || speed <= 0f)
                return;

            float distance = bot.DistanceTraveled;

            if (currentObstacle != null && distance >= currentObstacle.CourseDistance)
            {
                currentObstacle = null;
                state = DecisionState.Approaching;
            }

            if (state == DecisionState.Committed)
                return;

            if (state == DecisionState.Approaching)
            {
                CourseObstacle next = FindNextObstacle(distance);
                if (next == null)
                    return;

                float timeToContact = (next.CourseDistance - distance) / speed;
                if (timeToContact > lookaheadSeconds)
                    return;

                currentObstacle = next;
                Transform dodgeLane = FindDodgeLane(distance, timeToContact);
                bool canJump = next.CanJumpOver && jump != null && jump.isActiveAndEnabled;

                if (canJump && (dodgeLane == null || Random.value < jumpPreference))
                {
                    state = DecisionState.WaitingToJump;
                }
                else
                {
                    if (dodgeLane != null)
                        movement.MoveToLane(dodgeLane);

                    state = DecisionState.Committed;
                    return;
                }
            }

            float secondsUntilContact = (currentObstacle.CourseDistance - distance) / speed;
            if (secondsUntilContact <= jumpLeadTime)
            {
                jump.TryJump();
                state = DecisionState.Committed;
            }
        }

        private CourseObstacle FindNextObstacle(float distance)
        {
            CourseObstacle nearest = null;

            foreach (CourseObstacle obstacle in obstacles)
            {
                if (obstacle == null || !obstacle.isActiveAndEnabled ||
                    !obstacle.CoversLane(movement.TargetLane) ||
                    obstacle.CourseDistance <= distance)
                    continue;

                if (nearest == null || obstacle.CourseDistance < nearest.CourseDistance)
                    nearest = obstacle;
            }

            return nearest;
        }

        // Consider other lanes if the bot can switch over in time
        private Transform FindDodgeLane(float distance, float secondsAvailable)
        {
            int laneIndex = System.Array.IndexOf(laneMarkers, movement.TargetLane);
            if (laneIndex < 0)
                return null;

            // Try the lane on the right first, then the lane on the left.
            for (int step = 1; step >= -1; step -= 2)
            {
                int neighbor = laneIndex + step;
                if (neighbor < 0 || neighbor >= laneMarkers.Length)
                    continue;

                Transform lane = laneMarkers[neighbor];
                if (movement.SecondsToLane(lane) >= secondsAvailable)
                    continue;

                bool blocked = false;
                foreach (CourseObstacle obstacle in obstacles) // Can't get around, need to jump!
                {
                    if (obstacle != null && obstacle.CoversLane(lane) &&
                        obstacle.CourseDistance > distance &&
                        obstacle.CourseDistance <= currentObstacle.CourseDistance + 1f)
                    {
                        blocked = true;
                        break;
                    }
                }

                if (!blocked)
                    return lane;
            }

            return null;
        }

        public void SetObstacles(CourseObstacle[] courseObstacles)
        {
            obstacles = courseObstacles;
        }

        public void SetPersonality(float lookahead, float jumpChance)
        {
            lookaheadSeconds = lookahead;
            jumpPreference = jumpChance;
        }
    }
}