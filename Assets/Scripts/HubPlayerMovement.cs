
using UnityEngine;
using UnityEngine.InputSystem;

public class HubPlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    public SpriteRenderer playerSprite;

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

        if (keyboard == null) return;

        if (keyboard.aKey.isPressed ||
            keyboard.leftArrowKey.isPressed)
        {
            horizontal = -1f;
        }

        if (keyboard.dKey.isPressed ||
            keyboard.rightArrowKey.isPressed)
        {
            horizontal = 1f;
        }

        // Flip player based on direction
        if (playerSprite != null)
        {
            if (horizontal > 0)
                playerSprite.flipX = false;
            else if (horizontal < 0)
                playerSprite.flipX = true;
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
