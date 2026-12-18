using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Collectible pickup item placed in levels or spawned dynamically during boss fights:
/// - BowUnlock, GreatswordUnlock, DamagePowerUp, HealthRestore, MaxHealthUp, ArrowRefill
/// Tracks collected IDs in GameManager snapshot so dying cannot farm unlimited pickups!
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PickupItem : MonoBehaviour
{
    public enum PickupType
    {
        BowUnlock,
        DamagePowerUp,
        HealthRestore,
        MaxHealthUp,
        GreatswordUnlock,
        ArrowRefill
    }

    [SerializeField] private PickupType pickupType = PickupType.DamagePowerUp;
    [SerializeField] private int amount = 1;
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private float bobHeight = 0.18f;
    [SerializeField] private Color burstColor = new Color(1f, 0.85f, 0.25f);
    [Tooltip("True for dynamically spawned boss-arena supplies (not locked into checkpoint snapshot)")]
    [SerializeField] private bool isDynamicSupply = false;

    private Vector3 startPos;
    private bool collected = false;
    private string pickupId = "";

    public PickupType Type => pickupType;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    private void Start()
    {
        startPos = transform.position;
        if (!isDynamicSupply)
        {
            string scene = SceneManager.GetActiveScene().name;
            pickupId = $"{scene}_{pickupType}_{Mathf.RoundToInt(startPos.x * 2f)}_{Mathf.RoundToInt(startPos.y * 2f)}";

            // Already collected before checkpoint snapshot -> keep removed!
            if (GameManager.Instance != null && GameManager.Instance.IsPickupCollected(pickupId))
            {
                gameObject.SetActive(false);
                return;
            }
        }

        if (pickupType == PickupType.BowUnlock && GameManager.Instance != null && GameManager.Instance.IsBowUnlocked)
            gameObject.SetActive(false);
        if (pickupType == PickupType.GreatswordUnlock && GameManager.Instance != null && GameManager.Instance.IsGreatswordUnlocked)
            gameObject.SetActive(false);
    }

    private void Update()
    {
        float y = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = startPos + new Vector3(0f, y, 0f);
    }

    public void Configure(PickupType type, int value = 1, bool dynamicSupply = false)
    {
        pickupType = type;
        amount = value;
        isDynamicSupply = dynamicSupply;
        burstColor = type switch
        {
            PickupType.BowUnlock => new Color(0.45f, 0.85f, 1f),
            PickupType.GreatswordUnlock => new Color(1f, 0.62f, 0.2f),
            PickupType.DamagePowerUp => new Color(1f, 0.78f, 0.15f),
            PickupType.HealthRestore => new Color(1f, 0.25f, 0.35f),
            PickupType.MaxHealthUp => new Color(0.35f, 1f, 0.55f),
            PickupType.ArrowRefill => new Color(0.55f, 0.92f, 1f),
            _ => Color.yellow
        };
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collected) return;

        Player player = collision.GetComponent<Player>();
        if (player == null) player = collision.GetComponentInParent<Player>();
        if (player == null && !collision.CompareTag("Player")) return;

        collected = true;
        if (!isDynamicSupply && !string.IsNullOrEmpty(pickupId))
        {
            GameManager.Instance?.MarkPickupCollected(pickupId);
        }

        ApplyEffect(player);
        HitEffect.SpawnBurst(transform.position, burstColor, 12, 4.5f, 0.45f);
        Destroy(gameObject);
    }

    private void ApplyEffect(Player player)
    {
        string message = "";

        switch (pickupType)
        {
            case PickupType.BowUnlock:
                GameManager.Instance?.UnlockBow();
                message = "ZDOBYTO ŁUK! [1] Miecz / [2] Łuk / [Q]";
                break;

            case PickupType.GreatswordUnlock:
                GameManager.Instance?.UnlockGreatsword();
                message = "ZDOBYTO WIELKI MIECZ! [3] Ciężki cios (+DMG & zasięg)";
                break;

            case PickupType.DamagePowerUp:
                GameManager.Instance?.AddBonusDamage(amount);
                message = $"POWER-UP! Obrażenia +{amount} DMG!";
                break;

            case PickupType.HealthRestore:
                if (player != null)
                {
                    Health h = player.GetComponent<Health>();
                    if (h != null) h.Heal(amount);
                }
                message = $"Uleczono +{amount} HP!";
                break;

            case PickupType.MaxHealthUp:
                if (player != null)
                {
                    Health h = player.GetComponent<Health>();
                    if (h != null) h.IncreaseMaxHealth(amount, true);
                }
                message = $"MAKSYMALNE ZDROWIE +{amount}!";
                break;

            case PickupType.ArrowRefill:
                if (player != null)
                {
                    WeaponSystem ws = player.GetComponent<WeaponSystem>();
                    if (ws != null) ws.RefillArrows();
                }
                message = "Uzupełniono strzały do pełna!";
                break;
        }

        if (GameHUD.Instance != null)
            GameHUD.Instance.ShowNotification(message, 3.0f);
        else if (HealthUI.Instance != null)
            HealthUI.Instance.ShowNotification(message, 2.8f);
    }
}
