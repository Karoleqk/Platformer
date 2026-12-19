using UnityEngine;

/// <summary>
/// Projectile fired by ranged enemies, flying units, and bosses (bomb, acid orb, ice shard, fireball).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private int damage = 1;
    [SerializeField] private float knockbackForce = 6f;
    [SerializeField] private float lifeTime = 4.5f;
    [SerializeField] private Color burstColor = new Color(1f, 0.5f, 0.1f);
    [SerializeField] private bool destroyOnGround = true;

    private Rigidbody2D rb;
    private bool hasHit = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    public void Launch(Vector2 velocity, int dmg, Color color, float gravityScale = 0f, float knockback = 6f)
    {
        damage = dmg;
        burstColor = color;
        knockbackForce = knockback;

        if (rb == null) rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = gravityScale;
        rb.linearVelocity = velocity;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit) return;

        // Ignore enemies and other enemy projectiles
        if (other.GetComponentInParent<EnemyAI>() != null ||
            other.GetComponentInParent<FlyingEnemyAI>() != null ||
            other.GetComponentInParent<BossAI>() != null ||
            other.GetComponent<EnemyProjectile>() != null ||
            other.GetComponent<PickupItem>() != null ||
            other.GetComponent<Checkpoint>() != null)
        {
            return;
        }

        Player player = other.GetComponent<Player>();
        if (player == null) player = other.GetComponentInParent<Player>();
        if (player != null)
        {
            hasHit = true;
            Health playerHealth = player.GetComponent<Health>();
            if (playerHealth != null && !playerHealth.IsInvincible)
            {
                playerHealth.TakeDamage(damage);
                PlayerController ctrl = player.GetComponent<PlayerController>();
                if (ctrl != null) ctrl.ApplyKnockback(transform.position, knockbackForce);
            }
            HitEffect.SpawnBurst(transform.position, burstColor, 8, 4f, 0.3f);
            Destroy(gameObject);
            return;
        }

        if (destroyOnGround && !other.isTrigger)
        {
            hasHit = true;
            HitEffect.SpawnBurst(transform.position, burstColor, 5, 3f, 0.22f);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Helper factory to spawn an enemy projectile cleanly with no prefab required.
    /// </summary>
    public static EnemyProjectile Spawn(Vector3 position, Vector2 velocity, int damage, Color color, Sprite sprite = null, float gravityScale = 0f, float size = 0.55f)
    {
        GameObject go = new GameObject("EnemyProjectile");
        go.transform.position = position;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = 17;
        if (sprite != null)
        {
            sr.sprite = sprite;
            sr.color = Color.white;
        }
        else
        {
            sr.sprite = CreateFallbackOrbSprite(color);
        }
        if (sprite != null && sprite.bounds.size.x > 0.01f)
        {
            float targetScale = size / sprite.bounds.size.x;
            go.transform.localScale = Vector3.one * targetScale;
        }
        else
        {
            go.transform.localScale = Vector3.one * (size * 2f);
        }

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.22f;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = gravityScale;

        EnemyProjectile proj = go.AddComponent<EnemyProjectile>();
        proj.Launch(velocity, damage, color, gravityScale);
        return proj;
    }

    private static Sprite CreateFallbackOrbSprite(Color col)
    {
        int s = 12;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Vector2 c = new Vector2(s / 2f - 0.5f, s / 2f - 0.5f);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                if (d <= 2.4f) tex.SetPixel(x, y, Color.Lerp(col, Color.white, 0.55f));
                else if (d <= 4.8f) tex.SetPixel(x, y, col);
                else if (d <= 5.5f) tex.SetPixel(x, y, new Color(col.r * 0.4f, col.g * 0.4f, col.b * 0.4f, 0.9f));
                else tex.SetPixel(x, y, Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
    }
}
