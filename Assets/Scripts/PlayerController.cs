using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float acceleration = 15f;
    public float deceleration = 20f;
    private Rigidbody2D rigi;
    private Vector2 playerInput;
    private float horizontalSpeed = 0f;
    private FacingDirection lastDirection = FacingDirection.right;
    public Collider2D groundCollier;
    public float apexHeight = 3f;
    public float apexTime = 0.5f;
    private float gravity;
    private float jumpVelocity;
    private float verticalSpeed = 0f;
    private bool isJumping = false;
    public float terminalSpeed = 15f;
    public float coyoteTime = 0.15f;
    private float coyoteTimer = 0f;

    public enum FacingDirection
    {
        left, right
    }

    void Start()
    {
        rigi = GetComponent<Rigidbody2D>();

        rigi.gravityScale = 0;

        gravity = -2 * apexHeight / Mathf.Pow(apexTime, 2);
        jumpVelocity = 2 * apexHeight / apexTime;
    }

    void Update()
    {
        Vector2 input = new Vector2();

        if (Keyboard.current.aKey.isPressed)
        {
            input.x = -1;
            lastDirection = FacingDirection.left;
        }

        if (Keyboard.current.dKey.isPressed)
        {
            input.x = 1;
            lastDirection = FacingDirection.right;
        }

  
        if (IsGrounded() && verticalSpeed <= 0 && !isJumping)
        {
            coyoteTimer = coyoteTime;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame && coyoteTimer > 0)
        {
            isJumping = true;
            coyoteTimer = 0;
        }

        MovementUpdate(input);
    }

    public void MovementUpdate(Vector2 movementInput)
    {
        playerInput = movementInput;
    }

    void FixedUpdate()
    {
        float targetSpeed = playerInput.x * moveSpeed;

        if (playerInput.x != 0)
        {
            if (horizontalSpeed < targetSpeed)
            {
                horizontalSpeed += acceleration * Time.fixedDeltaTime;

                if (horizontalSpeed > targetSpeed)
                {
                    horizontalSpeed = targetSpeed;
                }
            }

            if (horizontalSpeed > targetSpeed)
            {
                horizontalSpeed -= acceleration * Time.fixedDeltaTime;

                if (horizontalSpeed < targetSpeed)
                {
                    horizontalSpeed = targetSpeed;
                }
            }
        }
        else
        {
            if (horizontalSpeed > 0)
            {
                horizontalSpeed -= deceleration * Time.fixedDeltaTime;

                if (horizontalSpeed < 0)
                {
                    horizontalSpeed = 0;
                }
            }

            if (horizontalSpeed < 0)
            {
                horizontalSpeed += deceleration * Time.fixedDeltaTime;

                if (horizontalSpeed > 0)
                {
                    horizontalSpeed = 0;
                }
            }
        }

       
        if (!IsGrounded() || verticalSpeed > 0)
        {
            verticalSpeed += gravity * Time.fixedDeltaTime;

    
            verticalSpeed = Mathf.Clamp(verticalSpeed, -terminalSpeed, jumpVelocity);
        }
        else
        {
            verticalSpeed = 0;
        }

        if (isJumping)
        {
            verticalSpeed = jumpVelocity;
            isJumping = false;
        }

        rigi.linearVelocity = new Vector2(horizontalSpeed, verticalSpeed);
    }

    public bool IsWalking()
    {
        if (rigi.linearVelocity.x != 0)
        {
            return true;
        }

        return false;
    }

    public bool IsGrounded()
    {
        if (rigi.IsTouching(groundCollier))
        {
            return true;
        }

        return false;
    }

    public FacingDirection GetFacingDirection()
    {
        return lastDirection;
    }
}