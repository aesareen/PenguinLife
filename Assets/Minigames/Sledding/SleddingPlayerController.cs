using UnityEngine;
using UnityEngine.InputSystem;

namespace PenguinLife.Sledding
{
    public class SleddingPlayerController : MonoBehaviour
    {
        [SerializeField] private float laneSpacing = 1.5f;
        [SerializeField] private float laneChangeSpeed = 6f;

        private const int LaneCount = 4;
        private const int StartingLane = 1;

        private int currentLane = StartingLane;
        private Vector3 startingPosition;

        // Across the slope: toward the upper-right.
        private readonly Vector3 laneDirection =
            new Vector3(1f, 0.6f, 0f).normalized;

        private void Awake()
        {
            startingPosition = transform.position;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            if (keyboard.leftArrowKey.wasPressedThisFrame)
                currentLane--;

            if (keyboard.rightArrowKey.wasPressedThisFrame)
                currentLane++;

            currentLane = Mathf.Clamp(currentLane, 0, LaneCount - 1);

            Vector3 targetPosition = startingPosition
                + laneDirection
                * laneSpacing
                * (currentLane - StartingLane);

            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPosition,
                laneChangeSpeed * Time.deltaTime
            );
        }
    }
}