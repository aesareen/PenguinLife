using UnityEngine;
using System.Collections.Generic;

namespace PenguinLife.Sledding
{
    public class CourseObstacle : MonoBehaviour
    {
        [SerializeField] private SleddingRaceManager race;
        [SerializeField] private Transform laneMarker;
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

        private void Awake()
        {
            item = GetComponent<TrackItem>();
        }

        private void LateUpdate()
        {
            float distanceAhead = courseDistance - race.PlayerDistance;

            transform.position = laneMarker.position
                + downhill * distanceAhead;

            foreach (RacerProgress racer in racers)
            {
                // Wait until the racer reaches the rock
                if (racer.HasEnded || racer.DistanceTraveled < courseDistance)
                    continue;

                // Dont have to run the check over and over again
                if (!checkedRacers.Add(racer))
                    continue;

                // Measure the horizontal distance of the bot
                float laneOffset = Vector3.Dot(
                    racer.transform.position - laneMarker.position,
                    acrossTrack
                );

                // If it's too far away, don't worry about it
                if (Mathf.Abs(laneOffset) > 0.5f)
                    continue;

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

                racer.GetComponent<SleddingHealth>().TakeDamage();
                Debug.Log($"{racer.name} hit the rock at {courseDistance} units.", racer);
            }
        }

        public void Configure(
    SleddingRaceManager raceManager,
    Transform lane,
    float distance,
    RacerProgress[] raceParticipants)
        {
            race = raceManager;
            laneMarker = lane;
            courseDistance = distance;
            racers = raceParticipants;
        }
    }

}