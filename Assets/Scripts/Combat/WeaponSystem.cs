using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Manages player's 3 weapons:
///   [1] Sword       — fast melee (default)
///   [2] Bow         — parabolic ranged arrow with regenerating quiver (unlocked in Level1_2)
///   [3] Greatsword  — slow, wide-reach heavy blade with high damage & knockback (unlocked in Level2_3)
/// Switch with [1] / [2] / [3] or cycle with [Q].
/// </summary>
public class WeaponSystem : MonoBehaviour
{
    public enum WeaponType
    {
        Sword = 0,
        Bow = 1,
        Greatsword = 2
    }

    [Header("Sword Stats (Fast Melee)")]
    [SerializeField] private int swordBaseDamage = 1;
    [SerializeField] private float swordCooldown = 0.30f;
    [SerializeField] private float swordRange = 0.85f;
    [SerializeField] private float swordKnockback = 5.5f;

    [Header("Bow Stats (Parabolic Ranged)")]
    [SerializeField] private int bowBaseDamage = 1;
    [SerializeField] private float bowCooldown = 0.82f;
    [SerializeField] private float arrowSpeed = 13.5f;
    [SerializeField] private float arrowArcUp = 0.16f;
    [SerializeField] private Sprite arrowSprite;

    [Header("Greatsword Stats (Heavy Long Blade)")]
    [SerializeField] private int greatswordBaseDamage = 2;
    [SerializeField] private float greatswordCooldown = 0.56f;
    [SerializeField] private float greatswordRange = 1.48f;
    [SerializeField] private float greatswordKnockback = 9.5f;

    [Header("Quiver (Balanced Bow Ammo)")]
    [SerializeField] private int maxArrows = 6;
    [SerializeField] private float arrowRegenSeconds = 2.0f;

    [Header("State")]
    [SerializeField] private WeaponType currentWeapon = WeaponType.Sword;
    [SerializeField] private bool bowUnlocked = false;
    [SerializeField] private bool greatswordUnlocked = false;
    [SerializeField] private int bonusDamage = 0;

    private int currentArrows = 6;
    private float arrowRegenTimer = 0f;

    private InputAction slot1Action;
    private InputAction slot2Action;
    private InputAction slot3Action;
    private InputAction cycleAction;

    public WeaponType CurrentWeapon => currentWeapon;
    public bool IsBowUnlocked => bowUnlocked;
    public bool IsGreatswordUnlocked => greatswordUnlocked;
    public int BonusDamage => bonusDamage;
    public int CurrentArrows => currentArrows;
    public int MaxArrows => maxArrows;

    public int SwordDamage => swordBaseDamage + bonusDamage;
    public int BowDamage => bowBaseDamage + (bonusDamage / 2);
    public int GreatswordDamage => greatswordBaseDamage + bonusDamage;

    public float SwordCooldown => swordCooldown;
    public float BowCooldown => bowCooldown;
    public float GreatswordCooldown => greatswordCooldown;

    public float SwordRange => swordRange;
    public float GreatswordRange => greatswordRange;
    public float SwordKnockback => swordKnockback;
    public float GreatswordKnockback => greatswordKnockback;
    public float ArrowSpeed => arrowSpeed;
    public Sprite ArrowSprite => arrowSprite;

    public event Action<WeaponType, bool, bool, int> OnWeaponStateChanged;

    private void Awake()
    {
        slot1Action = new InputAction("Weapon1", InputActionType.Button, "<Keyboard>/1");
        slot2Action = new InputAction("Weapon2", InputActionType.Button, "<Keyboard>/2");
        slot3Action = new InputAction("Weapon3", InputActionType.Button, "<Keyboard>/3");
        cycleAction = new InputAction("WeaponCycle", InputActionType.Button, "<Keyboard>/q");

        if (arrowSprite == null)
            arrowSprite = Resources.Load<Sprite>("Generated/Arrow");
    }

    private void OnEnable()
    {
        slot1Action?.Enable();
        slot2Action?.Enable();
        slot3Action?.Enable();
        cycleAction?.Enable();
    }

    private void OnDisable()
    {
        slot1Action?.Disable();
        slot2Action?.Disable();
        slot3Action?.Disable();
        cycleAction?.Disable();
    }

    private void Start()
    {
        currentArrows = maxArrows;
        if (GameManager.Instance != null)
        {
            bowUnlocked = GameManager.Instance.IsBowUnlocked;
            greatswordUnlocked = GameManager.Instance.IsGreatswordUnlocked;
            bonusDamage = GameManager.Instance.BonusDamage;
        }
        NotifyChanged();
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        // Gentle auto-refill so the player is never permanently dry even outside boss rooms
        if (bowUnlocked && currentArrows < maxArrows)
        {
            arrowRegenTimer += Time.deltaTime;
            if (arrowRegenTimer >= arrowRegenSeconds)
            {
                arrowRegenTimer = 0f;
                currentArrows = Mathf.Min(maxArrows, currentArrows + 1);
                NotifyChanged();
            }
        }
        else
        {
            arrowRegenTimer = 0f;
        }

        if (slot1Action.WasPressedThisFrame())
        {
            SelectWeapon(WeaponType.Sword);
        }
        else if (slot2Action.WasPressedThisFrame())
        {
            if (bowUnlocked) SelectWeapon(WeaponType.Bow);
            else GameHUD.Instance?.ShowNotification("Łuk nie został jeszcze znaleziony!", 1.8f);
        }
        else if (slot3Action.WasPressedThisFrame())
        {
            if (greatswordUnlocked) SelectWeapon(WeaponType.Greatsword);
            else GameHUD.Instance?.ShowNotification("Wielki Miecz nie został jeszcze znaleziony!", 1.8f);
        }
        else if (cycleAction.WasPressedThisFrame())
        {
            CycleWeapon();
        }
    }

    public void CycleWeapon()
    {
        int next = ((int)currentWeapon + 1) % 3;
        for (int tries = 0; tries < 3; tries++)
        {
            WeaponType candidate = (WeaponType)next;
            if (IsWeaponUnlocked(candidate))
            {
                SelectWeapon(candidate);
                return;
            }
            next = (next + 1) % 3;
        }
    }

    public bool IsWeaponUnlocked(WeaponType w)
    {
        return w switch
        {
            WeaponType.Sword => true,
            WeaponType.Bow => bowUnlocked,
            WeaponType.Greatsword => greatswordUnlocked,
            _ => false
        };
    }

    public void SelectWeapon(WeaponType weapon)
    {
        if (!IsWeaponUnlocked(weapon)) return;
        if (currentWeapon == weapon) return;
        currentWeapon = weapon;
        NotifyChanged();
    }

    public void UnlockBow(bool autoEquip = true)
    {
        bowUnlocked = true;
        currentArrows = maxArrows;
        if (autoEquip) currentWeapon = WeaponType.Bow;
        NotifyChanged();
    }

    public void UnlockGreatsword(bool autoEquip = true)
    {
        greatswordUnlocked = true;
        if (autoEquip) currentWeapon = WeaponType.Greatsword;
        NotifyChanged();
    }

    public void SyncFromGameManager(bool bow, bool greatsword, int dmgBonus)
    {
        bowUnlocked = bow;
        greatswordUnlocked = greatsword;
        bonusDamage = Mathf.Max(0, dmgBonus);
        if (!IsWeaponUnlocked(currentWeapon))
            currentWeapon = WeaponType.Sword;
        NotifyChanged();
    }

    public void SetBonusDamage(int value)
    {
        bonusDamage = Mathf.Max(0, value);
        NotifyChanged();
    }

    public void RefillArrows()
    {
        currentArrows = maxArrows;
        arrowRegenTimer = 0f;
        NotifyChanged();
    }

    public void SetArrowSprite(Sprite sprite)
    {
        arrowSprite = sprite;
    }

    public void NotifyChanged()
    {
        OnWeaponStateChanged?.Invoke(currentWeapon, bowUnlocked, greatswordUnlocked, bonusDamage);
    }

    public bool TryConsumeArrow()
    {
        if (currentArrows <= 0)
        {
            GameHUD.Instance?.ShowNotification("Brak strzał! Regeneracja lub uzupełnienie na arenie.", 1.3f);
            return false;
        }
        currentArrows--;
        NotifyChanged();
        return true;
    }

    public GameObject SpawnArrow(Vector3 origin, Vector2 direction)
    {
        GameObject arrow = new GameObject("PlayerArrow");
        arrow.transform.position = origin;
        arrow.layer = 0; // Default layer collides with Enemy (7) & Ground (8)

        SpriteRenderer sr = arrow.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = 18;
        sr.sprite = arrowSprite != null ? arrowSprite : CreateFallbackArrowSprite();

        BoxCollider2D col = arrow.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.82f, 0.3f);

        Rigidbody2D rb = arrow.AddComponent<Rigidbody2D>();
        rb.gravityScale = 1.65f;

        PlayerProjectile proj = arrow.AddComponent<PlayerProjectile>();
        proj.Initialize(direction, BowDamage, arrowSpeed, 3.2f, arrowArcUp);
        return arrow;
    }

    private static Sprite CreateFallbackArrowSprite()
    {
        Texture2D tex = new Texture2D(16, 6, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color wood = new Color(0.65f, 0.42f, 0.2f);
        Color tip = new Color(0.85f, 0.9f, 1f);
        Color fletch = new Color(0.95f, 0.3f, 0.25f);
        for (int y = 0; y < 6; y++) for (int x = 0; x < 16; x++) tex.SetPixel(x, y, Color.clear);
        for (int x = 2; x < 13; x++) { tex.SetPixel(x, 2, wood); tex.SetPixel(x, 3, wood); }
        tex.SetPixel(13, 1, tip); tex.SetPixel(13, 2, tip); tex.SetPixel(13, 3, tip); tex.SetPixel(13, 4, tip);
        tex.SetPixel(14, 2, tip); tex.SetPixel(14, 3, tip); tex.SetPixel(15, 2, tip);
        tex.SetPixel(1, 1, fletch); tex.SetPixel(2, 1, fletch);
        tex.SetPixel(1, 4, fletch); tex.SetPixel(2, 4, fletch);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 6), new Vector2(0.5f, 0.5f), 20f);
    }
}
