using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerDodge : MonoBehaviour
{
    [Header("Dodge Base")]
    public float dodgeSpeed = 12f;
    public float dodgeDuration = 0.5f;
    public float dodgeCooldown = 0.05f;

    [Header("Directional Multipliers")]
    public float forwardDodgeMultiplier = 1.15f;
    public float backwardDodgeMultiplier = 1.0f;
    public float sideDodgeMultiplier = 0.82f;
    public float diagonalDodgeMultiplier = 0.92f;

    [Header("Invincible Frame")]
    public float invincibleStartTime = 0.0f;
    public float invincibleEndTime = 0.45f;

    public Rigidbody rb;
    public Animator animator;
    public Transform cameraTransform;
    public PlayerMove playerMove;

    private bool isDodging;
    private bool canDodge = true;
    private bool isInvincible;

    private Vector2 dodgeInput;
    private Vector3 dodgeDirection;

    public bool IsDodging => isDodging;
    public bool IsInvincible => isInvincible;

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.leftCtrlKey.wasPressedThisFrame)
        {
            if (canDodge && !isDodging)
            {
                StartDodge();
            }
        }
    }

    void StartDodge()
    {
        ReadDodgeInput();
        StartCoroutine(DodgeRoutine());
    }

    void ReadDodgeInput()
    {
        Vector2 input = Vector2.zero;

        if (Keyboard.current.wKey.isPressed) input.y += 1f;
        if (Keyboard.current.sKey.isPressed) input.y -= 1f;
        if (Keyboard.current.aKey.isPressed) input.x -= 1f;
        if (Keyboard.current.dKey.isPressed) input.x += 1f;

        input = input.normalized;

        if (input == Vector2.zero)
        {
            input = new Vector2(0f, 1f);
        }

        dodgeInput = input;

        Transform directionSource = cameraTransform != null ? cameraTransform : transform;

        Vector3 camForward = directionSource.forward;
        Vector3 camRight = directionSource.right;

        camForward.y = 0f;
        camRight.y = 0f;

        camForward.Normalize();
        camRight.Normalize();

        dodgeDirection = (camForward * dodgeInput.y + camRight * dodgeInput.x).normalized;
    }

    float GetDirectionalMultiplier()
    {
        bool hasX = Mathf.Abs(dodgeInput.x) > 0.1f;
        bool hasY = Mathf.Abs(dodgeInput.y) > 0.1f;

        if (hasX && hasY) return diagonalDodgeMultiplier;
        if (hasX && !hasY) return sideDodgeMultiplier;
        if (!hasX && dodgeInput.y > 0f) return forwardDodgeMultiplier;
        if (!hasX && dodgeInput.y < 0f) return backwardDodgeMultiplier;

        return 1f;
    }

    IEnumerator DodgeRoutine()
    {
        isDodging = true;
        canDodge = false;
        isInvincible = false;

        if (playerMove != null)
        {
            playerMove.movementLocked = true;
        }

        if (animator != null)
        {
            animator.SetBool("isDodging", true);
            animator.SetFloat("dodgeX", dodgeInput.x);
            animator.SetFloat("dodgeY", dodgeInput.y);
            animator.ResetTrigger("Dodge");
            animator.SetTrigger("Dodge");
        }

        float elapsed = 0f;
        float directionalMultiplier = GetDirectionalMultiplier();
        float currentDodgeSpeed = dodgeSpeed * directionalMultiplier;

        while (elapsed < dodgeDuration)
        {
            isInvincible = elapsed >= invincibleStartTime && elapsed <= invincibleEndTime;

            if (rb != null)
            {
                Vector3 velocity = rb.linearVelocity;
                velocity.x = dodgeDirection.x * currentDodgeSpeed;
                velocity.z = dodgeDirection.z * currentDodgeSpeed;
                rb.linearVelocity = velocity;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        isInvincible = false;

        if (rb != null)
        {
            Vector3 endVelocity = rb.linearVelocity;
            endVelocity.x = 0f;
            endVelocity.z = 0f;
            rb.linearVelocity = endVelocity;
        }

        if (playerMove != null)
        {
            playerMove.movementLocked = false;
        }

        if (animator != null)
        {
            animator.SetBool("isDodging", false);
        }

        isDodging = false;

        yield return new WaitForSeconds(dodgeCooldown);

        canDodge = true;
    }
}