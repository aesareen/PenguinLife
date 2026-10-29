using UnityEngine;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(SleddingHealth))]
    public class CollisionDetector : MonoBehaviour
    {
        private SleddingHealth health;
        private SleddingJump jump;

        private void Awake()
        {
            health = GetComponent<SleddingHealth>();
            jump = GetComponent<SleddingJump>();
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
                if (health.TryHeal())
                {
                    Destroy(item.gameObject); // We don't want to have infinite health boosters!
                }
            }
        }
    }
}