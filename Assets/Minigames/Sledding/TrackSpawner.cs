// NO LONGER NEEDED BECAUSE OF COURSEGENERATOR; THIS CREATES OBSTACLES AS THEY APPEAR ON SCREEN

using UnityEngine;

namespace PenguinLife.Sledding
{
    [System.Serializable]
    public class SpawnEntry
    {
        public GameObject prefab;

        [Min(0)]
        public int weight = 1;
    }
    public class TrackSpawner : MonoBehaviour
    {
        [SerializeField] private SpawnEntry[] spawnEntries;
        [SerializeField] private Transform[] laneMarkers;

        [SerializeField] private float spawnInterval = 2f;
        [SerializeField] private float approachDistance = 8f;

        private float timer;

        private readonly Vector3 downhillDirection =
            new Vector3(0.6f, -1f, 0f).normalized;

        private void Update()
        {
            timer -= Time.deltaTime;

            if (timer > 0f)
                return;

            SpawnItem();
            timer = spawnInterval;
        }

        private void SpawnItem()
        {
            GameObject prefab = ChoosePrefab();

            if (prefab == null)
            {
                Debug.LogWarning("No spawn entries have a valid prefab and weight.");
                return;
            }

            int laneIndex = Random.Range(0, laneMarkers.Length);

            Vector3 spawnPosition =
                laneMarkers[laneIndex].position
                + downhillDirection * approachDistance;

            Instantiate(
                prefab,
                spawnPosition,
                Quaternion.identity,
                transform
            );
        }

    private GameObject ChoosePrefab()
    {
        int totalWeight = 0;

        foreach (SpawnEntry entry in spawnEntries)
        {
            if (entry != null && entry.prefab != null && entry.weight > 0)
                totalWeight += entry.weight;
        }

        if (totalWeight == 0)
            return null;

        int roll = Random.Range(0, totalWeight);

        foreach (SpawnEntry entry in spawnEntries)
        {
            if (entry == null || entry.prefab == null || entry.weight <= 0)
                continue;

            if (roll < entry.weight)
                return entry.prefab;

            roll -= entry.weight;
        }

        return null;
    }
    }
}