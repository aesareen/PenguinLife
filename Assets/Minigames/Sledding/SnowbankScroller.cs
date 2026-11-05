using UnityEngine;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SnowbankScroller : MonoBehaviour
    {
        private SleddingRaceManager race;
        private Vector3 startingPosition;
        private Vector3 scrollDirection;
        private float repeatDistance;

        private void Awake()
        {
            race = FindAnyObjectByType<SleddingRaceManager>();

            SpriteRenderer bank = GetComponent<SpriteRenderer>();

            if (race == null || bank.sprite == null)
            {
                Debug.LogError(
                    "SnowbankScroller needs a race manager and sprite.",
                    gameObject
                );

                enabled = false;
                return;
            }

            startingPosition = transform.position;

            // The bank's own upward direction, including its rotation.
            scrollDirection = transform.up;

            float spriteHeight =
                bank.sprite.rect.height / bank.sprite.pixelsPerUnit;

            repeatDistance =
                spriteHeight * Mathf.Abs(transform.lossyScale.y);

            if (repeatDistance <= 0f)
            {
                Debug.LogError("Snowbank repeat distance must be positive.");
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            float offset =
                Mathf.Repeat(race.PlayerDistance, repeatDistance);

            transform.position =
                startingPosition + scrollDirection * offset;
        }
    }
}