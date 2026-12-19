using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles player combat — supports Sword (melee) and Bow (ranged arrows) via WeaponSystem,
/// with input buffering, hit-stop, knockback, and Power-Up bonus damage.
/// </summary>
public class PlayerCombat : MonoBehaviour
{
    [Header("Attack Settings")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackRange = 0.75f;
    [SerializeField] private int attackDamage = 1;
    [Tooltip("Minimum time in seconds between attacks")]
    [SerializeField] private float attackCooldown = 0.35f;
    [SerializeField] private LayerMask enemyLayers;

    [Header("Input Buffering")]
    [SerializeField] private float inputBufferTime = 0.15f;

    [Header("Knockback Dealt to Enemy")]
    [SerializeField] private float knockbackForce = 6f;

    [Header("Game Feel & Impact")]
    [SerializeField] private float hitStopDuration = 0.05f;

    private InputAction attackAction;
    private bool canAttack = true;
    private float lastAttackInputTime = -999f;
    private PlayerAnimator playerAnimator;
    private PlayerController playerController;
    private WeaponSystem weaponSystem;

    public bool CanAttack => canAttack;

    private void Awake()
    {
        attackAction = new InputAction("Attack", InputActionType.Button);
        attackAction.AddBinding("<Mouse>/leftButton");
        attackAction.AddBinding("<Keyboard>/j");

        playerAnimator = GetComponent<PlayerAnimator>();
        playerController = GetComponent<PlayerController>();
        weaponSystem = GetComponent<WeaponSystem>();
        if (weaponSystem == null) weaponSystem = gameObject.AddComponent<WeaponSystem>();
    }

    private void OnEnable() => attackAction?.Enable();
    private void OnDisable() => attackAction?.Disable();

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        if (attackAction.WasPressedThisFrame())
        {
            lastAttackInputTime = Time.time;
        }

        bool hasBufferedInput = (Time.time - lastAttackInputTime) <= inputBufferTime;
        bool isStunned = playerController != null && playerController.IsHurtStunned;

        if (hasBufferedInput && canAttack && !isStunned)
        {
            lastAttackInputTime = -999f;
            Attack();
        }
    }

    private void Attack()
    {
        canAttack = false;

        if (playerAnimator != null)
            playerAnimator.TriggerAttack();

        bool usingBow = weaponSystem != null && weaponSystem.CurrentWeapon == WeaponSystem.WeaponType.Bow && weaponSystem.IsBowUnlocked;
        bool usingGreatsword = weaponSystem != null && weaponSystem.CurrentWeapon == WeaponSystem.WeaponType.Greatsword && weaponSystem.IsGreatswordUnlocked;

        if (usingBow)
        {
            if (weaponSystem.TryConsumeArrow())
            {
                PerformBowAttack();
                StartCoroutine(AttackCooldownCoroutine(weaponSystem.BowCooldown));
            }
            else
            {
                canAttack = true;
            }
        }
        else if (usingGreatsword)
        {
            PerformMeleeAttack(
                weaponSystem.GreatswordRange,
                weaponSystem.GreatswordDamage,
                weaponSystem.GreatswordKnockback,
                new Color(1f, 0.72f, 0.25f),
                0.08f
            );
            StartCoroutine(AttackCooldownCoroutine(weaponSystem.GreatswordCooldown));
        }
        else
        {
            float range = weaponSystem != null ? Mathf.Max(attackRange, weaponSystem.SwordRange) : attackRange;
            int dmg = weaponSystem != null ? weaponSystem.SwordDamage : attackDamage;
            float kb = weaponSystem != null ? weaponSystem.SwordKnockback : knockbackForce;
            PerformMeleeAttack(range, dmg, kb, new Color(0.95f, 0.95f, 1f), hitStopDuration);
            float cd = weaponSystem != null ? weaponSystem.SwordCooldown : attackCooldown;
            StartCoroutine(AttackCooldownCoroutine(cd));
        }
    }

    private void PerformMeleeAttack(float range, int dmg, float kbForce, Color sparkColor, float freezeDur)
    {
        bool isHeavy = range > 1.2f;
        float boxWidth = isHeavy ? (range * 1.45f) : (range * 1.4f);
        float boxHeight = isHeavy ? 1.65f : 1.4f;

        // Center hitbox slightly in front of player while still covering enemies hugging the player's chest!
        Vector3 facing = transform.right.x >= 0f ? Vector3.right : Vector3.left;
        Vector3 attackPos = transform.position + facing * (boxWidth * 0.42f);

        // Visible slash indicator arc matching actual hitbox reach
        SpawnSlashVisual(attackPos, boxWidth, boxHeight, sparkColor, isHeavy ? 0.16f : 0.11f);
        HitEffect.SpawnBurst(attackPos + facing * (boxWidth * 0.25f), sparkColor, isHeavy ? 7 : 4, isHeavy ? 3.8f : 2.2f, isHeavy ? 0.2f : 0.13f, isHeavy ? 0.16f : 0.11f);

        // Check ALL colliders in swing box (immune to LayerMask mismatches)
        Collider2D[] hitEnemies = Physics2D.OverlapBoxAll(attackPos, new Vector2(boxWidth, boxHeight), 0f);

        int hitCount = 0;
        var damagedSet = new System.Collections.Generic.HashSet<Health>();

        foreach (Collider2D enemy in hitEnemies)
        {
            if (enemy.gameObject == gameObject || enemy.transform.IsChildOf(transform)) continue;

            Health enemyHealth = enemy.GetComponent<Health>();
            if (enemyHealth == null) enemyHealth = enemy.GetComponentInParent<Health>();
            if (enemyHealth == null || !enemyHealth.IsAlive || damagedSet.Contains(enemyHealth)) continue;
            if (enemyHealth.GetComponent<Player>() != null) continue;

            damagedSet.Add(enemyHealth);
            enemyHealth.TakeDamage(dmg);
            hitCount++;

            HitEffect.SpawnBurst(enemy.transform.position, new Color(1f, 0.65f, 0.2f), isHeavy ? 10 : 7, 4.8f, 0.25f);

            Rigidbody2D enemyRb = enemyHealth.GetComponent<Rigidbody2D>();
            if (enemyRb != null && enemyRb.bodyType == RigidbodyType2D.Dynamic)
            {
                float dirX = Mathf.Sign(enemyHealth.transform.position.x - transform.position.x);
                if (Mathf.Abs(enemyHealth.transform.position.x - transform.position.x) < 0.05f)
                    dirX = transform.right.x;

                Vector2 knockbackDir = new Vector2(dirX, 0.35f).normalized;
                enemyRb.linearVelocity = Vector2.zero;
                enemyRb.AddForce(knockbackDir * kbForce, ForceMode2D.Impulse);
            }
        }

        if (hitCount > 0 && freezeDur > 0f)
        {
            HitStop.Freeze(freezeDur);
            CameraShake.Shake(isHeavy ? 0.16f : 0.08f, isHeavy ? 0.14f : 0.08f);
        }
    }

    private static Sprite cachedSlashSprite;

    private void SpawnSlashVisual(Vector3 center, float width, float height, Color col, float duration)
    {
        if (cachedSlashSprite == null)
        {
            int w = 20, h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float ny = (y / (float)(h - 1)) * 2f - 1f;
                    float distOuter = Mathf.Sqrt(nx * nx + ny * ny);
                    float distInner = Mathf.Sqrt((nx + 0.35f) * (nx + 0.35f) + ny * ny);
                    bool inside = nx > -0.15f && distOuter <= 0.96f && distInner >= 0.72f;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            tex.Apply();
            cachedSlashSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Mathf.Max(w, h));
        }

        GameObject slash = new GameObject("SlashVisual");
        slash.transform.position = center;
        slash.transform.localScale = new Vector3(width * 0.95f, height * 0.85f, 1f);
        if (transform.right.x < 0f) slash.transform.rotation = Quaternion.Euler(0, 180, 0);

        SpriteRenderer sr = slash.AddComponent<SpriteRenderer>();
        sr.sprite = cachedSlashSprite;
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = 22;
        sr.color = new Color(col.r, col.g, col.b, 0.85f);

        Destroy(slash, duration);
    }

    private void PerformBowAttack()
    {
        Vector2 dir = transform.right.x >= 0 ? Vector2.right : Vector2.left;
        Vector3 spawnPos = attackPoint != null
            ? attackPoint.position
            : transform.position + (Vector3)(dir * 0.65f);

        weaponSystem.SpawnArrow(spawnPos, dir);
    }

    private IEnumerator AttackCooldownCoroutine(float duration)
    {
        yield return new WaitForSeconds(duration);
        canAttack = true;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 gizmoPos = attackPoint != null ? attackPoint.position : (transform.position + transform.right * (attackRange * 0.65f));
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(gizmoPos, attackRange);
    }
}
