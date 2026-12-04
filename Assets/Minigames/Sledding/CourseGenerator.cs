using System.Collections.Generic;
using UnityEngine;

namespace PenguinLife.Sledding
{
    public class CourseGenerator : MonoBehaviour
    {
        [SerializeField] private SleddingRaceManager race;
        [SerializeField] private Transform[] laneMarkers;
        [SerializeField] private RacerProgress[] racers;
        [SerializeField] private BotObstacleAvoidance[] bots;

        [System.Serializable]
        private sealed class ObstacleEntry
        {
            public GameObject prefab;

            [Min(0)] public int weight = 1;
            [Min(1)] public int laneSpan = 1;
        }

        [SerializeField] private ObstacleEntry[] obstacleEntries = System.Array.Empty<ObstacleEntry>();

        [SerializeField] private GameObject fishPrefab;

        [Range(0f, 1f)]
        [SerializeField] private float fishChance = 0.12f;

        [SerializeField] private GameObject icePrefab;

        [Range(0f, 1f)]
        [SerializeField] private float iceChance = 0.08f;

        [Min(1f)]
        [SerializeField] private float obstacleSpacing = 6f;


        // Build the course at the start of the game
        private void Start()
        {
            var eligibleObstacles = new List<ObstacleEntry>();
            int totalWeight = 0;
            foreach (ObstacleEntry entry in obstacleEntries)
            {
                if (entry == null || entry.weight <= 0 || entry.prefab == null ||
                    !entry.prefab.activeSelf || entry.laneSpan < 1 || entry.laneSpan > laneMarkers.Length ||
                    !entry.prefab.TryGetComponent(out TrackItem item) || item.ItemType != TrackItemType.Obstacle)
                    continue;

                eligibleObstacles.Add(entry);
                totalWeight += entry.weight;
            }

            if (totalWeight == 0)
                Debug.LogWarning("CourseGenerator has no eligible obstacle entries.", this);

            var generated = new List<CourseObstacle>();

            for (float distance = 8f; distance <= race.RaceDistance - 4f; distance += obstacleSpacing)
            {
                if (totalWeight > 0)
                {
                    ObstacleEntry obstacle = ChooseObstacle(eligibleObstacles, totalWeight);
                    int firstLane = Random.Range(0, laneMarkers.Length - obstacle.laneSpan + 1);
                    Transform lastLane = laneMarkers[firstLane + obstacle.laneSpan - 1];
                    generated.Add(SpawnCourseItem(obstacle.prefab, laneMarkers[firstLane], distance, lastLane));
                }
            }

            for (float distance = 8f; distance <= race.RaceDistance - 4f; distance += obstacleSpacing)
            {
                float pickupDistance = distance + obstacleSpacing * 0.5f;

                // We need to place things like fish and ice in "safe" places away from obstacles
                if (pickupDistance <= race.RaceDistance - 4f)
                    TrySpawnPickup(pickupDistance, generated);
            }
            CourseObstacle[] course = generated.ToArray();

            // Place the obstacles and also create the obstacles for each penguin

            var profiles = new List<(float lookahead, float jumpChance)>
            {
                (0.85f, 0.15f), // Cautious
                (0.60f, 0.50f), // Balanced
                (0.35f, 0.85f)  // Daredevil
            };

            foreach (BotObstacleAvoidance bot in bots)
            {
                bot.SetObstacles(course);

                if (profiles.Count == 0)
                    continue;

                int index = Random.Range(0, profiles.Count);
                var profile = profiles[index];

                bot.SetPersonality(profile.lookahead, profile.jumpChance);
                profiles.RemoveAt(index);
            }
        }

        private static ObstacleEntry ChooseObstacle(List<ObstacleEntry> obstacles, int totalWeight)
        {
            int roll = Random.Range(0, totalWeight);

            foreach (ObstacleEntry obstacle in obstacles)
            {
                if (roll < obstacle.weight)
                    return obstacle;

                roll -= obstacle.weight;
            }

            throw new System.InvalidOperationException("Obstacle weights do not match their total.");
        }

        private CourseObstacle SpawnCourseItem(
            GameObject prefab, Transform lane, float distance, Transform lastLane = null)
        {
            GameObject instance = Instantiate(prefab, transform);

            ScrollingObject oldScroller = instance.GetComponent<ScrollingObject>();
            if (oldScroller != null)
                oldScroller.enabled = false;

            CourseObstacle courseItem = instance.AddComponent<CourseObstacle>();
            courseItem.Configure(race, lane, distance, racers, lastLane);
            return courseItem;
        }

        private void TrySpawnPickup(float distance, List<CourseObstacle> hazards)
        {
            GameObject prefab;

            if (fishPrefab != null && Random.value < fishChance)
                prefab = fishPrefab;
            else if (icePrefab != null && Random.value < iceChance)
                prefab = icePrefab;
            else
                return;

            bool isIce = prefab == icePrefab;
            var clearLanes = new List<Transform>();

            for (int i = 0; i < laneMarkers.Length; i++)
            {
                // Only put the ice boost in the second or third lane
                if (isIce && i != 1 && i != 2)
                    continue;

                Transform lane = laneMarkers[i];
                if (HasPickupClearance(lane, distance, isIce, hazards))
                    clearLanes.Add(lane);
            }

            if (clearLanes.Count == 0)
                return;

            Transform chosenLane = clearLanes[Random.Range(0, clearLanes.Count)];
            CourseObstacle pickup = SpawnCourseItem(prefab, chosenLane, distance);

            Collider2D pickupCollider = pickup.GetComponent<Collider2D>();
            if (pickupCollider != null)
                pickupCollider.enabled = false;
        }

        private static bool HasPickupClearance(
    Transform lane, float distance, bool isIce, List<CourseObstacle> hazards)
        {
            const float pickupClearance = 1.25f;
            const float iceToWipeoutClearance = 3.5f;

            foreach (CourseObstacle hazard in hazards)
            {
                if (!hazard.CoversLane(lane))
                    continue;

                float distanceAhead = hazard.CourseDistance - distance;

                if (Mathf.Abs(distanceAhead) < pickupClearance)
                    return false;

                if (isIce && distanceAhead > 0f &&
                    distanceAhead < iceToWipeoutClearance &&
                    hazard.GetComponent<TrackItem>().EndsRaceOnHit)
                    return false;
            }

            return true;
        }
    }

}
