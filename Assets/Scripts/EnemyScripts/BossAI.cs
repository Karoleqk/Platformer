using System.Collections;
using UnityEngine;

/// <summary>
/// Multi-phase Boss AI for all 4 locations:
/// - KingPig (Location 1): Heavy leaps + ground charge + bomb toss
/// - SwampGuardian (Location 2): Poison orb volleys + leap slam + toxic rush
/// - FrostKing (Location 3): Ice shard fan + high-speed dash + frost barrage
/// - AshLord (Location 4 - Final Boss, 3 phases): Fireball spread + meteor rain + enraged dash combos
/// Registers with EnemyTracker and GameManager (for HUD Boss Health Bar).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
public class BossAI : MonoBehaviour
{
    public enum BossVariant
    {
        KingPig,
        SwampGuardian,
        FrostKing,
        AshLord
    }

    [Header("Boss Identity")]
    [SerializeField] private BossVariant variant = BossVariant.KingPig;
    [SerializeField] private string bossDisplayName = "Król Świń";
    [SerializeField] private int contactDamage = 1;
    [SerializeField] private bool triggerVictoryOnDeath = false;

    [Header("Stats")]
    [SerializeField] private float moveSpeed = 3.2f;
    [SerializeField] private float chargeSpeed = 8.5f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private float actionInterval = 2.4f;
    [SerializeField] private float aggroRange = 16f;

    [Header("Projectiles")]
    [SerializeField] private Sprite projectileSprite;
    [SerializeField] private Color projectileColor = new Color(1f, 0.45f, 0.1f);

    private Rigidbody2D rb;
    private Health health;
    private EnemyAnimator enemyAnimator;
    private SpriteRenderer spriteRenderer;
    private Transform player;

    private bool isDead = false;
    private bool isEngaged = false;
    private bool isBusy = false;
    private float actionTimer = 1.2f;
    private int currentPhase = 1;
    private int attackCounter = 0;
    private Vector3 spawnPos;
    private Color baseColor = Color.white;
    private bool summonedHelper = false;

    public string BossName => bossDisplayName;
    public BossVariant Variant => variant;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        health = GetComponent<Health>();
        enemyAnimator = GetComponent<EnemyAnimator>();
        if (enemyAnimator == null) enemyAnimator = gameObject.AddComponent<EnemyAnimator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) baseColor = spriteRenderer.color;
        spawnPos = transform.position;
    }

    public void ResetToSpawn()
    {
        transform.position = spawnPos;
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    private void Start()
    {
        if (health != null)
        {
            // Tougher boss tuning (applies immediately even to already-built scenes)
            int boostedHp = Mathf.Max(28, Mathf.RoundToInt(health.MaxHealth * 1.6f));
            health.SetMaxHealth(boostedHp, true);
            health.OnDamaged.AddListener(OnDamaged);
            health.OnDied.AddListener(OnDeath);
        }
        actionInterval = Mathf.Max(1.15f, actionInterval * 0.78f);

        EnemyTracker.Register(gameObject);

        // Attach dynamic Arrow & Heart supply spawner for this boss arena
        if (GetComponent<ArenaSupplySpawner>() == null)
        {
            var spawner = gameObject.AddComponent<ArenaSupplySpawner>();
            spawner.Init(health, new Vector3(15f, spawnPos.y, 0f));
        }

        Player p = FindAnyObjectByType<Player>();
        if (p != null) player = p.transform;
    }

    private void OnDestroy()
    {
        EnemyTracker.Unregister(gameObject);
        if (GameManager.Instance != null)
            GameManager.Instance.UnregisterBoss(health);
    }

    public void Configure(BossVariant v, string displayName, int maxHp, int damage, bool finalBoss, Color projCol, Sprite projSprite = null)
    {
        variant = v;
        bossDisplayName = displayName;
        contactDamage = damage;
        triggerVictoryOnDeath = finalBoss;
        projectileColor = projCol;
        projectileSprite = projSprite;

        if (health == null) health = GetComponent<Health>();
        if (health != null) health.SetMaxHealth(maxHp, true);

        switch (v)
        {
            case BossVariant.KingPig:
                moveSpeed = 3.2f; chargeSpeed = 7.8f; jumpForce = 12f; actionInterval = 2.4f;
                break;
            case BossVariant.SwampGuardian:
                moveSpeed = 3.5f; chargeSpeed = 8.4f; jumpForce = 13f; actionInterval = 2.1f;
                break;
            case BossVariant.FrostKing:
                moveSpeed = 3.9f; chargeSpeed = 9.5f; jumpForce = 13.5f; actionInterval = 1.9f;
                break;
            case BossVariant.AshLord:
                moveSpeed = 4.3f; chargeSpeed = 11f; jumpForce = 14.5f; actionInterval = 1.6f;
                break;
        }
    }

    private void Update()
    {
        if (isDead) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        if (transform.position.y < -25f)
        {
            ResetToSpawn();
            return;
        }

        if (player == null)
        {
            Player p = FindAnyObjectByType<Player>();
            if (p != null) player = p.transform;
            return;
        }

        float dist = Vector2.Distance(transform.position, player.position);
        if (!isEngaged && dist <= aggroRange)
        {
            isEngaged = true;
            GameManager.Instance?.RegisterBoss(bossDisplayName, health);
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowNotification($"BOSS: {bossDisplayName}!", 2.5f);
        }

        if (!isEngaged) return;

        // Check phase transitions
        float hpRatio = health.MaxHealth > 0 ? (float)health.CurrentHealth / health.MaxHealth : 1f;
        int newPhase = (hpRatio <= 0.33f && variant == BossVariant.AshLord) ? 3 : (hpRatio <= 0.55f ? 2 : 1);
        if (newPhase > currentPhase)
        {
            currentPhase = newPhase;
            HitEffect.SpawnBurst(transform.position, projectileColor, 20, 7f, 0.6f);
            CameraShake.Shake(0.35f, 0.35f);
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowNotification($"{bossDisplayName} — FAZA {currentPhase}!", 2.2f);

            // Summon 1 flying helper once on entering Phase 2 (true boss escalation!)
            if (currentPhase == 2 && !summonedHelper)
            {
                summonedHelper = true;
                SpawnBossHelper();
            }
        }

        if (isBusy) return;

        // Move toward player slowly between attacks
        float dirX = Mathf.Sign(player.position.x - transform.position.x);
        FaceDirection(dirX);
        float phaseSpeedMult = 1f + (currentPhase - 1) * 0.22f;
        if (Mathf.Abs(player.position.x - transform.position.x) > 2.2f)
            rb.linearVelocity = new Vector2(dirX * moveSpeed * phaseSpeedMult, rb.linearVelocity.y);
        else
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        if (enemyAnimator != null) enemyAnimator.UpdateMovement();

        actionTimer -= Time.deltaTime;
        if (actionTimer <= 0f)
        {
            float cdMult = currentPhase == 3 ? 0.65f : (currentPhase == 2 ? 0.8f : 1f);
            actionTimer = actionInterval * cdMult;
            StartCoroutine(ExecuteBossAttack(dirX));
        }
    }

    private IEnumerator ExecuteBossAttack(float dirX)
    {
        isBusy = true;
        attackCounter++;
        int pattern = attackCounter % 3;

        if (enemyAnimator != null) enemyAnimator.TriggerAttack();

        if (pattern == 0)
        {
            // Telegraphed Charge dash
            rb.linearVelocity = Vector2.zero;
            yield return StartCoroutine(TelegraphFlash(0.28f));
            if (player != null) dirX = Mathf.Sign(player.position.x - transform.position.x);
            FaceDirection(dirX);
            float mult = 1.08f + (currentPhase - 1) * 0.22f;
            rb.linearVelocity = new Vector2(dirX * chargeSpeed * mult, 0f);
            HitEffect.SpawnBurst(transform.position, projectileColor, 8, 4f, 0.25f);
            yield return new WaitForSeconds(0.58f);
            rb.linearVelocity = Vector2.zero;
        }
        else if (pattern == 1)
        {
            // Leap slam + shockwave orbs
            yield return StartCoroutine(TelegraphFlash(0.2f));
            rb.linearVelocity = new Vector2(dirX * (moveSpeed * 1.65f), jumpForce);
            yield return new WaitForSeconds(0.82f);
            CameraShake.Shake(0.28f, 0.24f);
            HitEffect.SpawnBurst(transform.position + Vector3.down * 0.6f, projectileColor, 16, 6f, 0.42f);

            int orbCount = currentPhase >= 2 ? 3 : 2;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int k = 0; k < orbCount; k++)
                {
                    Vector2 vel = new Vector2(side * (6.5f + k * 2.4f), k * 2.1f);
                    EnemyProjectile.Spawn(transform.position + Vector3.down * 0.1f, vel, contactDamage, projectileColor, projectileSprite, 0.08f);
                }
            }
        }
        else
        {
            // Telegraphed ranged barrage tailored to boss variant
            rb.linearVelocity = Vector2.zero;
            yield return StartCoroutine(TelegraphFlash(0.24f));

            int shots = variant switch
            {
                BossVariant.KingPig => 2 + currentPhase,
                BossVariant.SwampGuardian => 3 + currentPhase,
                BossVariant.FrostKing => 4 + currentPhase,
                BossVariant.AshLord => 5 + currentPhase,
                _ => 3
            };

            for (int i = 0; i < shots; i++)
            {
                if (isDead || player == null) break;
                Vector2 aim = (player.position - transform.position).normalized;
                float spread = (i - (shots - 1) * 0.5f) * 12f;
                Vector2 dir = Quaternion.Euler(0, 0, spread) * aim;

                float grav = variant == BossVariant.KingPig ? 0.55f : 0f;
                float spd = variant == BossVariant.AshLord ? 10.5f : 8.8f;
                EnemyProjectile.Spawn(transform.position + Vector3.up * 0.2f, dir * spd, contactDamage, projectileColor, projectileSprite, grav);
                yield return new WaitForSeconds(0.12f);
            }

            // AshLord bonus meteor rain in Phase 2/3
            if (variant == BossVariant.AshLord && currentPhase >= 2 && player != null)
            {
                int meteors = currentPhase == 3 ? 5 : 3;
                int half = meteors / 2;
                for (int m = -half; m <= half; m++)
                {
                    Vector3 skyPos = new Vector3(player.position.x + m * 2.4f, transform.position.y + 8.5f, 0f);
                    EnemyProjectile.Spawn(skyPos, Vector2.down * 9.5f, contactDamage, new Color(1f, 0.35f, 0.05f), projectileSprite, 0.25f);
                }
            }
        }

        yield return new WaitForSeconds(0.2f);
        isBusy = false;
    }

    private IEnumerator TelegraphFlash(float duration)
    {
        if (spriteRenderer == null)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }
        spriteRenderer.color = new Color(1f, 0.95f, 0.35f);
        yield return new WaitForSeconds(duration * 0.5f);
        spriteRenderer.color = new Color(1f, 0.4f, 0.25f);
        yield return new WaitForSeconds(duration * 0.5f);
        spriteRenderer.color = baseColor;
    }

    private void SpawnBossHelper()
    {
        GameObject helper = new GameObject($"{bossDisplayName}_Helper");
        helper.transform.position = transform.position + new Vector3(0f, 3.8f, 0f);
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0) helper.layer = enemyLayer;

        var sr = helper.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Enemy";
        sr.sortingOrder = 5;
        sr.sprite = projectileSprite;
        sr.color = projectileColor;
        helper.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

        var col = helper.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.45f;

        var rbH = helper.AddComponent<Rigidbody2D>();
        rbH.gravityScale = 0f;

        var h = helper.AddComponent<Health>();
        h.SetMaxHealth(3, true);

        var fly = helper.AddComponent<FlyingEnemyAI>();
        fly.Configure(3.5f, 1, variant != BossVariant.KingPig, projectileColor, projectileSprite, 14f);
        HitEffect.SpawnBurst(helper.transform.position, projectileColor, 12, 4.5f, 0.4f);
    }

    private void OnDamaged()
    {
        if (isDead) return;
        if (enemyAnimator != null) enemyAnimator.TriggerHurt();
        if (!isEngaged)
        {
            isEngaged = true;
            GameManager.Instance?.RegisterBoss(bossDisplayName, health);
        }
        StartCoroutine(ClearHurtFlag());
    }

    private IEnumerator ClearHurtFlag()
    {
        yield return new WaitForSeconds(0.18f);
        if (enemyAnimator != null) enemyAnimator.ClearHurt();
    }

    private void OnDeath()
    {
        isDead = true;
        StopAllCoroutines();
        EnemyTracker.Unregister(gameObject);
        GameManager.Instance?.UnregisterBoss(health);
        GameManager.Instance?.AddXP(150);

        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Static;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        if (enemyAnimator != null) enemyAnimator.TriggerDeath();
        CameraShake.Shake(0.45f, 0.45f);
        HitEffect.SpawnBurst(transform.position, projectileColor, 26, 7f, 0.7f);

        if (triggerVictoryOnDeath)
        {
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowNotification($"FINAŁOWY BOSS POKONANY: {bossDisplayName}!", 3.5f);
            GameManager.Instance?.Invoke(nameof(GameManager.TriggerVictory), 1.4f);
        }
        else if (GameHUD.Instance != null)
        {
            GameHUD.Instance.ShowNotification($"BOSS POKONANY! Idź do drzwi wyjściowych!", 3.5f);
        }

        Destroy(gameObject, 1.2f);
    }

    private void OnCollisionEnter2D(Collision2D collision) => TryDamagePlayer(collision.gameObject);
    private void OnCollisionStay2D(Collision2D collision) => TryDamagePlayer(collision.gameObject);

    private void TryDamagePlayer(GameObject go)
    {
        if (isDead) return;
        Player p = go.GetComponent<Player>();
        if (p == null) p = go.GetComponentInParent<Player>();
        if (p == null) return;

        Health ph = p.GetComponent<Health>();
        if (ph != null && !ph.IsInvincible)
        {
            ph.TakeDamage(contactDamage);
            PlayerController ctrl = p.GetComponent<PlayerController>();
            if (ctrl != null) ctrl.ApplyKnockback(transform.position, 8f);
        }
    }

    private void FaceDirection(float dx)
    {
        if (dx < -0.05f) transform.rotation = Quaternion.Euler(0, 180, 0);
        else if (dx > 0.05f) transform.rotation = Quaternion.Euler(0, 0, 0);
    }
}
