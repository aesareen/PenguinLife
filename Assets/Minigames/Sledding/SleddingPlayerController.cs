using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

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

            bool reachedLane = transform.position == GetLanePosition(currentLane);

            bool goLeft = MoveRequested(keyboard.leftArrowKey, keyboard.aKey, reachedLane);
            bool goRight = MoveRequested(keyboard.rightArrowKey, keyboard.dKey, reachedLane);

            if (goLeft != goRight)
            {
                int direction = goLeft ? -1 : 1;
                currentLane = Mathf.Clamp(currentLane + direction, 0, LaneCount - 1);
            }

            transform.position = Vector3.MoveTowards(
                transform.position,
                GetLanePosition(currentLane),
                laneChangeSpeed * Time.deltaTime
            );
        }

        private static bool MoveRequested(KeyControl arrow, KeyControl letter, bool reachedLane)
        {
            return arrow.wasPressedThisFrame || letter.wasPressedThisFrame
                || (reachedLane && (arrow.isPressed || letter.isPressed));
        }

        private Vector3 GetLanePosition(int lane)
        {
            return startingPosition
                + laneDirection * laneSpacing * (lane - StartingLane);
        }
    }
}