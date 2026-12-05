using System.Collections.Generic;
using UnityEngine;

namespace PenguinLife.Sledding
{
    public class CourseSceneryGenerator : MonoBehaviour
    {
        private enum TrackSide
        {
            Left,
            Right
        }

        [System.Serializable]
        private sealed class Landmark
        {
            public GameObject prefab;
            public TrackSide side;
            [Min(0f)] public float distance;
            [Min(0f)] public float extraSetback;
        }

        [SerializeField] private SleddingRaceManager race;
        [SerializeField] private Transform leftLaneMarker;
        [SerializeField] private Transform rightLaneMarker;
        [Min(0f)][SerializeField] private float bankSetback = 2f;

        [SerializeField] private Landmark[] landmarks = System.Array.Empty<Landmark>();
        [SerializeField] private GameObject[] treePrefabs = System.Array.Empty<GameObject>();
        [Min(5f)][SerializeField] private float treeClusterSpacing = 10f;

        [SerializeField] private GameObject finishLinePrefab;

        private const float LandmarkClearance = 5f;
        private static readonly Vector3 Downhill = new Vector3(0.6f, -1f, 0f).normalized;
        private static readonly Vector3 AcrossTrack = new Vector3(1f, 0.6f, 0f).normalized;

        private Vector3 startingPosition;

        private void Start()
        {
            if (race == null || leftLaneMarker == null || rightLaneMarker == null)
            {
                Debug.LogWarning("Course scenery needs Race and both outside lane markers.", this);
                enabled = false;
                return;
            }

            startingPosition = transform.position;

            if (finishLinePrefab != null)
            {
                Vector3 trackCenter =
                    (leftLaneMarker.position + rightLaneMarker.position) * 0.5f;

                Instantiate(
                    finishLinePrefab,
                    trackCenter + Downhill * race.RaceDistance,
                    finishLinePrefab.transform.rotation,
                    transform
                );
            }

            foreach (Landmark landmark in landmarks)
            {
                if (CanPlaceLandmark(landmark))
                    SpawnProp(landmark.prefab, landmark.side, landmark.distance, landmark.extraSetback);
            }

            var trees = new List<GameObject>();
            foreach (GameObject prefab in treePrefabs)
            {
                if (prefab != null && prefab.activeSelf)
                    trees.Add(prefab);
            }

            if (trees.Count == 0)
                return;

            // Scenery has its own random stream so it cannot change the obstacle rolls.
            var random = new System.Random();
            SpawnTreeClusters(trees, TrackSide.Left, 3f, random);
            SpawnTreeClusters(trees, TrackSide.Right, 3f + treeClusterSpacing * 0.5f, random);
        }

        private void LateUpdate()
        {
            transform.position = startingPosition - Downhill * race.PlayerDistance;
        }

        private void SpawnTreeClusters(
            List<GameObject> trees, TrackSide side, float firstDistance, System.Random random)
        {
            for (float cluster = firstDistance; cluster < race.RaceDistance; cluster += treeClusterSpacing)
            {
                int count = random.Next(2, 4);
                for (int i = 0; i < count; i++)
                {
                    float distance = cluster + i * 1.5f + (float)random.NextDouble() * 0.5f;
                    if (distance > race.RaceDistance || IsNearLandmark(side, distance))
                        continue;

                    GameObject prefab = trees[random.Next(trees.Count)];
                    float extraSetback = 0.5f + (float)random.NextDouble() * 1.5f;
                    GameObject tree = SpawnProp(prefab, side, distance, extraSetback);
                    tree.transform.localScale *= 0.8f + (float)random.NextDouble() * 0.4f;
                }
            }
        }

        private bool CanPlaceLandmark(Landmark landmark)
        {
            return landmark != null && landmark.prefab != null && landmark.prefab.activeSelf &&
                   landmark.distance >= 0f && landmark.distance <= race.RaceDistance;
        }

        private bool IsNearLandmark(TrackSide side, float distance)
        {
            foreach (Landmark landmark in landmarks)
            {
                if (CanPlaceLandmark(landmark) && landmark.side == side &&
                    Mathf.Abs(landmark.distance - distance) < LandmarkClearance)
                    return true;
            }

            return false;
        }

        private GameObject SpawnProp(GameObject prefab, TrackSide side, float distance, float extraSetback)
        {
            bool left = side == TrackSide.Left;
            Transform marker = left ? leftLaneMarker : rightLaneMarker;
            Vector3 outward = left ? -AcrossTrack : AcrossTrack;
            Vector3 position = marker.position + Downhill * distance
                + outward * (bankSetback + extraSetback);

            return Instantiate(prefab, position, prefab.transform.rotation, transform);
        }
    }
}
