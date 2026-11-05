using UnityEngine;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(SleddingHealth))]
    public class CollisionDetector : MonoBehaviour
    {
        private SleddingHealth health;
        private SleddingJump jump;
        private SleddingAppetite appetite;

        private void Awake()
        {
            health = GetComponent<SleddingHealth>();
            jump = GetComponent<SleddingJump>();
            appetite = GetComponent<SleddingAppetite>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!enabled)
                return;
            TrackItem item =
                other.GetComponent<TrackItem>();

            if (item == null)
                return;

            if (item.ItemType == TrackItemType.Obstacle)
            {
                bool clearedObstacle = item.CanJumpOver && jump != null && jump.CurrentHeight >= item.ClearanceHeight;

                if (!clearedObstacle) {
                    health.TakeDamage();
                }
            }
           else if (item.ItemType == TrackItemType.Fish)
            {
                if (health.CurrentState == PenguinHealthState.Kaput)
                    return;

                bool healed = health.TryHeal();
                if (!healed && appetite != null)
                    appetite.EatExtraFish();

                // Hide it immediately, then remove the object.
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);

                if (!healed)
                    Debug.Log("Rico collected a fish!", gameObject);
            }
        }
    }
}
