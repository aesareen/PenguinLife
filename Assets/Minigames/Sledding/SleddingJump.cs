using UnityEngine;
using UnityEngine.InputSystem;

namespace PenguinLife.Sledding
{
    [RequireComponent(typeof(SleddingHealth))]
    public class SleddingJump : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private float jumpVelocity = 6f;
        [SerializeField] private float gravity = 15f;

        private Vector3 restingPosition;
        private SleddingHealth health;
        private float verticalVelocity;
        private bool jumping;

        public float CurrentHeight { get; private set; }

        private void Awake()
        {
            health = GetComponent<SleddingHealth>();

            if (visual == null)
            {
                Debug.LogError("Assign Visual on SleddingJump.", gameObject);
                enabled = false;
                return;
            }

            restingPosition = visual.localPosition;
        }

          private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                TryJump();

            if (!jumping)
                return;

            float deltaTime = Time.deltaTime;

            CurrentHeight += verticalVelocity * deltaTime
                - 0.5f * gravity * deltaTime * deltaTime;

            verticalVelocity -= gravity * deltaTime;

            if (CurrentHeight <= 0f)
            {
                CurrentHeight = 0f;
                verticalVelocity = 0f;
                jumping = false;
            }

            visual.localPosition =
                restingPosition + Vector3.up * CurrentHeight;
        }

        public void TryJump()
        {
            if (jumping || health.CurrentState == PenguinHealthState.Kaput)
                return;

            jumping = true;
            CurrentHeight = 0f;
            verticalVelocity = jumpVelocity;
        }

        private void OnDisable()
        {
            jumping = false;
            CurrentHeight = 0f;
            verticalVelocity = 0f;

            if (visual != null)
                visual.localPosition = restingPosition;
        }
    }
}