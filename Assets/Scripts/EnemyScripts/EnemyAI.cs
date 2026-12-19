using System.Collections;
using UnityEngine;

/// <summary>
/// Ground enemy AI with state machine: Idle -> Patrol -> Chase -> Attack -> Hurt -> Dead.
/// Supports 3 distinct ground archetypes: Melee, Charger (dash lunge), and Ranged (throws projectiles).
/// Registers with EnemyTracker so LevelEnd doors open when all enemies are defeated.
/// </summary>
public class EnemyAI : MonoBehaviour
{
    public enum EnemyState { Idle, Patrol, Chase, Attack, Hurt, Dead }
    public enum EnemyArchetype { Melee, Charger, Ranged }

    [Header("Archetype")]
    [SerializeField] private EnemyArchetype archetype = EnemyArchetype.Melee;
    [SerializeField] private Sprite projectileSprite;
    [SerializeField] private Color projectileColor = new Color(1f, 0.45f, 0.1f);
    [SerializeField] private float projectileSpeed = 8f;
    [SerializeField] private float projectileGravity = 0.6f;

    [Header("General")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private int contactDamage = 1;

    [Header("Patrol")]
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float waitTimeAtPoint = 1f;
    [SerializeField] private bool autoPatrolIfNoPoints = true;
    [SerializeField] private float autoPatrolDistance = 3f;

    [Header("Detection")]
    [SerializeField] private float detectionRange = 7f;
    [SerializeField] private float attackRange = 1.4f;
    [SerializeField] private float losePlayerRange = 10f;
    [SerializeField] private LayerMask playerLayer;

    [Header("Attack")]
    [SerializeField] private float attackCooldown = 1.15f;
    [SerializeField] private float attackWindup = 0.32f;
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackHitRange = 0.65f;
    [SerializeField] private float playerKnockbackForce = 5.5f;

    [Header("Hurt & Stun")]
    [SerializeField] private float hitStunDuration = 0.35f;
    [SerializeField] private float postStunAttackDelay = 0.25f;

    private EnemyState currentState = EnemyState.Idle;
    private Rigidbody2D rb;
    private Health health;
    private EnemyAnimator enemyAnimator;

    private Transform player;
    private int currentPatrolIndex = 0;
    private bool isWaiting = false;
    private bool canAttack = true;
    private bool isStunned = false;
    private bool isWindingUp = false;
    private SpriteRenderer spriteRenderer;
    private Color baseColor = Color.white;

    private Vector2 spawnPosition;
    private int autoPatrolDirection = 1;
    private string enemyId = "";

    public EnemyState CurrentState => currentState;
    public EnemyArchetype Archetype => archetype;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        health = GetComponent<Health>();
        enemyAnimator = GetComponent<EnemyAnimator>();
        if (enemyAnimator == null)
            enemyAnimator = gameObject.AddComponent<EnemyAnimator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) baseColor = spriteRenderer.color;
        spawnPosition = transform.position;
    }

    private void Start()
    {
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        enemyId = $"{scene}_{gameObject.name}_{Mathf.RoundToInt(spawnPosition.x * 2f)}_{Mathf.RoundToInt(spawnPosition.y * 2f)}";

        // Do not respawn enemies that were already defeated before the active checkpoint!
        if (GameManager.Instance != null && GameManager.Instance.IsEnemyDefeated(enemyId))
        {
            Destroy(gameObject);
            return;
        }

        if (health != null)
        {
            health.OnDamaged.AddListener(OnHurt);
            health.OnDied.AddListener(OnDeath);
        }

        EnemyTracker.Register(gameObject);

        Player playerObj = FindAnyObjectByType<Player>();
        if (playerObj != null)
            player = playerObj.transform;

        bool hasPatrol = (patrolPoints != null && patrolPoints.Length > 0) || autoPatrolIfNoPoints;
        currentState = hasPatrol ? EnemyState.Patrol : EnemyState.Idle;
    }

    private void OnDestroy()
    {
        EnemyTracker.Unregister(gameObject);
    }

    public void Configure(EnemyArchetype type, float speed, int damage, float detectRange, float atkRange, float patrolDist = 3f, Sprite projSprite = null, Color? projColor = null)
    {
        archetype = type;
        moveSpeed = speed;
        contactDamage = damage;
        detectionRange = detectRange;
        // Keep melee attack ranges tight to match visible sprites (no phantom hits!)
        attackRange = type == EnemyArchetype.Ranged
            ? atkRange
            : (type == EnemyArchetype.Charger ? Mathf.Min(atkRange, 1.65f) : Mathf.Min(atkRange, 1.25f));
        losePlayerRange = Mathf.Max(detectRange + 3f, 9f);
        autoPatrolDistance = patrolDist;
        if (projSprite != null) projectileSprite = projSprite;
        if (projColor.HasValue) projectileColor = projColor.Value;
    }

    private void Update()
    {
        if (currentState == EnemyState.Dead) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        // Safety net: if knocked far below the map (outside KillZone), die cleanly so LevelEnd never soft-locks
        if (transform.position.y < -25f)
        {
            if (health != null && health.IsAlive) health.KillInstant();
            else OnDeath();
            return;
        }

        if (currentState == EnemyState.Hurt)
        {
            UpdateAnimator();
            return;
        }

        if (player == null)
        {
            Player playerObj = FindAnyObjectByType<Player>();
            if (playerObj != null) player = playerObj.transform;
        }

        switch (currentState)
        {
            case EnemyState.Idle: HandleIdle(); break;
            case EnemyState.Patrol: HandlePatrol(); break;
            case EnemyState.Chase: HandleChase(); break;
            case EnemyState.Attack: HandleAttack(); break;
        }

        UpdateAnimator();
    }

    private void HandleIdle()
    {
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        if (IsPlayerDetected()) currentState = EnemyState.Chase;
    }

    private void HandlePatrol()
    {
        if (IsPlayerDetected())
        {
            currentState = EnemyState.Chase;
            isWaiting = false;
            return;
        }

        if (isWaiting) return;

        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            Transform target = patrolPoints[currentPatrolIndex];
            if (target == null) return;

            Vector2 direction = (target.position - transform.position).normalized;
            FaceDirection(direction.x);
            rb.linearVelocity = new Vector2(direction.x * moveSpeed, rb.linearVelocity.y);

            if (Vector2.Distance(transform.position, target.position) < 0.3f)
                StartCoroutine(WaitAtPatrolPoint());
        }
        else if (autoPatrolIfNoPoints)
        {
            float targetX = spawnPosition.x + (autoPatrolDirection * autoPatrolDistance);
            float diffX = targetX - transform.position.x;

            if (Mathf.Abs(diffX) < 0.2f)
            {
                StartCoroutine(WaitAndFlipAutoPatrol());
            }
            else
            {
                float moveDir = Mathf.Sign(diffX);
                FaceDirection(moveDir);
                rb.linearVelocity = new Vector2(moveDir * moveSpeed, rb.linearVelocity.y);
            }
        }
    }

    private void HandleChase()
    {
        if (player == null)
        {
            ReturnToPassiveState();
            return;
        }

        float distToPlayer = Vector2.Distance(transform.position, player.position);
        if (distToPlayer > losePlayerRange)
        {
            ReturnToPassiveState();
            return;
        }

        if (distToPlayer <= attackRange)
        {
            currentState = EnemyState.Attack;
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        Vector2 direction = (player.position - transform.position).normalized;
        FaceDirection(direction.x);
        float chaseMult = archetype == EnemyArchetype.Charger ? 1.55f : 1.1f;
        rb.linearVelocity = new Vector2(Mathf.Sign(direction.x) * moveSpeed * chaseMult, rb.linearVelocity.y);
    }

    private void HandleAttack()
    {
        if (player == null)
        {
            ReturnToPassiveState();
            return;
        }

        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);

        float distToPlayer = Vector2.Distance(transform.position, player.position);
        FaceDirection((player.position - transform.position).normalized.x);

        if (distToPlayer > attackRange * 1.35f)
        {
            currentState = EnemyState.Chase;
            return;
        }

        if (canAttack && !isWindingUp)
        {
            StartCoroutine(WindupAndAttackCoroutine());
        }
    }

    private IEnumerator WindupAndAttackCoroutine()
    {
        canAttack = false;
        isWindingUp = true;

        // Fair readable telegraph before dealing damage (interruptible if player hits first!)
        if (archetype != EnemyArchetype.Ranged && attackWindup > 0f)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.92f, 0.45f);
            yield return new WaitForSeconds(attackWindup);
            if (spriteRenderer != null) spriteRenderer.color = baseColor;
        }

        isWindingUp = false;

        // Abort if player stunned or killed the enemy during wind-up!
        if (currentState == EnemyState.Dead || currentState == EnemyState.Hurt || isStunned)
        {
            StartCoroutine(AttackCooldownCoroutine());
            yield break;
        }

        PerformAttack();
    }

    private void PerformAttack()
    {
        if (enemyAnimator != null) enemyAnimator.TriggerAttack();

        if (archetype == EnemyArchetype.Ranged)
        {
            float dirX = player != null ? Mathf.Sign(player.position.x - transform.position.x) : transform.right.x;
            Vector3 spawnPos = transform.position + new Vector3(dirX * 0.55f, 0.25f, 0f);
            Vector2 vel = new Vector2(dirX * projectileSpeed, projectileGravity > 0.05f ? 3.2f : 0f);
            EnemyProjectile.Spawn(spawnPos, vel, contactDamage, projectileColor, projectileSprite, projectileGravity);
            StartCoroutine(AttackCooldownCoroutine());
            return;
        }

        // Melee or Charger lunge
        float lungeSpeed = archetype == EnemyArchetype.Charger ? moveSpeed * 2.2f : moveSpeed * 0.75f;
        rb.linearVelocity = new Vector2(transform.right.x * lungeSpeed, archetype == EnemyArchetype.Charger ? 2.2f : rb.linearVelocity.y);

        Vector3 hitPosition = attackPoint != null
            ? attackPoint.position
            : (transform.position + transform.right * (attackRange * 0.58f));
        float hitRadius = attackPoint != null ? attackHitRange : Mathf.Min(0.8f, attackRange * 0.62f);

        LayerMask mask = playerLayer.value != 0 ? playerLayer : (LayerMask)(~0);
        Collider2D[] hitColliders = Physics2D.OverlapCircleAll(hitPosition, hitRadius, mask);

        foreach (Collider2D hitCol in hitColliders)
        {
            Player playerComp = hitCol.GetComponent<Player>();
            if (playerComp == null) playerComp = hitCol.GetComponentInParent<Player>();
            if (playerComp == null) continue;

            Health playerHealth = playerComp.GetComponent<Health>();
            if (playerHealth != null && !playerHealth.IsInvincible)
            {
                playerHealth.TakeDamage(contactDamage);
                ApplyKnockback(hitCol);
            }
        }

        StartCoroutine(AttackCooldownCoroutine());
    }

    private void ApplyKnockback(Collider2D target)
    {
        PlayerController playerCtrl = target.GetComponent<PlayerController>();
        if (playerCtrl == null) playerCtrl = target.GetComponentInParent<PlayerController>();
        if (playerCtrl != null)
        {
            playerCtrl.ApplyKnockback(transform.position, playerKnockbackForce);
        }
    }

    private void OnHurt()
    {
        if (currentState == EnemyState.Dead) return;
        isWindingUp = false;
        if (spriteRenderer != null) spriteRenderer.color = baseColor;
        StopCoroutine(nameof(WindupAndAttackCoroutine));
        StopCoroutine(nameof(HitStunCoroutine));
        StartCoroutine(HitStunCoroutine());
    }

    private IEnumerator HitStunCoroutine()
    {
        currentState = EnemyState.Hurt;
        isStunned = true;
        canAttack = false;

        if (enemyAnimator != null) enemyAnimator.TriggerHurt();

        yield return new WaitForSeconds(hitStunDuration);

        isStunned = false;
        if (enemyAnimator != null) enemyAnimator.ClearHurt();

        yield return new WaitForSeconds(postStunAttackDelay);
        canAttack = true;

        if (currentState != EnemyState.Dead)
            currentState = EnemyState.Chase;
    }

    private void OnDeath()
    {
        currentState = EnemyState.Dead;
        EnemyTracker.Unregister(gameObject);
        GameManager.Instance?.MarkEnemyDefeated(enemyId);

        int xpReward = archetype == EnemyArchetype.Ranged ? 40 : (archetype == EnemyArchetype.Charger ? 35 : 28);
        GameManager.Instance?.AddXP(xpReward);

        rb.linearVelocity = Vector2.zero;
        if (enemyAnimator != null) enemyAnimator.TriggerDeath();
        HitEffect.SpawnBurst(transform.position, new Color(1f, 0.55f, 0.2f), 10, 4.5f, 0.4f);

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        rb.bodyType = RigidbodyType2D.Static;

        Destroy(gameObject, 0.9f);
    }

    private void OnCollisionEnter2D(Collision2D collision) => HandleContactDamage(collision);
    private void OnCollisionStay2D(Collision2D collision) => HandleContactDamage(collision);

    private void HandleContactDamage(Collision2D collision)
    {
        if (currentState == EnemyState.Dead || isStunned) return;

        Player playerComp = collision.gameObject.GetComponent<Player>();
        if (playerComp == null) playerComp = collision.gameObject.GetComponentInParent<Player>();
        if (playerComp == null) return;

        Health playerHealth = playerComp.GetComponent<Health>();
        if (playerHealth != null && !playerHealth.IsInvincible)
        {
            playerHealth.TakeDamage(contactDamage);
            ApplyKnockback(collision.collider);
        }
    }

    private bool IsPlayerDetected() => player != null && Vector2.Distance(transform.position, player.position) <= detectionRange;

    private void ReturnToPassiveState()
    {
        bool hasPatrol = (patrolPoints != null && patrolPoints.Length > 0) || autoPatrolIfNoPoints;
        currentState = hasPatrol ? EnemyState.Patrol : EnemyState.Idle;
    }

    private void FaceDirection(float dirX)
    {
        if (dirX < -0.01f) transform.rotation = Quaternion.Euler(0, 180, 0);
        else if (dirX > 0.01f) transform.rotation = Quaternion.Euler(0, 0, 0);
    }

    private void UpdateAnimator()
    {
        if (enemyAnimator != null) enemyAnimator.UpdateMovement();
    }

    private IEnumerator WaitAtPatrolPoint()
    {
        isWaiting = true;
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        yield return new WaitForSeconds(waitTimeAtPoint);
        currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
        isWaiting = false;
    }

    private IEnumerator WaitAndFlipAutoPatrol()
    {
        isWaiting = true;
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        yield return new WaitForSeconds(waitTimeAtPoint);
        autoPatrolDirection *= -1;
        isWaiting = false;
    }

    private IEnumerator AttackCooldownCoroutine()
    {
        yield return new WaitForSeconds(attackCooldown);
        canAttack = true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
