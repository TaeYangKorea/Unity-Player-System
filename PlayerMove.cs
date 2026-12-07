using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMove : MonoBehaviour
{
    public float speed = 5f;
    public float sprintSpeed = 9f;
    public float turnSpeed = 10f;
    public float jumpForce = 7f;

    public float acceleration = 25f;
    public float deceleration = 30f;
    public float airControl = 0.7f;

    public Transform cameraTransform;
    public Animator animator;
    public Rigidbody rb;
    public CapsuleCollider capsuleCollider;

    [Header("Ground Check")]
    public LayerMask groundLayer = ~0;
    public float groundCheckExtraDistance = 0.2f;

    [Header("Lock On")]
    public LockOnController lockOnController;

    [Header("Movement Lock")]
    public bool movementLocked;

    [Header("Sword")]
    public SwordEquipController swordEquipController;

    [Header("Camera")]
    public CameraTargetController cameraTargetController;

    [Header("Footstep Audio")]
    public AudioClip footstepSfx;
    public float walkFootstepInterval = 0.46f;
    public float sprintFootstepInterval = 0.32f;
    [Range(0f, 1f)] public float footstepVolumeMultiplier = 0.45f;

    private float footstepTimer;

    [Header("External Force")]
    public Vector3 externalForce;
    public float externalForceDamping = 12f;

    private bool isGrounded;
    private bool wasGrounded;
    private bool isJumping;

    private Vector2 moveInput;
    private bool jumpPressed;
    private bool sprintHeld;

    private bool ignoreMovementUntilKeysReleased;

    void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody>();

        if (capsuleCollider == null)
            capsuleCollider = GetComponent<CapsuleCollider>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (lockOnController == null)
            lockOnController = GetComponent<LockOnController>();

        if (swordEquipController == null)
            swordEquipController = GetComponent<SwordEquipController>();

        if (cameraTargetController == null)
            cameraTargetController = FindFirstObjectByType<CameraTargetController>();
    }

    void Update()
    {
        CheckGround();

        if (IsSwordActionLocked())
        {
            ResetMoveInput();
            UpdateAnimator();
            HandleLanding();
            return;
        }

        ReadInput();
        UpdateAnimator();
        HandleFootstepAudio();

        if (!movementLocked)
        {
            HandleJump();
        }

        HandleLanding();
    }

    void FixedUpdate()
    {
        if (IsSwordActionLocked())
        {
            StopHorizontalMovement();
            ApplyExternalForce();
            return;
        }

        if (!movementLocked)
        {
            HandleRotation();
            HandleMovement();
        }

        ApplyExternalForce();
    }

    void ReadInput()
    {
        if (Keyboard.current == null)
        {
            ResetMoveInput();
            return;
        }

        if (ignoreMovementUntilKeysReleased)
        {
            if (AreMovementKeysReleased())
            {
                ignoreMovementUntilKeysReleased = false;
            }
            else
            {
                ResetMoveInput();
                return;
            }
        }

        Vector2 input = Vector2.zero;

        if (Keyboard.current.wKey.isPressed) input.y += 1;
        if (Keyboard.current.sKey.isPressed) input.y -= 1;
        if (Keyboard.current.aKey.isPressed) input.x -= 1;
        if (Keyboard.current.dKey.isPressed) input.x += 1;

        moveInput = input.normalized;
        jumpPressed = Keyboard.current.spaceKey.wasPressedThisFrame;
        sprintHeld = Keyboard.current.leftShiftKey.isPressed;
    }

    bool AreMovementKeysReleased()
    {
        return !Keyboard.current.wKey.isPressed
            && !Keyboard.current.sKey.isPressed
            && !Keyboard.current.aKey.isPressed
            && !Keyboard.current.dKey.isPressed
            && !Keyboard.current.spaceKey.isPressed
            && !Keyboard.current.leftShiftKey.isPressed;
    }

    bool IsLockedOn()
    {
        return lockOnController != null && lockOnController.IsLockedOn;
    }

    Transform GetLockOnTarget()
    {
        if (lockOnController == null) return null;
        return lockOnController.CurrentTarget;
    }

    bool IsSwordActionLocked()
    {
        return swordEquipController != null && swordEquipController.IsBusy;
    }

    public void ResetMoveInput()
    {
        moveInput = Vector2.zero;
        jumpPressed = false;
        sprintHeld = false;

        if (animator != null)
        {
            animator.SetFloat("moveX", 0f);
            animator.SetFloat("moveZ", 0f);
            animator.SetBool("isSprint", false);
        }

        if (rb != null)
        {
            StopHorizontalMovement();
            rb.angularVelocity = Vector3.zero;
        }
    }

    public void SetMovementLocked(bool locked)
    {
        movementLocked = locked;

        if (locked)
        {
            ResetMoveInput();
            StopHorizontalMovement();
        }
    }

    void StopHorizontalMovement()
    {
        if (rb == null) return;
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
    }

    public void BlockMovementUntilKeysReleased()
    {
        ignoreMovementUntilKeysReleased = true;
        ResetMoveInput();
    }

    void UpdateAnimator()
    {
        if (animator == null) return;

        bool lockedOn = IsLockedOn();
        bool canSprintDirection = !lockedOn || moveInput.y > 0f;
        bool isSprint = sprintHeld && moveInput.magnitude > 0f && canSprintDirection && !movementLocked && !IsSwordActionLocked();

        animator.SetFloat("moveX", moveInput.x, 0.1f, Time.deltaTime);
        animator.SetFloat("moveZ", moveInput.y, 0.1f, Time.deltaTime);
        animator.SetBool("isGrounded", isGrounded);
        animator.SetBool("isSprint", isSprint);
    }

    void HandleRotation()
    {
        if (rb == null) return;

        Quaternion targetRotation = rb.rotation;
        Transform lockTarget = GetLockOnTarget();

        if (lockTarget != null)
        {
            Vector3 targetDir = lockTarget.position - transform.position;
            targetDir.y = 0f;

            if (targetDir.sqrMagnitude > 0.001f)
                targetRotation = Quaternion.LookRotation(targetDir.normalized);
        }
        else
        {
            if (cameraTransform == null) return;

            Vector3 camForward = cameraTransform.forward;
            camForward.y = 0f;
            camForward.Normalize();

            if (camForward.sqrMagnitude > 0.001f)
                targetRotation = Quaternion.LookRotation(camForward);
        }

        Quaternion newRotation = Quaternion.Lerp(
            rb.rotation,
            targetRotation,
            turnSpeed * Time.fixedDeltaTime
        );

        rb.MoveRotation(newRotation);
    }

    void HandleMovement()
    {
        if (rb == null || cameraTransform == null) return;

        Vector3 camForward = cameraTransform.forward;
        Vector3 camRight = cameraTransform.right;

        camForward.y = 0f;
        camRight.y = 0f;

        camForward.Normalize();
        camRight.Normalize();

        Vector3 desiredMoveDir = (camForward * moveInput.y + camRight * moveInput.x).normalized;

        bool lockedOn = IsLockedOn();
        bool canSprintDirection = !lockedOn || moveInput.y > 0f;
        bool isSprint = sprintHeld && moveInput.magnitude > 0f && canSprintDirection;
        float targetMaxSpeed = isSprint ? sprintSpeed : speed;

        if (!isGrounded)
            targetMaxSpeed *= airControl;

        float inputAmount = moveInput.magnitude;
        float desiredSpeed = targetMaxSpeed * inputAmount;

        Vector3 currentVelocity = rb.linearVelocity;
        Vector3 currentHorizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);

        float currentSpeed = currentHorizontal.magnitude;
        float speedRate = inputAmount > 0.01f ? acceleration : deceleration;
        float newSpeed = Mathf.MoveTowards(currentSpeed, desiredSpeed, speedRate * Time.fixedDeltaTime);

        Vector3 newHorizontal = desiredMoveDir * newSpeed;
        rb.linearVelocity = new Vector3(newHorizontal.x, currentVelocity.y, newHorizontal.z);
    }

    void ApplyExternalForce()
    {
        if (rb == null) return;
        if (externalForce.sqrMagnitude <= 0.001f) return;

        Vector3 velocity = rb.linearVelocity;

        velocity.x += externalForce.x;
        velocity.z += externalForce.z;

        rb.linearVelocity = velocity;

        externalForce = Vector3.Lerp(
            externalForce,
            Vector3.zero,
            externalForceDamping * Time.fixedDeltaTime
        );
    }

    void HandleJump()
    {
        if (rb == null || animator == null) return;

        if (jumpPressed && isGrounded)
        {
            isJumping = true;

            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

            animator.ResetTrigger("Jump");
            animator.SetTrigger("Jump");
        }
    }

    void HandleLanding()
    {
        if (!wasGrounded && isGrounded && isJumping)
            isJumping = false;

        wasGrounded = isGrounded;
    }
    void HandleFootstepAudio()
    {
        if (footstepSfx == null)
            return;

        if (GameAudioManager.Instance == null)
            return;

        if (!isGrounded || movementLocked || IsSwordActionLocked())
        {
            footstepTimer = 0f;
            return;
        }

        if (moveInput.magnitude <= 0.1f)
        {
            footstepTimer = 0f;
            return;
        }

        bool lockedOn = IsLockedOn();
        bool canSprintDirection = !lockedOn || moveInput.y > 0f;
        bool isSprint = sprintHeld && moveInput.magnitude > 0f && canSprintDirection;

        float interval = isSprint ? sprintFootstepInterval : walkFootstepInterval;

        footstepTimer += Time.deltaTime;

        if (footstepTimer >= interval)
        {
            footstepTimer = 0f;
            GameAudioManager.Instance.PlaySfxAt(
                footstepSfx,
                transform.position,
                footstepVolumeMultiplier
            );
        }
    }

    void CheckGround()
    {
        Vector3 origin;
        float rayDistance;

        if (capsuleCollider != null)
        {
            origin = transform.TransformPoint(capsuleCollider.center);
            rayDistance = capsuleCollider.height * 0.5f + groundCheckExtraDistance;
        }
        else
        {
            origin = transform.position + Vector3.up * 0.1f;
            rayDistance = 1.2f;
        }

        isGrounded = Physics.Raycast(
            origin,
            Vector3.down,
            out RaycastHit hit,
            rayDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );
    }

    void OnDrawGizmos()
    {
        CapsuleCollider col = capsuleCollider != null
            ? capsuleCollider
            : GetComponent<CapsuleCollider>();

        Vector3 origin;
        float rayDistance;

        if (col != null)
        {
            origin = transform.TransformPoint(col.center);
            rayDistance = col.height * 0.5f + groundCheckExtraDistance;
        }
        else
        {
            origin = transform.position + Vector3.up * 0.1f;
            rayDistance = 1.2f;
        }

        Gizmos.color = Color.green;
        Gizmos.DrawLine(origin, origin + Vector3.down * rayDistance);
    }
}