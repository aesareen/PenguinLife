
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class FitBackgroundToCamera : MonoBehaviour
{
    public Camera targetCamera;

    [Header("Scaling")]
    public bool fillEntireScreen = true;

    [Header("Position")]
    public bool followCamera = false;

    private SpriteRenderer spriteRenderer;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    void LateUpdate()
    {
        if (targetCamera == null ||
            spriteRenderer.sprite == null)
            return;

        // Camera dimensions in world units
        float cameraHeight =
            targetCamera.orthographicSize * 2f;

        float cameraWidth =
            cameraHeight * targetCamera.aspect;

        // Original sprite dimensions in world units
        Vector2 spriteSize =
            spriteRenderer.sprite.bounds.size;

        // Scale without stretching the image
        float scaleX = cameraWidth / spriteSize.x;
        float scaleY = cameraHeight / spriteSize.y;

        float scale = fillEntireScreen
            ? Mathf.Max(scaleX, scaleY)
            : scaleX;

        transform.localScale =
            new Vector3(scale, scale, 1f);

        // Optionally keep the background centered
        // on the camera as it moves
        if (followCamera)
        {
            transform.position = new Vector3(
                targetCamera.transform.position.x,
                targetCamera.transform.position.y,
                transform.position.z
            );
        }
    }
}
