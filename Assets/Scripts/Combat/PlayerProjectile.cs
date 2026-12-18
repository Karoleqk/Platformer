using UnityEngine;

/// <summary>
/// Arrow / ranged projectile fired by the player's Bow.
/// Features real parabolic gravity drop, continuous velocity-aligned rotation,
/// swept raycast anti-tunneling, and Default layer (0) collision against Enemies.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerProjectile : MonoBehaviour
{
    [SerializeField] private int damage = 1;
    [SerializeField] private float speed = 13.5f;
    [SerializeField] private float gravityScale = 1.65f;
    [SerializeField] private float knockbackForce = 3.2f;
    [SerializeField] private float lifeTime = 3.5f;
    [SerializeField] private Color hitSparkColor = new Color(1f, 0.9f, 0.4f);

    private Rigidbody2D rb;
    private Vector2 lastPos;
    private bool hasHit = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = gravityScale;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    private void Start()
    {
        lastPos = transform.position;
        Destroy(gameObject, lifeTime);
    }

    public void Initialize(Vector2 direction, int arrowDamage, float arrowSpeed = 13.5f, float knockback = 3.2f, float arcUp = 0.16f)
    {
        damage = arrowDamage;
        speed = arrowSpeed;
        knockbackForce = knockback;

        if (rb == null) rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = gravityScale;

        // Slight upward loft gives a satisfying readable parabolic trajectory
        Vector2 launchDir = (direction.normalized + Vector2.up * arcUp).normalized;
        rb.linearVelocity = launchDir * speed;
        lastPos = transform.position;

        UpdateArrowRotation();
    }

    private void FixedUpdate()
    {
        if (hasHit) return;

        UpdateArrowRotation();

        // Swept line check prevents fast arrows from tunneling through enemies
        Vector2 curPos = transform.position;
        Vector2 delta = curPos - lastPos;
        float dist = delta.magnitude;
        if (dist > 0.01f)
        {
            RaycastHit2D[] hits = Physics2D.RaycastAll(lastPos, delta.normalized, dist);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider != null && hits[i].collider.gameObject != gameObject)
                {
                    if (TryProcessHit(hits[i].collider))
                        return;
                }
            }
        }
        lastPos = curPos;
    }

    private void UpdateArrowRotation()
    {
        if (rb == null || rb.linearVelocity.sqrMagnitude < 0.01f) return;
        float angle = Mathf.Atan2(rb.linearVelocity.y, rb.linearVelocity.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!hasHit) TryProcessHit(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!hasHit) TryProcessHit(other);
    }

    private bool TryProcessHit(Collider2D other)
    {
        if (other == null || other.gameObject == gameObject) return false;

        if (other.GetComponent<Player>() != null || other.GetComponentInParent<Player>() != null) return false;
        if (other.CompareTag("Player")) return false;
        if (other.GetComponent<PickupItem>() != null || other.GetComponent<Checkpoint>() != null) return false;
        if (other.GetComponent<PlayerProjectile>() != null || other.GetComponent<EnemyProjectile>() != null) return false;

        Health targetHealth = other.GetComponent<Health>();
        if (targetHealth == null) targetHealth = other.GetComponentInParent<Health>();

        bool isEnemy = targetHealth != null && (
            targetHealth.gameObject.layer == LayerMask.NameToLayer("Enemy") ||
            targetHealth.GetComponent<EnemyAI>() != null ||
            targetHealth.GetComponent<FlyingEnemyAI>() != null ||
            targetHealth.GetComponent<BossAI>() != null
        );

        if (isEnemy && targetHealth.IsAlive)
        {
            hasHit = true;

            // Bosses have light arrow armor so mixing melee Sword attacks stays rewarding!
            int finalDamage = damage;
            if (targetHealth.GetComponent<BossAI>() != null && damage > 1)
            {
                finalDamage = Mathf.Max(1, Mathf.RoundToInt(damage * 0.7f));
            }

            targetHealth.TakeDamage(finalDamage);
            HitStop.Freeze(0.025f);
            HitEffect.SpawnBurst(transform.position, hitSparkColor, 7, 4.2f, 0.24f);

            Rigidbody2D enemyRb = targetHealth.GetComponent<Rigidbody2D>();
            if (enemyRb != null && enemyRb.bodyType == RigidbodyType2D.Dynamic)
            {
                float dirX = Mathf.Sign(rb.linearVelocity.x);
                if (Mathf.Abs(dirX) < 0.01f) dirX = 1f;
                // Lighter knockback on bosses
                float kb = targetHealth.GetComponent<BossAI>() != null ? knockbackForce * 0.35f : knockbackForce;
                enemyRb.AddForce(new Vector2(dirX, 0.2f).normalized * kb, ForceMode2D.Impulse);
            }

            Destroy(gameObject);
            return true;
        }

        // Solid terrain hit
        if (!other.isTrigger)
        {
            hasHit = true;
            HitEffect.SpawnBurst(transform.position, Color.white, 4, 2.5f, 0.2f);
            Destroy(gameObject);
            return true;
        }

        return false;
    }
}
