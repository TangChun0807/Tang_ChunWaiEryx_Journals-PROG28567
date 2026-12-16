using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    // Control the maximum walking speed, acceleration and deceleration.
    public float moveSpeed = 5f;
    public float acceleration = 15f;
    public float deceleration = 20f;
    // Store the Rigidbody2D, movement input and current horizontal speed.
    private Rigidbody2D rigi;
    private Vector2 playerInput;
    private float horizontalSpeed = 0f;
    // Remember the direction the player is facing.
    private FacingDirection lastDirection = FacingDirection.right;
    // Store the ground collider reference and settings for ground detection.
    public Collider2D groundCollier;
    public Vector2 groundCheckOffset = new Vector2(0f, -0.65f);
    public Vector2 groundCheckSize = new Vector2(0.5f, 0.1f);
    public LayerMask groundCheckMask;
    // Track whether the player is touching the ground.
    private bool grounded = false;
    // Control the jump height and time to reach the highest point.
    public float apexHeight = 3f;
    public float apexTime = 0.5f;
    // Store the calculated gravity, jump velocity and current vertical speed.
    private float gravity;
    private float jumpVelocity;
    private float verticalSpeed = 0f;
    // Track whether a normal jump has been requested.
    private bool isJumping = false;
    // Limit falling speed and allow jumping shortly after leaving a platform.
    public float terminalSpeed = 15f;
    public float coyoteTime = 0.15f;
    // Track the remaining time allowed for a coyote jump.
    private float coyoteTimer = 0f;
    // Control the dash speed, duration and cooldown between dashes.
    public float dashSpeed = 15f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 0.5f;
    // Track the remaining dash time, cooldown and dash direction.
    private float dashTimer = 0f;
    private float dashCooldownTimer = 0f;
    private float dashDirection;
    // Track whether the player is dashing and whether an air dash is available.
    private bool isDashing = false;
    private bool canAirDash = true;
    // Control the position and size of the wall detection boxes.
    public Vector2 wallCheckOffset = new Vector2(0.35f, 0f);
    public Vector2 wallCheckSize = new Vector2(0.15f, 0.8f);
    // Track whether the player is touching a wall on either side.
    private bool touchingLeftWall = false;
    private bool touchingRightWall = false;
    // Control the speed and duration of the wall jump movement.
    public float wallJumpHorizontalSpeed = 8f;
    public float wallJumpVerticalSpeed = 12f;
    public float wallJumpDuration = 0.2f;
    // Track the wall jump timer and whether a wall jump is active.
    private float wallJumpTimer = 0f;
    private bool isWallJumping = false;
    // Store the respawn position and delay before the player returns.
    public Transform spawnPoint;
    public float respawnDelay = 1.5f;
    // Track the remaining time before respawning.
    private float respawnTimer = 0f;

    // Define the two directions the player can face.
    public enum FacingDirection
    {
        left, right
    }

    // Define the possible movement and animation states.
    public enum CharacterState
    {
        idle, walking, jumping, falling, dead
    }

    // Store the current state so other scripts can read it.
    public CharacterState CurrentState { get; private set; }

    // Notify other scripts when the character state changes.
    public Action OnStateChanged;

    void Start()
    {
        rigi = GetComponent<Rigidbody2D>();

        // Disable Unity gravity because we calculate our own gravity.
        rigi.gravityScale = 0;

        // Calculate gravity and jump velocity using the jump height and apex time.
        gravity = -2 * apexHeight / Mathf.Pow(apexTime, 2);
        jumpVelocity = 2 * apexHeight / apexTime;
    }

    void Update()
    {
        // Wait for the respawn timer while the player is dead.
        if (CurrentState == CharacterState.dead)
        {
            respawnTimer -= Time.deltaTime;

            if (respawnTimer <= 0)
            {
                respawn();
            }

            return;
        }

        checkForGround();
        checkForWalls();

        // Press K to test the death and respawn mechanic.
        if (Keyboard.current.kKey.wasPressedThisFrame)
        {
            die();
            return;
        }

        // Reduce the cooldown timer until the next dash is available.
        if (dashCooldownTimer > 0)
        {
            dashCooldownTimer -= Time.deltaTime;
        }

        // Reset coyote time and air dash when the player is on the ground.
        if (grounded && verticalSpeed <= 0 && !isJumping)
        {
            coyoteTimer = coyoteTime;
            canAirDash = true;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        if (isDashing)
        {
            return;
        }

        // Read A and D input and update the facing direction.
        Vector2 input = new Vector2();

        if (Keyboard.current.aKey.isPressed)
        {
            input.x = -1;

            if (!isWallJumping)
            {
                lastDirection = FacingDirection.left;
            }
        }

        if (Keyboard.current.dKey.isPressed)
        {
            input.x = 1;

            if (!isWallJumping)
            {
                lastDirection = FacingDirection.right;
            }
        }

        movementUpdate(input);

        if (isWallJumping)
        {
            return;
        }

        // Start a dash only when the cooldown is finished and a dash is available.
        if (Keyboard.current.leftShiftKey.wasPressedThisFrame)
        {
            if (dashCooldownTimer <= 0)
            {
                if (grounded || canAirDash)
                {
                    startDash();
                    return;
                }
            }
        }

        // Choose a normal jump, wall jump or coyote jump when Space is pressed.
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (grounded)
            {
                isJumping = true;
                coyoteTimer = 0;
            }
            else if (touchingLeftWall)
            {
                wallJump(1f);
            }
            else if (touchingRightWall)
            {
                wallJump(-1f);
            }
            else if (coyoteTimer > 0)
            {
                isJumping = true;
                coyoteTimer = 0;
            }
        }
    }

    // Store the movement input for use in FixedUpdate.
    public void movementUpdate(Vector2 movementInput)
    {
        playerInput = movementInput;
    }

    // Update the physics movement using a fixed time step.
    void FixedUpdate()
    {
        if (CurrentState == CharacterState.dead)
        {
            return;
        }

        checkForGround();

        if (isDashing)
        {
            // Replace normal movement with dash speed and prevent falling during the dash.
            horizontalSpeed = dashDirection * dashSpeed;
            verticalSpeed = 0;

            rigi.linearVelocity = new Vector2(
                horizontalSpeed, verticalSpeed);

            updateCharacterState();

            // Reduce the dash timer to control how long the dash lasts.
            dashTimer -= Time.fixedDeltaTime;

            // End the dash, restore walking speed and start the cooldown.
            if (dashTimer <= 0)
            {
                isDashing = false;
                horizontalSpeed = dashDirection * moveSpeed;
                dashCooldownTimer = dashCooldown;
            }

            return;
        }

        // Keep the wall jump movement active before allowing normal horizontal control.
        if (isWallJumping)
        {
            wallJumpTimer -= Time.fixedDeltaTime;

            if (wallJumpTimer <= 0)
            {
                isWallJumping = false;
            }
        }
        else
        {
            // Gradually change horizontal speed using acceleration and deceleration.
            float targetSpeed = playerInput.x * moveSpeed;

            if (playerInput.x != 0)
            {
                horizontalSpeed = Mathf.MoveTowards(
                    horizontalSpeed,
                    targetSpeed,
                    acceleration * Time.fixedDeltaTime);
            }
            else
            {
                horizontalSpeed = Mathf.MoveTowards(
                    horizontalSpeed,
                    0,
                    deceleration * Time.fixedDeltaTime);
            }
        }

        // Apply custom gravity while airborne and stop vertical movement on the ground.
        if (!grounded || verticalSpeed > 0)
        {
            verticalSpeed += gravity * Time.fixedDeltaTime;

            // Limit the maximum falling speed.
            if (verticalSpeed < -terminalSpeed)
            {
                verticalSpeed = -terminalSpeed;
            }
        }
        else
        {
            verticalSpeed = 0;
        }

        // Apply the calculated jump velocity once when a jump is requested.
        if (isJumping)
        {
            verticalSpeed = jumpVelocity;
            isJumping = false;
        }

        rigi.linearVelocity = new Vector2(
            horizontalSpeed, verticalSpeed);

        updateCharacterState();
    }

    // Prepare the dash direction, duration and movement settings.
    private void startDash()
    {
        // Disable air dash after using it so the player cannot dash again before landing.
        if (!grounded)
        {
            canAirDash = false;
        }

        // Choose the dash direction based on the current facing direction.
        if (lastDirection == FacingDirection.right)
        {
            dashDirection = 1f;
        }
        else
        {
            dashDirection = -1f;
        }

        isDashing = true;
        dashTimer = dashDuration;

        isJumping = false;
        coyoteTimer = 0;
        verticalSpeed = 0;
    }

    // Push the player upwards and away from the wall using horizontal and vertical speed.
    private void wallJump(float direction)
    {
        horizontalSpeed = direction * wallJumpHorizontalSpeed;
        verticalSpeed = wallJumpVerticalSpeed;

        isWallJumping = true;
        wallJumpTimer = wallJumpDuration;

        isJumping = false;
        coyoteTimer = 0;

        if (direction > 0)
        {
            lastDirection = FacingDirection.right;
        }
        else
        {
            lastDirection = FacingDirection.left;
        }
    }

    // Use OverlapBox to detect the ground using the selected layer mask.
    private void checkForGround()
    {
        grounded = Physics2D.OverlapBox(
            transform.position + (Vector3)groundCheckOffset,
            groundCheckSize,
            0,
            groundCheckMask);
    }

    // Use two OverlapBoxes to detect walls on the left and right sides.
    private void checkForWalls()
    {
        Vector2 leftOffset = new Vector2(
            -wallCheckOffset.x, wallCheckOffset.y);

        touchingLeftWall = Physics2D.OverlapBox(
            transform.position + (Vector3)leftOffset,
            wallCheckSize,
            0,
            groundCheckMask);

        touchingRightWall = Physics2D.OverlapBox(
            transform.position + (Vector3)wallCheckOffset,
            wallCheckSize,
            0,
            groundCheckMask);
    }

    // Return whether the player is currently walking.
    public bool isWalking()
    {
        return CurrentState == CharacterState.walking;
    }

    // Return the current ground detection result.
    public bool isGrounded()
    {
        return grounded;
    }

    // Check whether the player is airborne and moving downwards.
    public bool isFalling()
    {
        return !grounded && verticalSpeed < 0;
    }

    // Return the facing direction for other scripts such as PlayerVisuals.
    public FacingDirection getFacingDirection()
    {
        return lastDirection;
    }

    // Choose the character state based on movement and ground detection.
    private void updateCharacterState()
    {
        if (CurrentState == CharacterState.dead)
        {
            return;
        }

        if (isDashing)
        {
            if (grounded)
            {
                changeState(CharacterState.walking);
            }
            else
            {
                changeState(CharacterState.jumping);
            }

            return;
        }

        if (verticalSpeed > 0)
        {
            changeState(CharacterState.jumping);
        }
        else if (!grounded)
        {
            changeState(CharacterState.falling);
        }
        else if (horizontalSpeed != 0)
        {
            changeState(CharacterState.walking);
        }
        else
        {
            changeState(CharacterState.idle);
        }
    }

    // Change the state only when needed and notify the animation script.
    private void changeState(CharacterState newState)
    {
        if (CurrentState == newState)
        {
            return;
        }

        CurrentState = newState;
        OnStateChanged?.Invoke();
    }

    // Stop movement, reset special movement and start the respawn timer.
    public void die()
    {
        if (CurrentState == CharacterState.dead)
        {
            return;
        }

        horizontalSpeed = 0;
        verticalSpeed = 0;
        playerInput = Vector2.zero;

        isJumping = false;
        coyoteTimer = 0;

        isDashing = false;
        dashTimer = 0;
        dashCooldownTimer = 0;

        isWallJumping = false;
        wallJumpTimer = 0;

        rigi.linearVelocity = Vector2.zero;

        changeState(CharacterState.dead);

        respawnTimer = respawnDelay;
    }

    // Return the player to the spawn point and reset movement and character state.
    public void respawn()
    {
        if (spawnPoint == null)
        {
            return;
        }

        rigi.position = spawnPoint.position;

        horizontalSpeed = 0;
        verticalSpeed = 0;
        playerInput = Vector2.zero;

        isJumping = false;
        coyoteTimer = 0;

        isDashing = false;
        canAirDash = true;
        dashTimer = 0;
        dashCooldownTimer = 0;

        isWallJumping = false;
        wallJumpTimer = 0;

        respawnTimer = 0;

        rigi.linearVelocity = Vector2.zero;

        lastDirection = FacingDirection.right;

        changeState(CharacterState.idle);
    }

    // Display the ground and wall detection boxes in the Scene View for testing.
    public void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(
            transform.position + (Vector3)groundCheckOffset,
            groundCheckSize);

        Gizmos.DrawWireCube(
            transform.position + (Vector3)wallCheckOffset,
            wallCheckSize);

        Vector2 leftOffset = new Vector2(
            -wallCheckOffset.x, wallCheckOffset.y);

        Gizmos.DrawWireCube(
            transform.position + (Vector3)leftOffset,
            wallCheckSize);
    }

    // Launch the player upwards and cancel other special movement to prevent conflicts.
    public void bounce(float bounceSpeed)
    {
        if (CurrentState == CharacterState.dead)
        {
            return;
        }

        verticalSpeed = bounceSpeed;

        isJumping = false;
        isDashing = false;
        isWallJumping = false;

        dashTimer = 0;
        wallJumpTimer = 0;
        coyoteTimer = 0;
    }
}
