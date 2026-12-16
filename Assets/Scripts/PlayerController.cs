using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Horizontal Movement")]
    public float moveSpeed = 5f;
    public float acceleration = 15f;
    public float deceleration = 20f;

    private Rigidbody2D rigi;
    private Vector2 playerInput;
    private float horizontalSpeed = 0f;

    private FacingDirection lastDirection = FacingDirection.right;

    [Header("Ground Detection")]
    public Collider2D groundCollier;
    public Vector2 groundCheckOffset = new Vector2(0f, -0.65f);
    public Vector2 groundCheckSize = new Vector2(0.5f, 0.1f);
    public LayerMask groundCheckMask;

    private bool isGrounded = false;

    [Header("Vertical Movement")]
    public float apexHeight = 3f;
    public float apexTime = 0.5f;

    private float gravity;
    private float jumpVelocity;
    private float verticalSpeed = 0f;
    private bool isJumping = false;

    public float terminalSpeed = 15f;
    public float coyoteTime = 0.15f;

    private float coyoteTimer = 0f;

    [Header("Dash")]
    public float dashSpeed = 15f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 0.5f;

    private float dashTimer = 0f;
    private float dashCooldownTimer = 0f;
    private float dashDirection;

    private bool isDashing = false;
    private bool canAirDash = true;

    [Header("Wall Detection")]
    public Vector2 wallCheckOffset = new Vector2(0.35f, 0f);
    public Vector2 wallCheckSize = new Vector2(0.15f, 0.8f);

    private bool touchingLeftWall = false;
    private bool touchingRightWall = false;

    [Header("Wall Jump")]
    public float wallJumpHorizontalSpeed = 8f;
    public float wallJumpVerticalSpeed = 12f;
    public float wallJumpDuration = 0.2f;

    private float wallJumpTimer = 0f;
    private bool isWallJumping = false;

    [Header("Respawn")]
    public Transform spawnPoint;
    public float respawnDelay = 1.5f;

    private float respawnTimer = 0f;

    public enum FacingDirection
    {
        left, right
    }

    public enum CharacterState
    {
        idle, walking, jumping, falling, dead
    }

    public CharacterState CurrentState { get; private set; }

    public Action OnStateChanged;

    void Start()
    {
        rigi = GetComponent<Rigidbody2D>();

        rigi.gravityScale = 0;

        gravity = -2 * apexHeight / Mathf.Pow(apexTime, 2);
        jumpVelocity = 2 * apexHeight / apexTime;
    }

    void Update()
    {
        if (CurrentState == CharacterState.dead)
        {
            respawnTimer -= Time.deltaTime;

            if (respawnTimer <= 0)
            {
                Respawn();
            }

            return;
        }

        CheckForGround();
        CheckForWalls();

        if (Keyboard.current.kKey.wasPressedThisFrame)
        {
            Die();
            return;
        }

        if (dashCooldownTimer > 0)
        {
            dashCooldownTimer -= Time.deltaTime;
        }

        if (isGrounded && verticalSpeed <= 0 && !isJumping)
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

        MovementUpdate(input);

        if (isWallJumping)
        {
            return;
        }

        if (Keyboard.current.leftShiftKey.wasPressedThisFrame)
        {
            if (dashCooldownTimer <= 0)
            {
                if (isGrounded || canAirDash)
                {
                    StartDash();
                    return;
                }
            }
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (isGrounded)
            {
                isJumping = true;
                coyoteTimer = 0;
            }
            else if (touchingLeftWall)
            {
                WallJump(1f);
            }
            else if (touchingRightWall)
            {
                WallJump(-1f);
            }
            else if (coyoteTimer > 0)
            {
                isJumping = true;
                coyoteTimer = 0;
            }
        }
    }

    public void MovementUpdate(Vector2 movementInput)
    {
        playerInput = movementInput;
    }

    void FixedUpdate()
    {
        if (CurrentState == CharacterState.dead)
        {
            return;
        }

        CheckForGround();

        // Dash Movement
        if (isDashing)
        {
            horizontalSpeed = dashDirection * dashSpeed;
            verticalSpeed = 0;

            rigi.linearVelocity = new Vector2(
                horizontalSpeed, verticalSpeed);

            UpdateCharacterState();

            dashTimer -= Time.fixedDeltaTime;

            if (dashTimer <= 0)
            {
                isDashing = false;
                horizontalSpeed = dashDirection * moveSpeed;
                dashCooldownTimer = dashCooldown;
            }

            return;
        }

        // Wall Jump Movement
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
            // Normal Horizontal Movement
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

        // Vertical Movement
        if (!isGrounded || verticalSpeed > 0)
        {
            verticalSpeed += gravity * Time.fixedDeltaTime;

            if (verticalSpeed < -terminalSpeed)
            {
                verticalSpeed = -terminalSpeed;
            }
        }
        else
        {
            verticalSpeed = 0;
        }

        // Normal Jump
        if (isJumping)
        {
            verticalSpeed = jumpVelocity;
            isJumping = false;
        }

        rigi.linearVelocity = new Vector2(
            horizontalSpeed, verticalSpeed);

        UpdateCharacterState();
    }

    private void StartDash()
    {
        if (!isGrounded)
        {
            canAirDash = false;
        }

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

    private void WallJump(float direction)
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

    private void CheckForGround()
    {
        isGrounded = Physics2D.OverlapBox(
            transform.position + (Vector3)groundCheckOffset,
            groundCheckSize,
            0,
            groundCheckMask);
    }

    private void CheckForWalls()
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

    public bool IsWalking()
    {
        return CurrentState == CharacterState.walking;
    }

    public bool IsGrounded()
    {
        return isGrounded;
    }

    public bool IsFalling()
    {
        return !isGrounded && verticalSpeed < 0;
    }

    public FacingDirection GetFacingDirection()
    {
        return lastDirection;
    }

    private void UpdateCharacterState()
    {
        if (CurrentState == CharacterState.dead)
        {
            return;
        }

        if (isDashing)
        {
            if (isGrounded)
            {
                ChangeState(CharacterState.walking);
            }
            else
            {
                ChangeState(CharacterState.jumping);
            }

            return;
        }

        if (verticalSpeed > 0)
        {
            ChangeState(CharacterState.jumping);
        }
        else if (!isGrounded)
        {
            ChangeState(CharacterState.falling);
        }
        else if (horizontalSpeed != 0)
        {
            ChangeState(CharacterState.walking);
        }
        else
        {
            ChangeState(CharacterState.idle);
        }
    }

    private void ChangeState(CharacterState newState)
    {
        if (CurrentState == newState)
        {
            return;
        }

        CurrentState = newState;
        OnStateChanged?.Invoke();
    }

    public void Die()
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

        ChangeState(CharacterState.dead);

        respawnTimer = respawnDelay;
    }

    public void Respawn()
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

        ChangeState(CharacterState.idle);
    }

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
}