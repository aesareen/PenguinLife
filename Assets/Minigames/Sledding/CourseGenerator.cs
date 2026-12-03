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

        [SerializeField] private GameObject rockPrefab;
        [SerializeField] private GameObject glacierPrefab;

        [SerializeField] private GameObject fishPrefab;

        [Range(0f, 1f)]
        [SerializeField] private float fishChance = 0.12f;

        [Range(0f, 1f)]
        [SerializeField] private float glacierChance = 0.25f;

        [Min(1f)]
        [SerializeField] private float obstacleSpacing = 6f;


        // Build the course at the start of the game
        private void Start()
        {
            var generated = new List<CourseObstacle>();

            for (float distance = 8f; distance <= race.RaceDistance - 4f; distance += obstacleSpacing)
            {
                Transform lane = laneMarkers[Random.Range(0, laneMarkers.Length)];
                GameObject prefab = Random.value < glacierChance
                    ? glacierPrefab
                    : rockPrefab; // Random chance to spawn a glacier

                generated.Add(SpawnCourseItem(prefab, lane, distance));

                float fishDistance = distance + obstacleSpacing * 0.5f; // Chance to spawn a fish

                if (fishPrefab != null &&
                    fishDistance <= race.RaceDistance - 4f &&
                    Random.value < fishChance)
                {
                    // Spawn fish in random lane
                    Transform fishLane = laneMarkers[Random.Range(0, laneMarkers.Length)];
                    CourseObstacle fish = SpawnCourseItem(fishPrefab, fishLane, fishDistance);

                    Collider2D fishCollider = fish.GetComponent<Collider2D>();
                    if (fishCollider != null)
                        fishCollider.enabled = false;
                }
            }

            CourseObstacle[] course = generated.ToArray();

            foreach (BotObstacleAvoidance bot in bots)
                bot.SetObstacles(course);
        }

        // Method to spawn items on the course 
        private CourseObstacle SpawnCourseItem(
        GameObject prefab, Transform lane, float distance)
        {
            GameObject instance = Instantiate(prefab, transform);

            ScrollingObject oldScroller = instance.GetComponent<ScrollingObject>();
            if (oldScroller != null)
                oldScroller.enabled = false;

            CourseObstacle courseItem = instance.AddComponent<CourseObstacle>();
            courseItem.Configure(race, lane, distance, racers);
            return courseItem;
        }
    }
}