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
        [SerializeField] private Sprite jumpSprite;
        [SerializeField] private Vector3 jumpSpriteOffset =
            new Vector3(0f, -0.7f, 0f);

        [SerializeField] private bool readKeyboard = true;

        private SpriteRenderer visualRenderer;
        private Sprite restingSprite;

        private Vector3 restingPosition;
        private SleddingHealth health;
        private float verticalVelocity;
        private bool jumping;

        public float CurrentHeight { get; private set; }

        private int restingSortingOrder;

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
            visualRenderer = visual.GetComponent<SpriteRenderer>();
            restingSprite = visualRenderer.sprite;
            restingSortingOrder = visualRenderer.sortingOrder;
        }

        private void UpdateVisual() // Thhis allows us to update the sprite to the jumping version when we are jumping
        {
            if (visual == null || visualRenderer == null)
                return;

            visualRenderer.sortingOrder = jumping ? restingSortingOrder + 10 : restingSortingOrder;

            bool showJumpSprite = jumping && jumpSprite != null;

            visualRenderer.sprite =
                showJumpSprite ? jumpSprite : restingSprite;

            Vector3 poseOffset =
                showJumpSprite ? jumpSpriteOffset : Vector3.zero;

            visual.localPosition =
                restingPosition
                + Vector3.up * CurrentHeight
                + poseOffset;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (readKeyboard && keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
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

            UpdateVisual();
        }

        public void TryJump()
        {
            if (jumping || health.CurrentState == PenguinHealthState.Kaput)
                return;

            jumping = true;
            CurrentHeight = 0f;
            verticalVelocity = jumpVelocity;
            UpdateVisual();
        }

        private void OnDisable()
        {
            jumping = false;
            CurrentHeight = 0f;
            verticalVelocity = 0f;

          UpdateVisual();
        }
    }
}