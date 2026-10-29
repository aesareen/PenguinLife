using UnityEngine;

namespace PenguinLife.Sledding
{
    public class ScrollingObject : MonoBehaviour
    {
        [SerializeField] private float travelDistance = 18f;

        private Vector3 startingPosition;
        private SleddingRaceManager race;

        private readonly Vector3 scrollDirection =
            new Vector3(-0.6f, 1f, 0f).normalized;

        private void Awake()
        {
            startingPosition = transform.position;
            race = FindFirstObjectByType<SleddingRaceManager>();

            if (race == null)
            {
                Debug.LogError("The scene needs a SleddingRaceManager.");
                enabled = false;
            }
        }

        private void Update()
        {
            if (!race.IsRacing)
                return;

            transform.position +=
                scrollDirection * race.CurrentSpeed * Time.deltaTime;

            float distanceTraveled =
                Vector3.Distance(startingPosition, transform.position);

            if (distanceTraveled >= travelDistance)
                Destroy(gameObject);
        }
    }
}