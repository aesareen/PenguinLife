using UnityEngine;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SnowScroller : MonoBehaviour
    {
        private SleddingRaceManager race;
        private Vector3 startingPosition;
        private float tileWidth;
        private float tileHeight;

        private readonly Vector3 scrollDirection =
            new Vector3(-0.6f, 1f, 0f).normalized;

        private void Awake()
        {
            race = FindAnyObjectByType<SleddingRaceManager>();

            SpriteRenderer snow = GetComponent<SpriteRenderer>();

            if (race == null || snow.sprite == null)
            {
                Debug.LogError(
                    "SnowScroller needs a race manager and a snow sprite.",
                    gameObject
                );

                enabled = false;
                return;
            }

            startingPosition = transform.position;

            tileWidth =
                snow.sprite.rect.width / snow.sprite.pixelsPerUnit;

            tileHeight =
                snow.sprite.rect.height / snow.sprite.pixelsPerUnit;

            snow.drawMode = SpriteDrawMode.Tiled;

            // Extra coverage keeps the surface edges offscreen.
            snow.size = new Vector2(tileWidth * 6f, tileHeight * 6f);
        }

        private void LateUpdate()
        {
            Vector3 offset = scrollDirection * race.PlayerDistance;

            offset.x %= tileWidth;
            offset.y %= tileHeight;

            transform.position = startingPosition + offset;
        }
    }
}