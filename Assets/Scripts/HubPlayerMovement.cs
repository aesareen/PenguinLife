
using UnityEngine;
using UnityEngine.InputSystem;

public class HubPlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;

    [Header("Animation")]
    public SpriteRenderer playerSprite;
    public Animator animator;

    private Rigidbody2D rb;
    private float horizontal;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        horizontal = 0f;

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed ||
                keyboard.leftArrowKey.isPressed)
            {
                horizontal -= 1f;
            }

            if (keyboard.dKey.isPressed ||
                keyboard.rightArrowKey.isPressed)
            {
                horizontal += 1f;
            }
        }

        // Flip Rico depending on movement direction
        if (playerSprite != null)
        {
            if (horizontal > 0f)
                playerSprite.flipX = false;
            else if (horizontal < 0f)
                playerSprite.flipX = true;
        }

        // Switch between Idle and Walk animations
        if (animator != null)
        {
            animator.SetBool(
                "IsWalking",
                Mathf.Abs(horizontal) > 0.01f
            );
        }
    }

    void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(
            horizontal * moveSpeed,
            rb.linearVelocity.y
        );
    }
}
