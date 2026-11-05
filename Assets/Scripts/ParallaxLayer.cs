
using UnityEngine;

[DefaultExecutionOrder(100)]
public class ParallaxLayer : MonoBehaviour
{
    [Header("Camera")]
    public Transform cameraTransform;

    [Header("Parallax Settings")]
    [Range(0f, 1f)]
    public float parallaxFactor = 0.5f;

    private Vector3 startingPosition;
    private Vector3 startingCameraPosition;

    void Start()
    {
        if (cameraTransform == null)
        {
            cameraTransform = Camera.main.transform;
        }

        startingPosition = transform.position;
        startingCameraPosition = cameraTransform.position;
    }

    void LateUpdate()
    {
        if (cameraTransform == null)
            return;

        // How far the camera has moved
        float cameraMovement =
            cameraTransform.position.x -
            startingCameraPosition.x;

        // Move the background at a fraction
        // of the camera's speed
        float newX =
            startingPosition.x +
            cameraMovement * parallaxFactor;

        transform.position = new Vector3(
            newX,
            startingPosition.y,
            startingPosition.z
        );
    }
}
