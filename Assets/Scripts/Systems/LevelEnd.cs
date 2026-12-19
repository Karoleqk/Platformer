using UnityEngine;

public class LevelEnd : MonoBehaviour, IInteractable
{
    [Header("Next Level")]
    [SerializeField] private string nextSceneName;
    [SerializeField] private bool isFinalLevel = false;

    [Header("Requirements")]
    [Tooltip("If true, all enemies must be defeated before the door opens.")]
    [SerializeField] private bool requireAllEnemiesDefeated = true;

    [Header("Visual")]
    [SerializeField] private Animator doorAnimator;
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private Color lockedTint = new Color(0.55f, 0.5f, 0.55f, 1f);
    [SerializeField] private Color openTint = new Color(1f, 1f, 1f, 1f);

    private SpriteRenderer spriteRenderer;
    private bool isOpen = false;
    private bool playerInRange = false;

    public bool IsOpen => isOpen;
    public bool IsPlayerInRange => playerInRange;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (doorAnimator == null)
            doorAnimator = GetComponent<Animator>();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = lockedTint;
            if (closedSprite != null) spriteRenderer.sprite = closedSprite;
        }
    }

    private void Update()
    {
        if (!isOpen && ShouldOpen())
        {
            OpenDoor();
        }
    }

    public void Interact()
    {
        if (isOpen)
        {
            LoadNextLevel();
        }
        else
        {
            int left = GetRemainingEnemiesCount();
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowNotification($"Pokonaj wszystkich wrogów! (Zostało: {left})", 2f);
            else if (HealthUI.Instance != null)
                HealthUI.Instance.ShowNotification($"Pokonaj wszystkich wrogów! ({left})", 2f);
        }
    }

    private bool ShouldOpen()
    {
        if (!requireAllEnemiesDefeated) return true;
        return GetRemainingEnemiesCount() == 0;
    }

    private int GetRemainingEnemiesCount()
    {
        return EnemyTracker.AliveCount;
    }

    private void OpenDoor()
    {
        isOpen = true;

        if (doorAnimator != null && doorAnimator.runtimeAnimatorController != null)
        {
            doorAnimator.SetTrigger("open");
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = openTint;
            if (openSprite != null) spriteRenderer.sprite = openSprite;
        }

        HitEffect.SpawnBurst(transform.position, new Color(1f, 0.9f, 0.35f), 10, 4f, 0.45f);

        string msg = isFinalLevel ? "BOSS POKONANY! Naciśnij [E] przy drzwiach!" : "DRZWI OTWARTE! Udaj się do wyjścia!";
        if (GameHUD.Instance != null)
            GameHUD.Instance.ShowNotification(msg, 3f);
        else if (HealthUI.Instance != null)
            HealthUI.Instance.ShowNotification(msg, 3f);
    }

    private void LoadNextLevel()
    {
        // Mark current level as completed for the Level Select checkmark badge!
        string curScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        GameManager.Instance?.MarkLevelCompleted(curScene);

        if (isFinalLevel)
        {
            GameManager.Instance?.TriggerVictory();
            return;
        }

        if (string.IsNullOrEmpty(nextSceneName))
        {
            string autoNext = GameManager.Instance?.GetNextSceneName(curScene);
            if (!string.IsNullOrEmpty(autoNext))
            {
                GameManager.Instance?.LoadLevel(autoNext);
            }
            else
            {
                GameManager.Instance?.TriggerVictory();
            }
            return;
        }

        GameManager.Instance?.LoadLevel(nextSceneName);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Player player = collision.GetComponent<Player>();
        if (player == null) player = collision.GetComponentInParent<Player>();
        if (player != null)
        {
            playerInRange = true;
            if (GameHUD.Instance != null)
            {
                string prompt = isOpen
                    ? (isFinalLevel ? "[E] Ukończ grę" : "[E] Następny poziom")
                    : $"Zamknięte (Wrogowie: {GetRemainingEnemiesCount()})";
                GameHUD.Instance.SetInteractPrompt(prompt);
            }
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (!playerInRange) return;
        if (GameHUD.Instance != null)
        {
            string prompt = isOpen
                ? (isFinalLevel ? "[E] Ukończ grę" : "[E] Następny poziom")
                : $"Zamknięte (Wrogowie: {GetRemainingEnemiesCount()})";
            GameHUD.Instance.SetInteractPrompt(prompt);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        Player player = collision.GetComponent<Player>();
        if (player == null) player = collision.GetComponentInParent<Player>();
        if (player != null)
        {
            playerInRange = false;
            if (GameHUD.Instance != null)
                GameHUD.Instance.SetInteractPrompt("");
        }
    }
}
