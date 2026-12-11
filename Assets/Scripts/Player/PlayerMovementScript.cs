using System.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PlayerMovementScript : MonoBehaviour
{

    [Header("Move Values")]
    [SerializeField]private float moveForce = 1.5f;
    [SerializeField]private float jumpForce = 5.0f;
    [Space, SerializeField]private bool useTogglableSprint;
    [SerializeField] private bool useTogglableCrouch;
    [Space, SerializeField]private float sprintMultiplier = 2f;
    [SerializeField] private float slideSpeedMultiplier = 1.2f;

    public float MoveForce
    {
        get => moveForce;
        set => moveForce = value;
    }

    [Header("Stamina")]
    [SerializeField] private int maxStamina = 100;
    [SerializeField] private int staminaRemovalRate = 1;
    [SerializeField] private int staminaRecoveryRate = 1;
    [SerializeField] private float slideRemovalRate = 0.5f; 

    [Header("Control Values")]
    [SerializeField] private float airControl = 0.3f;
    [SerializeField] private float groundedAirControl = 1f;

    [Header("FOV")]
    [SerializeField] private float playerFOV;
    [SerializeField] private float playerRunFOV;
    [SerializeField] private float playerRunTimerRate = 0.5f;

    [Header("Dash")]
    [SerializeField] private float dashForce = 15f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 1.0f;

    [Tooltip("How fast the speed dissapears after dashing, higher = faster dissapearance")]
    [SerializeField] private float dashSpeedChangeFactor = 25f;

    [Header("Sprinting UI")]
    [SerializeField] GameObject sprintingParticleSystem;

    [Header("Debug")]
    [SerializeField] private int maxJumps = 1;
    [SerializeField] private int jumpsLeft;

    // ==========================================//

    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction sprintAction;
    private InputAction crouchAction;
    private InputAction dashAction;

    private Vector3 finalMoveVector;
    private bool shouldJump;
    private bool grounded;
    private bool shouldSprint;

    public static bool shouldCrouch;

    private bool shouldSlide;
    private float maxFOV;
    private Rigidbody playerRigidBody;

    static public float jumpTimer = 0;

    private bool isDashing;
    private float dashTimer;
    private float dashCooldownTimer;
    private Vector3 dashDirection;

    public bool IsDashing
    {
        get => isDashing;
        set => isDashing = value;
    }

    public bool ShouldJump
    {
        get => shouldJump;
        set => shouldJump = value;
    }

    private bool keepMomentum;
    private float dashMomentumSpeed;
    private Coroutine dashMomentumRoutine;

    private bool grappleMovementActive;

    private float temporaryMovementSpeedMultiplier = 1f;
    private Coroutine movementSpeedBoostCoroutine;

    private float temporaryStaminaDepletionMultiplier = 1f;
    private float temporaryStaminaRecoveryMultiplier = 1f;

    private Coroutine staminaDepletionBoostCoroutine;
    private Coroutine staminaRecoveryBoostCoroutine;

    // ==========================================//

    void Start()
    {
        playerRigidBody = GetComponent<Rigidbody>();
        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");
        sprintAction = InputSystem.actions.FindAction("Sprint");
        crouchAction = InputSystem.actions.FindAction("Crouch");
        dashAction = InputSystem.actions.FindAction("Dash");

        jumpsLeft = maxJumps;
        GameManagerScript.SetStamina(maxStamina);
        GameManagerScript.SetMaxStamina(maxStamina);
        maxFOV = playerFOV;
    }

    // ==========================================//

    void Update()
    {
        Vector2 moveValue = moveAction.ReadValue<Vector2>();
        finalMoveVector = transform.forward * moveValue.y + transform.right * moveValue.x;

        if (grappleMovementActive)
        {
            shouldJump = false;
            shouldSprint = false;
            shouldSlide = false;
            isDashing = false;
            return;
        }

        grounded = PlayerCollisionScript.isGrounded();

        jumpTimer += Time.deltaTime;

        if (grounded && playerRigidBody.linearVelocity.y <= 0  || PlayerCollisionScript.playerWallRunning && playerRigidBody.linearVelocity.y <= 0.05f)
        {
            jumpsLeft = maxJumps;
        }

        if (jumpAction.WasPressedThisFrame() && jumpsLeft > 0 && !GameManagerScript.instance.IsStunned)
        {
            shouldJump = true;
        }

        // Sprint
        if (!useTogglableSprint) shouldSprint = sprintAction.IsPressed();
        else if (sprintAction.WasPressedThisFrame()) shouldSprint = !shouldSprint;
    
        // Crouch
        if (useTogglableCrouch && crouchAction.WasPressedThisFrame()) shouldCrouch = !shouldCrouch;
        else shouldCrouch = crouchAction.IsPressed();
        
        // Dash cooldown
        if (dashCooldownTimer > 0f)
        {
            dashCooldownTimer -= Time.deltaTime;
        }

        // Dash input
        if (dashAction.WasPressedThisFrame() && dashCooldownTimer <= 0f && !isDashing && !GameManagerScript.instance.IsStunned)
        {
            StartDash(moveValue);
        }

        // Dash timer
        if (isDashing)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer <= 0f)
            {
                isDashing = false;
                StartDashMomentum();
            }
        }
    }

    // ==========================================//

    private void FixedUpdate()
    {
        
        // Sprinting Particle System
        if(playerRigidBody.linearVelocity.magnitude > 10 || isDashing)
        {
            sprintingParticleSystem.SetActive(true);
        }
        else
        {
            sprintingParticleSystem.SetActive(false);
        }

        if (grappleMovementActive)
            return;

        if (isDashing)
        {
            ApplyDash();
            return;
        }

        Vector3 velocity = playerRigidBody.linearVelocity;
        Vector3 targetVelocity = finalMoveVector.normalized * moveForce * temporaryMovementSpeedMultiplier;

        StaminaCalculation();
        if(shouldSprint && shouldCrouch && PlayerCollisionScript.isGrounded())shouldSlide = true;
        else shouldSlide = false;

        targetVelocity *= !shouldSprint ? 1 : sprintMultiplier;
        targetVelocity *= !shouldSlide ? 1 : slideSpeedMultiplier;

        if (keepMomentum)
        {
            targetVelocity = dashDirection * dashMomentumSpeed;
        }

        Vector3 appliedVelocity = new Vector3(targetVelocity.x - velocity.x, 0, targetVelocity.z - velocity.z);

        float moveControlMultiplier = grounded ? groundedAirControl : airControl;

        if (PlayerCollisionScript.playerWallRunning && targetVelocity.magnitude > 10)
        {
            //playerRigidBody.linearVelocity = new Vector3(playerRigidBody.linearVelocity.x, 0, playerRigidBody.linearVelocity.z); // Slowly glide down the wall
            playerRigidBody.useGravity = false;
        }
        else
        {
            playerRigidBody.useGravity = true;
        }

        playerRigidBody.AddForce(appliedVelocity * moveControlMultiplier, ForceMode.VelocityChange);

        if (shouldJump)
        {
            playerRigidBody.linearVelocity = new Vector3(playerRigidBody.linearVelocity.x, 0, playerRigidBody.linearVelocity.z);
            playerRigidBody.AddForce(transform.up * jumpForce, ForceMode.VelocityChange);
            shouldJump = false;
            jumpsLeft--;
        }

    }

    // ==========================================

    private void StartDash(Vector2 moveValue)
    {
        // If no input, dash forward
        Vector3 inputDir = transform.forward * moveValue.y + transform.right * moveValue.x;
        if (inputDir.sqrMagnitude > 0.01f)
            dashDirection = inputDir.normalized;
        else
            dashDirection = transform.forward;

        // Cancel any momentum left over from a previous dash
        StopDashMomentum();

        isDashing = true;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;

        // Reset velocity to make dash consistent
        playerRigidBody.linearVelocity = new Vector3(playerRigidBody.linearVelocity.x, 0f, playerRigidBody.linearVelocity.z);
    }

    private void ApplyDash()
    {
        Vector3 dashVelocity = dashDirection * dashForce;
        Vector3 current = playerRigidBody.linearVelocity;
        Vector3 change = new Vector3(dashVelocity.x - current.x, 0f, dashVelocity.z - current.z);

        playerRigidBody.AddForce(change, ForceMode.VelocityChange);
    }

    private void StartDashMomentum()
    {
        StopDashMomentum();
        dashMomentumRoutine = StartCoroutine(DashMomentumRoutine());
    }

    private void StopDashMomentum()
    {
        if (dashMomentumRoutine != null)
        {
            StopCoroutine(dashMomentumRoutine);
            dashMomentumRoutine = null;
        }
        keepMomentum = false;
    }

    private IEnumerator DashMomentumRoutine()
    {
        // Smoothly lerp from the dash speed down to the normal move speed
        keepMomentum = true;
        dashMomentumSpeed = dashForce;

        float time = 0f;
        float difference = Mathf.Abs(dashForce - GetNormalMoveSpeed());

        while (time < difference)
        {
            dashMomentumSpeed = Mathf.Lerp(dashForce, GetNormalMoveSpeed(), time / difference);
            time += Time.deltaTime * dashSpeedChangeFactor;

            yield return null;
        }

        keepMomentum = false;
        dashMomentumRoutine = null;
    }

    private float GetNormalMoveSpeed()
    {
        float speed = moveForce;
        speed *= !shouldSprint ? 1 : sprintMultiplier;
        speed *= !shouldSlide ? 1 : slideSpeedMultiplier;
        return speed;
    }

    // ==========================================//

    public void ApplyPowerUp(PowerUpSO powerUp)
    {
        switch (powerUp.type)
        {
            case PowerUpType.SuperMegaJump:
                maxJumps++;
                break;
            case PowerUpType.BluePill:
                GameManagerScript.SetStamina(GameManagerScript.GetMaxStamina() + 100);
                break;
            case PowerUpType.XtremeSpeed:
                sprintMultiplier += 0.4f;
                break;
        }
    }

    // Enables restricted movement while pulling the player with the grapple.
    public void SetGrappleMovement(bool active)
    {
        grappleMovementActive = active;

        if (active)
        {
            shouldJump = false;
            shouldSprint = false;
            shouldSlide = false;
            isDashing = false;
            StopDashMomentum();
        }
    }

    // Returns sideways movement only, so the player can steer during a pull.
    public Vector3 GetGrappleSidewaysVelocity()
    {
        if (moveAction == null)
            return Vector3.zero;

        float sidewaysInput = moveAction.ReadValue<Vector2>().x;

        return transform.right * sidewaysInput * moveForce;
    }

    private void StaminaCalculation()
    {
        if (shouldSprint)
        {
            
            if (GameManagerScript.GetStamina() <= 0)
            {
                shouldSprint = false;

                CameraScript.SetCameraFOV(Mathf.MoveTowards(CameraScript.GetCameraFov(), maxFOV, playerRunTimerRate * Time.fixedDeltaTime));
            }
            else
            {
                float staminaDepletion = (staminaRemovalRate + (shouldSlide ? slideRemovalRate : 0f)) * temporaryStaminaDepletionMultiplier;

                GameManagerScript.SetStamina(GameManagerScript.GetStamina() - staminaDepletion);

                CameraScript.SetCameraFOV(Mathf.MoveTowards(CameraScript.GetCameraFov(), maxFOV + playerRunFOV, playerRunTimerRate * Time.fixedDeltaTime));
            }
        }
        else
        {
            if (GameManagerScript.GetStamina() < maxStamina)
            {
                float staminaRecovery = staminaRecoveryRate * temporaryStaminaRecoveryMultiplier;

                GameManagerScript.SetStamina(Mathf.Min(GameManagerScript.GetStamina() + staminaRecovery, maxStamina));
            }

            CameraScript.SetCameraFOV(Mathf.MoveTowards(CameraScript.GetCameraFov(), maxFOV, playerRunTimerRate * Time.fixedDeltaTime));
        }
    }

    public void ApplyTemporaryStaminaDepletionMultiplier(float multiplier, float duration)
    {
        if (staminaDepletionBoostCoroutine != null)
            StopCoroutine(staminaDepletionBoostCoroutine);

        temporaryStaminaDepletionMultiplier = Mathf.Max(0.1f, multiplier);

        staminaDepletionBoostCoroutine = StartCoroutine(ResetStaminaDepletionMultiplier(duration));
    }

    private IEnumerator ResetStaminaDepletionMultiplier(float duration)
    {
        yield return new WaitForSeconds(duration);

        temporaryStaminaDepletionMultiplier = 1f;
        staminaDepletionBoostCoroutine = null;
    }

    public void ApplyTemporaryStaminaRecoveryMultiplier(float multiplier, float duration)
    {
        if (staminaRecoveryBoostCoroutine != null)
            StopCoroutine(staminaRecoveryBoostCoroutine);

        temporaryStaminaRecoveryMultiplier = Mathf.Max(0.1f, multiplier);

        staminaRecoveryBoostCoroutine = StartCoroutine(ResetStaminaRecoveryMultiplier(duration));
    }

    private IEnumerator ResetStaminaRecoveryMultiplier(float duration)
    {
        yield return new WaitForSeconds(duration);

        temporaryStaminaRecoveryMultiplier = 1f;
        staminaRecoveryBoostCoroutine = null;
    }

    // ==========================================//

    public void ApplyTemporaryMovementSpeedMultiplier(float multiplier, float duration)
    {
        if (movementSpeedBoostCoroutine != null)StopCoroutine(movementSpeedBoostCoroutine);

        temporaryMovementSpeedMultiplier = Mathf.Max(1f, multiplier);

        movementSpeedBoostCoroutine = StartCoroutine(ResetMovementSpeedMultiplier(duration));
    }

    private IEnumerator ResetMovementSpeedMultiplier(float duration)
    {
        yield return new WaitForSeconds(duration);

        temporaryMovementSpeedMultiplier = 1f;
        movementSpeedBoostCoroutine = null;
    }
}