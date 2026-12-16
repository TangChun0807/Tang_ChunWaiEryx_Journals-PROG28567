using System;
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
    public Vector2 groundCheckOffset = new Vector2(0f, -0.65f);
    public Vector2 groundCheckSize = new Vector2(0.5f, 0.1f);
    public LayerMask groundCheckMask;
    private bool grounded = false;
    public float apexHeight = 3f;
    public float apexTime = 0.5f;
    private float gravity;
    private float jumpVelocity;
    private float verticalSpeed = 0f;
    private bool isJumping = false;
    public float terminalSpeed = 15f;
    public float coyoteTime = 0.15f;
    private float coyoteTimer = 0f;
    public float dashSpeed = 15f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 0.5f;
    private float dashTimer = 0f;
    private float dashCooldownTimer = 0f;
    private float dashDirection;
    private bool isDashing = false;
    private bool canAirDash = true;
    public Vector2 wallCheckOffset = new Vector2(0.35f, 0f);
    public Vector2 wallCheckSize = new Vector2(0.15f, 0.8f);
    private bool touchingLeftWall = false;
    private bool touchingRightWall = false;
    public float wallJumpHorizontalSpeed = 8f;
    public float wallJumpVerticalSpeed = 12f;
    public float wallJumpDuration = 0.2f;
    private float wallJumpTimer = 0f;
    private bool isWallJumping = false;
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
                respawn();
            }

            return;
        }

        checkForGround();
        checkForWalls();

        if (Keyboard.current.kKey.wasPressedThisFrame)
        {
            die();
            return;
        }

        if (dashCooldownTimer > 0)
        {
            dashCooldownTimer -= Time.deltaTime;
        }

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

    public void movementUpdate(Vector2 movementInput)
    {
        playerInput = movementInput;
    }

    void FixedUpdate()
    {
        if (CurrentState == CharacterState.dead)
        {
            return;
        }

        checkForGround();

        if (isDashing)
        {
            horizontalSpeed = dashDirection * dashSpeed;
            verticalSpeed = 0;

            rigi.linearVelocity = new Vector2(
                horizontalSpeed, verticalSpeed);

            updateCharacterState();

            dashTimer -= Time.fixedDeltaTime;

            if (dashTimer <= 0)
            {
                isDashing = false;
                horizontalSpeed = dashDirection * moveSpeed;
                dashCooldownTimer = dashCooldown;
            }

            return;
        }

  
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

      
        if (!grounded || verticalSpeed > 0)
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

        
        if (isJumping)
        {
            verticalSpeed = jumpVelocity;
            isJumping = false;
        }

        rigi.linearVelocity = new Vector2(
            horizontalSpeed, verticalSpeed);

        updateCharacterState();
    }

    private void startDash()
    {
        if (!grounded)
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

    private void checkForGround()
    {
        grounded = Physics2D.OverlapBox(
            transform.position + (Vector3)groundCheckOffset,
            groundCheckSize,
            0,
            groundCheckMask);
    }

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

    public bool isWalking()
    {
        return CurrentState == CharacterState.walking;
    }

    public bool isGrounded()
    {
        return grounded;
    }

    public bool isFalling()
    {
        return !grounded && verticalSpeed < 0;
    }

    public FacingDirection getFacingDirection()
    {
        return lastDirection;
    }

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

    private void changeState(CharacterState newState)
    {
        if (CurrentState == newState)
        {
            return;
        }

        CurrentState = newState;
        OnStateChanged?.Invoke();
    }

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