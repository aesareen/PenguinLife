using UnityEngine;
using System.Collections.Generic;

namespace PenguinLife.Sledding
{
    public class CourseObstacle : MonoBehaviour
    {
        [SerializeField] private SleddingRaceManager race;
        [SerializeField] private Transform laneMarker;

        [SerializeField] private Transform lastLaneMarker;

        [SerializeField] private float courseDistance = 12f;

        [SerializeField] private RacerProgress[] racers;

        public Transform LaneMarker => laneMarker;
        public float CourseDistance => courseDistance;

        private readonly HashSet<RacerProgress> checkedRacers = new();

        private readonly Vector3 acrossTrack =
            new Vector3(1f, 0.6f, 0f).normalized;

        private readonly Vector3 downhill =
            new Vector3(0.6f, -1f, 0f).normalized;

        private TrackItem item;

        public bool CanJumpOver => item.CanJumpOver;

        private Vector3 LastLanePosition =>
    lastLaneMarker != null ? lastLaneMarker.position : laneMarker.position;

        private void Awake()
        {
            item = GetComponent<TrackItem>();
        }

        private void LateUpdate()
        {
            float distanceAhead = courseDistance - race.PlayerDistance;

            Vector3 center = (laneMarker.position + LastLanePosition) * 0.5f;
            transform.position = center + downhill * distanceAhead;

            foreach (RacerProgress racer in racers)
            {
                // Wait until the racer reaches the rock
                if (racer.HasEnded || racer.DistanceTraveled < courseDistance)
                    continue;

                // Dont have to run the check over and over again
                if (!checkedRacers.Add(racer))
                    continue;

                if (!CoversPosition(racer.transform.position))
                    continue;

                if (item.ItemType == TrackItemType.IceBoost)
                {
                    racer.ApplyIceBoost();
                    continue;
                }
                // Check for Fish and handle that if they eat an extra one
                if (item.ItemType == TrackItemType.Fish)
                {
                    SleddingHealth health = racer.GetComponent<SleddingHealth>();

                    if (health.CurrentState == PenguinHealthState.Kaput)
                        continue;

                    if (!health.TryHeal())
                        racer.GetComponent<SleddingAppetite>()?.EatExtraFish();

                    gameObject.SetActive(false);
                    return;
                }

                SleddingJump jump = racer.GetComponent<SleddingJump>();

                // Check if the bot jumped high enough
                if (item.CanJumpOver && jump != null &&
    jump.CurrentHeight >= item.ClearanceHeight)
                    continue;

                racer.GetComponent<SleddingHealth>().TakeDamage(item.EndsRaceOnHit);
                Debug.Log($"{racer.name} hit the rock at {courseDistance} units.", racer);
            }
        }

        public void Configure(
    SleddingRaceManager raceManager,
    Transform lane,
    float distance,
    RacerProgress[] raceParticipants,
    Transform lastLane = null)
        {
            race = raceManager;
            laneMarker = lane;
            courseDistance = distance;
            racers = raceParticipants;
            lastLaneMarker = lastLane;
        }

        private bool CoversPosition(Vector3 position)
        {
            float offset = Vector3.Dot(position - laneMarker.position, acrossTrack);
            float end = Vector3.Dot(LastLanePosition - laneMarker.position, acrossTrack);

            return offset >= Mathf.Min(0f, end) - 0.5f &&
                   offset <= Mathf.Max(0f, end) + 0.5f;
        }

        public bool CoversLane(Transform lane) =>
            lane != null && CoversPosition(lane.position);
    }

}
