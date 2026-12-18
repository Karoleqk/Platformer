using System.Collections;
using UnityEngine;

/// <summary>
/// Flying enemy AI (Bats, Frost Wisps, Fire Imps).
/// Ignores gravity, hovers smoothly in a sine wave, chases the player in 2D,
/// and either swoops or fires ranged projectiles. Registers with EnemyTracker.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
public class FlyingEnemyAI : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float flySpeed = 3.2f;
    [SerializeField] private float hoverAmplitude = 0.45f;
    [SerializeField] private float hoverFrequency = 2.6f;
    [SerializeField] private float patrolWidth = 3.5f;

    [Header("Combat")]
    [SerializeField] private int contactDamage = 1;
    [SerializeField] private float detectionRange = 9f;
    [SerializeField] private float attackRange = 5.5f;
    [SerializeField] private bool shootsProjectiles = false;
    [SerializeField] private float attackCooldown = 2.0f;
    [SerializeField] private float projectileSpeed = 7.5f;
    [SerializeField] private Color projectileColor = new Color(0.4f, 0.9f, 1f);
    [SerializeField] private Sprite projectileSprite;

    private Rigidbody2D rb;
    private Health health;
    private EnemyAnimator enemyAnimator;
    private Transform player;

    private Vector3 spawnPos;
    private bool isDead = false;
    private bool isStunned = false;
    private bool canAttack = true;
    private float patrolPhase = 0f;
    private string enemyId = "";

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        health = GetComponent<Health>();
        enemyAnimator = GetComponent<EnemyAnimator>();
        if (enemyAnimator == null) enemyAnimator = gameObject.AddComponent<EnemyAnimator>();

        spawnPos = transform.position;
    }

    private void Start()
    {
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        enemyId = $"{scene}_{gameObject.name}_{Mathf.RoundToInt(spawnPos.x * 2f)}_{Mathf.RoundToInt(spawnPos.y * 2f)}";

        // Do not respawn flying enemies defeated before the active checkpoint!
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

        Player p = FindAnyObjectByType<Player>();
        if (p != null) player = p.transform;
    }

    private void OnDestroy()
    {
        EnemyTracker.Unregister(gameObject);
    }

    public void Configure(float speed, int damage, bool ranged, Color projColor, Sprite projSprite = null, float detectRange = 9f)
    {
        flySpeed = speed;
        contactDamage = damage;
        shootsProjectiles = ranged;
        projectileColor = projColor;
        projectileSprite = projSprite;
        detectionRange = detectRange;
    }

    private void Update()
    {
        if (isDead || isStunned) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        if (player == null)
        {
            Player p = FindAnyObjectByType<Player>();
            if (p != null) player = p.transform;
        }

        float dist = player != null ? Vector2.Distance(transform.position, player.position) : 999f;

        if (player != null && dist <= detectionRange)
        {
            Vector2 toPlayer = player.position - transform.position;
            FaceDirection(toPlayer.x);

            if (shootsProjectiles)
            {
                // Maintain mid-air hovering distance while shooting
                float desiredDist = 4.2f;
                Vector2 targetVel = Vector2.zero;
                if (dist > desiredDist + 0.8f)
                    targetVel = toPlayer.normalized * flySpeed;
                else if (dist < desiredDist - 0.8f)
                    targetVel = -toPlayer.normalized * (flySpeed * 0.7f);

                targetVel.y += Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude * 2.2f;
                rb.linearVelocity = targetVel;

                if (dist <= attackRange && canAttack)
                {
                    ShootAtPlayer();
                }
            }
            else
            {
                // Swoop straight at player with sine flutter
                Vector2 dir = toPlayer.normalized;
                float flutter = Mathf.Sin(Time.time * hoverFrequency * 1.4f) * hoverAmplitude * 1.6f;
                rb.linearVelocity = new Vector2(dir.x * flySpeed, dir.y * flySpeed + flutter);
            }
        }
        else
        {
            // Gentle figure-8 / sine patrol around spawn point
            patrolPhase += Time.deltaTime * (flySpeed * 0.45f);
            float targetX = spawnPos.x + Mathf.Sin(patrolPhase) * patrolWidth;
            float targetY = spawnPos.y + Mathf.Sin(patrolPhase * 2f) * hoverAmplitude;
            Vector2 delta = new Vector2(targetX - transform.position.x, targetY - transform.position.y);
            FaceDirection(delta.x);
            rb.linearVelocity = delta * 2.5f;
        }

        if (enemyAnimator != null) enemyAnimator.UpdateMovement();
    }

    private void ShootAtPlayer()
    {
        canAttack = false;
        if (enemyAnimator != null) enemyAnimator.TriggerAttack();

        Vector2 dir = (player.position - transform.position).normalized;
        EnemyProjectile.Spawn(transform.position + (Vector3)(dir * 0.5f), dir * projectileSpeed, contactDamage, projectileColor, projectileSprite, 0f);
        StartCoroutine(AttackCooldownCoroutine());
    }

    private IEnumerator AttackCooldownCoroutine()
    {
        yield return new WaitForSeconds(attackCooldown);
        canAttack = true;
    }

    private void OnHurt()
    {
        if (isDead) return;
        StopCoroutine(nameof(StunCoroutine));
        StartCoroutine(StunCoroutine());
    }

    private IEnumerator StunCoroutine()
    {
        isStunned = true;
        if (enemyAnimator != null) enemyAnimator.TriggerHurt();
        yield return new WaitForSeconds(0.28f);
        if (enemyAnimator != null) enemyAnimator.ClearHurt();
        isStunned = false;
    }

    private void OnDeath()
    {
        isDead = true;
        EnemyTracker.Unregister(gameObject);
        GameManager.Instance?.MarkEnemyDefeated(enemyId);

        GameManager.Instance?.AddXP(shootsProjectiles ? 45 : 35);

        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = 2f;
        if (enemyAnimator != null) enemyAnimator.TriggerDeath();
        HitEffect.SpawnBurst(transform.position, projectileColor, 12, 5f, 0.45f);

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        Destroy(gameObject, 0.7f);
    }

    private void OnTriggerEnter2D(Collider2D other) => TryDamagePlayer(other.gameObject);
    private void OnCollisionEnter2D(Collision2D collision) => TryDamagePlayer(collision.gameObject);
    private void OnCollisionStay2D(Collision2D collision) => TryDamagePlayer(collision.gameObject);

    private void TryDamagePlayer(GameObject go)
    {
        if (isDead || isStunned) return;

        Player p = go.GetComponent<Player>();
        if (p == null) p = go.GetComponentInParent<Player>();
        if (p == null) return;

        Health ph = p.GetComponent<Health>();
        if (ph != null && !ph.IsInvincible)
        {
            ph.TakeDamage(contactDamage);
            PlayerController ctrl = p.GetComponent<PlayerController>();
            if (ctrl != null) ctrl.ApplyKnockback(transform.position, 6f);
        }
    }

    private void FaceDirection(float dx)
    {
        if (dx < -0.05f) transform.rotation = Quaternion.Euler(0, 180, 0);
        else if (dx > 0.05f) transform.rotation = Quaternion.Euler(0, 0, 0);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}
