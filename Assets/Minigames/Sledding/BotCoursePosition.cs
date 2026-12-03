using UnityEngine;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(RacerProgress))]
    public class BotCoursePosition : MonoBehaviour
    {
        [SerializeField] private SleddingRaceManager race;
        [SerializeField] private Transform laneMarker; // The lane we want the bot to reach

        [SerializeField] private float laneChangeSpeed = 6f;

        private Vector3 lanePosition;

        public Transform TargetLane => laneMarker;

        public float SecondsToLane(Transform target)
        // Check if the bot has a enough time to get across to the next lane to avoid an obstacle
        {
            return Vector3.Distance(lanePosition, target.position)
                / laneChangeSpeed;
        }

        public void MoveToLane(Transform target)
        {
            laneMarker = target;
        }

        private RacerProgress bot;

        private readonly Vector3 downhill =
            new Vector3(0.6f, -1f, 0f).normalized;

        private void Awake()
        {
            bot = GetComponent<RacerProgress>();
            lanePosition = laneMarker.position;
        }

        private void LateUpdate()
        {
            // Measure the diff between the bot's position and Rico's
            float relativeDistance =
                bot.DistanceTraveled - race.PlayerDistance;


            lanePosition = Vector3.MoveTowards( // Slide towards the desired laneMarker center
                lanePosition,
                laneMarker.position,
                laneChangeSpeed * Time.deltaTime
            );

            transform.position = lanePosition + downhill * relativeDistance;
        }
    }
}