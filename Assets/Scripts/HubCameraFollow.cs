
using UnityEngine;

public class HubCameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Camera Position")]
    public float heightOffset = 3.5f;

    [Header("Camera Smoothing")]
    public float horizontalSmoothTime = 0.5f;
    public float verticalSmoothTime = 0.7f;

    [Header("Dead Zone")]
    public float horizontalDeadZone = 2.5f;

    private float velocityX;
    private float velocityY;

    void LateUpdate()
    {
        if (target == null)
            return;

        // Let Rico move slightly before the camera follows
        float differenceX = target.position.x - transform.position.x;
        float targetX = transform.position.x;

        if (differenceX > horizontalDeadZone)
            targetX = target.position.x - horizontalDeadZone;
        else if (differenceX < -horizontalDeadZone)
            targetX = target.position.x + horizontalDeadZone;

        // Keep the camera above Rico
        float targetY = target.position.y + heightOffset;

        // Smoothly move toward the target position
        float newX = Mathf.SmoothDamp(
            transform.position.x,
            targetX,
            ref velocityX,
            horizontalSmoothTime
        );

        float newY = Mathf.SmoothDamp(
            transform.position.y,
            targetY,
            ref velocityY,
            verticalSmoothTime
        );

        transform.position = new Vector3(newX, newY, -10f);
    }
}
