using UnityEngine;

/// <summary>
/// Dynamically spawns Arrow Refill and Heart pickups during Boss encounters
/// so the player never gets permanently stuck with 0 arrows or low HP.
/// Caps at 1 active ArrowRefill and 1 active HealthRestore at a time.
/// </summary>
public class ArenaSupplySpawner : MonoBehaviour
{
    [SerializeField] private float heartInterval = 14f;
    [SerializeField] private float arrowInterval = 9f;

    private Health bossHealth;
    private Vector3 arenaCenter;
    private float heartTimer = 6f;
    private float arrowTimer = 4f;
    private GameObject activeHeart;
    private GameObject activeArrowPack;

    private static Sprite cachedHeartSprite;
    private static Sprite cachedQuiverSprite;

    public void Init(Health bossHp, Vector3 centerPos)
    {
        bossHealth = bossHp;
        arenaCenter = centerPos;
    }

    private void Update()
    {
        if (bossHealth == null || !bossHealth.IsAlive) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        // 1. Dynamic Heart supply if player is injured
        Player p = Player.instance;
        if (p != null && activeHeart == null)
        {
            Health ph = p.GetComponent<Health>();
            if (ph != null && ph.CurrentHealth < ph.MaxHealth)
            {
                heartTimer -= Time.deltaTime;
                if (heartTimer <= 0f)
                {
                    heartTimer = heartInterval;
                    activeHeart = SpawnSupply(PickupItem.PickupType.HealthRestore, GetRandomArenaPoint(-1));
                }
            }
        }

        // 2. Dynamic Arrow Quiver supply if Bow unlocked and arrows are low
        if (p != null && activeArrowPack == null)
        {
            WeaponSystem ws = p.GetComponent<WeaponSystem>();
            if (ws != null && ws.IsBowUnlocked && ws.CurrentArrows <= 2)
            {
                arrowTimer -= Time.deltaTime;
                if (arrowTimer <= 0f)
                {
                    arrowTimer = arrowInterval;
                    activeArrowPack = SpawnSupply(PickupItem.PickupType.ArrowRefill, GetRandomArenaPoint(1));
                }
            }
        }
    }

    private Vector3 GetRandomArenaPoint(int sideHint)
    {
        float xOffset = sideHint * Random.Range(4.5f, 8.5f);
        float x = Mathf.Clamp(arenaCenter.x + xOffset, 4f, 28f);
        float y = arenaCenter.y + 0.9f;

        // Snap cleanly above nearest floor below candidate point
        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(x, arenaCenter.y + 5f), Vector2.down, 10f);
        foreach (var h in hits)
        {
            if (h.collider != null && !h.collider.isTrigger)
            {
                y = h.point.y + 0.9f;
                break;
            }
        }
        return new Vector3(x, y, 0f);
    }

    private GameObject SpawnSupply(PickupItem.PickupType type, Vector3 pos)
    {
        GameObject go = new GameObject($"BossSupply_{type}");
        go.transform.position = pos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = 11;
        sr.sprite = type == PickupItem.PickupType.HealthRestore
            ? GetHeartSprite()
            : GetQuiverSprite();

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.6f;

        PickupItem item = go.AddComponent<PickupItem>();
        item.Configure(type, 1, true);

        HitEffect.SpawnBurst(pos, type == PickupItem.PickupType.HealthRestore ? Color.red : Color.cyan, 8, 3.5f, 0.35f);
        return go;
    }

    private static Sprite GetHeartSprite()
    {
        if (cachedHeartSprite != null) return cachedHeartSprite;
        int w = 11, h = 10;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        int[,] map = {
            {0,0,1,1,0,0,0,1,1,0,0},
            {0,1,2,2,1,0,1,2,2,1,0},
            {1,2,2,2,2,1,2,2,2,2,1},
            {1,2,2,2,2,2,2,2,2,2,1},
            {1,2,2,2,2,2,2,2,2,2,1},
            {0,1,2,2,2,2,2,2,2,1,0},
            {0,0,1,2,2,2,2,2,1,0,0},
            {0,0,0,1,2,2,2,1,0,0,0},
            {0,0,0,0,1,2,1,0,0,0,0},
            {0,0,0,0,0,1,0,0,0,0,0}
        };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int v = map[h - 1 - y, x];
                tex.SetPixel(x, y, v == 2 ? new Color(1f, 0.22f, 0.3f) : (v == 1 ? new Color(0.18f, 0.05f, 0.08f) : Color.clear));
            }
        tex.Apply();
        cachedHeartSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 14f);
        return cachedHeartSprite;
    }

    private static Sprite GetQuiverSprite()
    {
        if (cachedQuiverSprite != null) return cachedQuiverSprite;
        int w = 14, h = 14;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, Color.clear);
        Color leather = new Color(0.62f, 0.38f, 0.18f);
        Color rim = new Color(0.95f, 0.8f, 0.3f);
        Color cyan = new Color(0.45f, 0.92f, 1f);
        for (int y = 1; y < 9; y++) for (int x = 4; x < 10; x++) tex.SetPixel(x, y, leather);
        for (int x = 3; x < 11; x++) tex.SetPixel(x, 9, rim);
        // 3 glowing arrow fletchings sticking out
        tex.SetPixel(5, 10, cyan); tex.SetPixel(5, 11, Color.white);
        tex.SetPixel(7, 10, cyan); tex.SetPixel(7, 11, cyan); tex.SetPixel(7, 12, Color.white);
        tex.SetPixel(9, 10, cyan); tex.SetPixel(9, 11, Color.white);
        tex.Apply();
        cachedQuiverSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        return cachedQuiverSprite;
    }
}
