using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6.5f;
    [SerializeField] private float jumpForce = 18f;
    [SerializeField] private float groundCheckDistance = 0.15f;

    [Header("Jump Feel (Coyote Time & Jump Buffer)")]
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("Hurt & Knockback")]
    [Tooltip("Force with which the player is pushed back when taking damage")]
    [SerializeField] private float hurtKnockbackForce = 7f;
    [Tooltip("Duration in seconds that movement input is locked while being knocked back")]
    [SerializeField] private float hurtStunDuration = 0.25f;

    public Transform groundCheck;

    private Rigidbody2D rb;
    private Health health;
    private PlayerControls playerControls;
    public PlayerControls Controls => playerControls;

    // Additional keyboard bindings (Space + Arrow keys) so controls feel natural out of the box
    private InputAction extraMoveAction;
    private InputAction extraJumpAction;

    private float movement;
    private bool isGrounded = false;
    private bool isHurtStunned = false;
    private float coyoteTimer = 0f;
    private float jumpBufferTimer = 0f;

    public bool IsHurtStunned => isHurtStunned;
    public bool IsGrounded => isGrounded;

    private void Awake()
    {
        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();

        extraMoveAction = new InputAction("ExtraMove", InputActionType.Value);
        extraMoveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/rightArrow");

        extraJumpAction = new InputAction("ExtraJump", InputActionType.Button);
        extraJumpAction.AddBinding("<Keyboard>/space");
        extraJumpAction.AddBinding("<Keyboard>/upArrow");
    }

    private void Start()
    {
        if (health != null)
        {
            health.OnDamaged.AddListener(OnTakeDamage);
        }
    }

    private void OnTakeDamage()
    {
        // Animation handled by PlayerAnimator
    }

    private void OnEnable()
    {
        playerControls?.Enable();
        extraMoveAction?.Enable();
        extraJumpAction?.Enable();
    }

    private void OnDisable()
    {
        playerControls?.Disable();
        extraMoveAction?.Disable();
        extraJumpAction?.Disable();
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
        HandlePlayerInput();
    }

    private void HandlePlayerInput()
    {
        if (isHurtStunned)
        {
            movement = 0f;
            return;
        }

        float moveA = playerControls.Movement.Move.ReadValue<float>();
        float moveB = extraMoveAction.ReadValue<float>();
        movement = Mathf.Abs(moveA) > 0.01f ? moveA : moveB;

        if (playerControls.Movement.Jump.WasPressedThisFrame() || extraJumpAction.WasPressedThisFrame())
        {
            jumpBufferTimer = jumpBufferTime;
        }
        else
        {
            jumpBufferTimer -= Time.deltaTime;
        }

        if (isGrounded)
            coyoteTimer = coyoteTime;
        else
            coyoteTimer -= Time.deltaTime;
    }

    private void FixedUpdate()
    {
        CheckGrounded();
        HandleHorizontalMovement();
        HandleVerticalMovement();
    }

    private void CheckGrounded()
    {
        Vector2 origin = groundCheck != null
            ? (Vector2)groundCheck.position
            : (Vector2)transform.position + Vector2.down * 0.6f;

        float dist = Mathf.Max(groundCheckDistance, 0.18f);
        Vector2 boxSize = new Vector2(0.58f, 0.12f);
        Vector2 checkCenter = origin + Vector2.down * (dist * 0.35f);

        // Use OverlapBoxAll so the check can NEVER be blocked by the Player's own collider or triggers!
        Collider2D[] hits = Physics2D.OverlapBoxAll(checkCenter, new Vector2(boxSize.x, boxSize.y + dist * 0.5f), 0f);
        isGrounded = false;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D c = hits[i];
            if (c == null || c.isTrigger) continue;
            if (c.gameObject == gameObject || c.transform.IsChildOf(transform)) continue;
            isGrounded = true;
            break;
        }
    }

    private void HandleHorizontalMovement()
    {
        if (isHurtStunned) return;

        rb.linearVelocity = new Vector2(movement * moveSpeed, rb.linearVelocity.y);

        if (movement < -0.01f) transform.rotation = Quaternion.Euler(0, 180, 0);
        else if (movement > 0.01f) transform.rotation = Quaternion.Euler(0, 0, 0);
    }

    private void HandleVerticalMovement()
    {
        if (isHurtStunned) return;

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            Jump();
        }
    }

    private void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        isGrounded = false;
    }

    public void ApplyKnockback(Vector2 damageSourcePosition, float customForce = -1f)
    {
        float force = customForce > 0 ? customForce : hurtKnockbackForce;

        float dirX = Mathf.Sign(transform.position.x - damageSourcePosition.x);
        if (Mathf.Abs(transform.position.x - damageSourcePosition.x) < 0.05f)
            dirX = -transform.right.x;

        Vector2 knockbackDir = new Vector2(dirX, 0.45f).normalized;

        CameraShake.Shake(0.22f, 0.2f);
        HitEffect.SpawnBurst(transform.position, new Color(1f, 0.3f, 0.2f), 5, 3.5f);

        StopCoroutine(nameof(HurtStunCoroutine));
        StartCoroutine(HurtStunCoroutine(knockbackDir, force));
    }

    private IEnumerator HurtStunCoroutine(Vector2 direction, float force)
    {
        isHurtStunned = true;

        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y * 0.2f);
        rb.AddForce(direction * force, ForceMode2D.Impulse);

        yield return new WaitForSeconds(hurtStunDuration);

        isHurtStunned = false;
    }
}
