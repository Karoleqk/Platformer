using UnityEngine;
using UnityEngine.SceneManagement;

public class Player : MonoBehaviour
{
    public static Player instance;

    private Health health;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        health = GetComponent<Health>();

        // Ensure HealthUI is present (automatically hides its OnGUI when GameHUD Canvas exists)
        if (GetComponent<HealthUI>() == null)
            gameObject.AddComponent<HealthUI>();

        // Ensure PlayerAnimator is present to drive animation parameters
        if (GetComponent<PlayerAnimator>() == null)
            gameObject.AddComponent<PlayerAnimator>();

        // Ensure WeaponSystem is present for Sword + Bow + Power-Ups
        if (GetComponent<WeaponSystem>() == null)
            gameObject.AddComponent<WeaponSystem>();
    }

    private void Start()
    {
        if (health != null)
        {
            health.OnDied.AddListener(OnPlayerDeath);
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (GameManager.Instance != null && GameManager.Instance.IsMenuScene(scene.name))
        {
            gameObject.SetActive(false);
            return;
        }

        // If GameManager is handling a respawn, let it control positioning
        if (GameManager.Instance != null && GameManager.Instance.IsPendingRespawn)
            return;

        // If there is an active checkpoint in this scene, GameManager handles positioning
        if (GameManager.Instance != null && GameManager.Instance.HasCheckpoint && GameManager.Instance.LastCheckpointScene == scene.name)
            return;

        SpawnPoint spawnPoint = FindAnyObjectByType<SpawnPoint>();
        if (spawnPoint != null)
        {
            transform.position = spawnPoint.transform.position;
        }
    }

    private void OnPlayerDeath()
    {
        PlayerController controller = GetComponent<PlayerController>();
        if (controller != null) controller.enabled = false;

        PlayerCombat combat = GetComponent<PlayerCombat>();
        if (combat != null) combat.enabled = false;

        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null) animator.SetTrigger("Death");

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPlayerDeath();
        }
    }
}
