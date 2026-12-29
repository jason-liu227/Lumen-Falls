using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField, Min(0f)] private float jumpSpeed = 6.5f;

    private const float GroundAnimationGraceDuration = 0.075f;
    private static readonly int AirPhase = Animator.StringToHash("AirPhase");
    private readonly ContactPoint2D[] floorContacts = new ContactPoint2D[8];
    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Animator animator;

    private float horizontalInput;
    private float groundAnimationTimeRemaining;
    private bool jumpRequested;
    private PlayerHealth health;
    private PlayerWeaponAttack weaponAttack;

    [Header("Weapon")]
    [SerializeField] private SpriteRenderer swordRenderer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        health = GetComponent<PlayerHealth>();
        weaponAttack = GetComponent<PlayerWeaponAttack>();

        // Hide the sword when the game starts
        if (swordRenderer != null)
        {
            swordRenderer.enabled = false;
        }

    }

    private void Update()
    {
        horizontalInput = 0f;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (weaponAttack != null && weaponAttack.IsCharging)
        {
            jumpRequested = false;
            animator.SetFloat("Speed", 0f);
            if (keyboard.hKey.wasPressedThisFrame) health?.TakeDamage(20);
            return;
        }

        if (keyboard.spaceKey.wasPressedThisFrame)
            jumpRequested = true;

        // Move left
        if (keyboard.aKey.isPressed ||
            keyboard.leftArrowKey.isPressed)
        {
            horizontalInput = -1f;
        }

        // Move right
        if (keyboard.dKey.isPressed ||
            keyboard.rightArrowKey.isPressed)
        {
            horizontalInput = 1f;
        }

        // Flip sprite based on movement direction
        if (spriteRenderer != null)
        {
            if (horizontalInput > 0)
                spriteRenderer.flipX = false;
            else if (horizontalInput < 0)
                spriteRenderer.flipX = true;
        }

        // Idle and Walk animations
        animator.SetFloat(
            "Speed",
            Mathf.Abs(horizontalInput)
        );

        // Test damage with H
        if (keyboard.hKey.wasPressedThisFrame)
        {
            health?.TakeDamage(20);
        }
    }

    private void OnDisable()
    {
        horizontalInput = 0f;
        jumpRequested = false;
        groundAnimationTimeRemaining = 0f;
        if (animator != null)
            animator.SetInteger(AirPhase, 0);
        HideSword();
    }

    private void FixedUpdate()
    {
        if (weaponAttack != null && weaponAttack.IsCharging)
        {
            horizontalInput = 0f;
            jumpRequested = false;
        }
        float verticalSpeed = rb.linearVelocity.y;
        bool grounded = verticalSpeed <= 0.01f && HasGroundContact();
        if (jumpRequested && grounded && jumpSpeed > 0f)
        {
            verticalSpeed = jumpSpeed;
            grounded = false;
            groundAnimationTimeRemaining = 0f;
        }

        jumpRequested = false;
        rb.linearVelocity = new Vector2(horizontalInput * moveSpeed, verticalSpeed);

        // Tile boundaries can briefly interrupt contacts. Only smooth the animation state.
        groundAnimationTimeRemaining = grounded
            ? GroundAnimationGraceDuration
            : Mathf.Max(0f, groundAnimationTimeRemaining - Time.fixedDeltaTime);
        animator.SetInteger(AirPhase, groundAnimationTimeRemaining > 0f ? 0 : (verticalSpeed > 0f ? 1 : 2));
    }

    private bool HasGroundContact()
    {
        int count = bodyCollider.GetContacts(floorContacts);
        float centerY = bodyCollider.bounds.center.y;
        for (int i = 0; i < count; i++)
        {
            ContactPoint2D contact = floorContacts[i];
            Collider2D other = contact.collider == bodyCollider ? contact.otherCollider : contact.collider;
            if (other != null && contact.point.y < centerY && Mathf.Abs(contact.normal.y) > 0.5f)
            {
                Rigidbody2D support = other.attachedRigidbody;
                if (support == null || support.bodyType != RigidbodyType2D.Dynamic)
                    return true;
            }
        }

        return false;
    }

    public void ShowSword()
    {
        if (isActiveAndEnabled && swordRenderer != null)
        {
            swordRenderer.enabled = true;
        }
    }

    public void HideSword()
    {
        if (swordRenderer != null)
        {
            swordRenderer.enabled = false;
        }
    }

}
