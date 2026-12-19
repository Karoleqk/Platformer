using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton GameManager — persists across scenes.
/// Manages checkpoints, player death/respawn, level progression (4 locations x 5 levels),
/// persistent weapon/power-up unlocks, pause state, boss tracking, and victory flow.
/// </summary>
public class GameManager : MonoBehaviour
{
    public const string MAIN_MENU_SCENE = "MainMenu";
    public const string ENTRY_SCENE = "Entry";
    public const string PREF_UNLOCKED_INDEX = "Platformer_UnlockedLevelIndex";
    public const string PREF_COMPLETED_LEVELS = "Platformer_CompletedLevels";

    public static readonly string[] AllLevelScenes = new string[]
    {
        // Location 1: Zamek Świń
        "Level1_1", "Level1_2", "Level1_3", "Level1_4", "Level1_5",
        // Location 2: Ciemny Las / Bagna
        "Level2_1", "Level2_2", "Level2_3", "Level2_4", "Level2_5",
        // Location 3: Lodowa Jaskinia
        "Level3_1", "Level3_2", "Level3_3", "Level3_4", "Level3_5",
        // Location 4: Wulkaniczna Twierdza
        "Level4_1", "Level4_2", "Level4_3", "Level4_4", "Level4_5",
    };

    public static readonly string[] LocationNames = new string[]
    {
        "Lokacja 1: Zamek Świń",
        "Lokacja 2: Ciemny Las",
        "Lokacja 3: Lodowa Jaskinia",
        "Lokacja 4: Wulkaniczna Twierdza"
    };

    private static GameManager instance;

    public static GameManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<GameManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("GameManager (Auto-Generated)");
                    instance = go.AddComponent<GameManager>();
                }
            }
            return instance;
        }
    }

    [Header("Performance")]
    [SerializeField] private bool useVSync = true;
    [SerializeField, Range(60, 240)] private int targetFPS = 144;

    [Header("Respawn Settings")]
    [SerializeField] private float respawnDelay = 1.4f;

    [Header("Player Prefab (Optional Fallback)")]
    [SerializeField] private GameObject playerPrefab;

    private Vector3 lastCheckpointPosition;
    private string lastCheckpointScene;
    private bool hasCheckpoint = false;
    private bool pendingRespawn = false;

    // Persistent progression
    private bool isPaused = false;
    private bool isVictory = false;
    private bool bowUnlocked = false;
    private bool greatswordUnlocked = false;
    private int bonusDamage = 0;
    private int totalDeaths = 0;
    private int unlockedLevelIndex = 0; // Index into AllLevelScenes (0 = Level1_1)
    private int playerLevel = 1;
    private int playerXP = 0;
    private int xpToNextLevel = 100;

    // Anti-exploit snapshot (restored on death/respawn so dying can't farm XP/HP/DMG!)
    private struct StateSnapshot
    {
        public int level;
        public int xp;
        public int xpToNext;
        public int bonusDamage;
        public bool bowUnlocked;
        public bool greatswordUnlocked;
        public int maxHealth;
        public HashSet<string> collectedPickups;
        public HashSet<string> defeatedEnemies;
        public bool valid;
    }

    private StateSnapshot levelStartSnapshot;
    private StateSnapshot checkpointSnapshot;
    private HashSet<string> collectedPickups = new HashSet<string>();
    private HashSet<string> defeatedEnemies = new HashSet<string>();
    private HashSet<string> completedLevels = new HashSet<string>();

    // Active boss tracking for HUD
    private string activeBossName = "";
    private Health activeBossHealth;

    public bool IsPendingRespawn => pendingRespawn;
    public bool HasCheckpoint => hasCheckpoint;
    public Vector3 LastCheckpointPosition => lastCheckpointPosition;
    public string LastCheckpointScene => lastCheckpointScene;
    public bool IsPaused => isPaused;
    public bool IsVictory => isVictory;
    public bool IsBowUnlocked => bowUnlocked;
    public bool IsGreatswordUnlocked => greatswordUnlocked;
    public int BonusDamage => bonusDamage;
    public int TotalDeaths => totalDeaths;
    public int UnlockedLevelIndex => unlockedLevelIndex;
    public int PlayerLevel => playerLevel;
    public int PlayerXP => playerXP;
    public int XPToNextLevel => xpToNextLevel;
    public string ActiveBossName => activeBossName;
    public Health ActiveBossHealth => activeBossHealth;

    public event Action<bool> OnPauseChanged;
    public event Action OnVictoryTriggered;
    public event Action<string, Health> OnBossChanged;
    public event Action OnProgressionChanged;
    public event Action<int, int, int> OnXPChanged; // level, xp, xpToNext

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        // Smooth frame pacing: VSync matches monitor Hz (or high 144 FPS cap if VSync disabled)
        QualitySettings.vSyncCount = useVSync ? 1 : 0;
        Application.targetFrameRate = targetFPS;

        unlockedLevelIndex = PlayerPrefs.GetInt(PREF_UNLOCKED_INDEX, 0);
        LoadCompletedLevels();

        if (playerPrefab == null)
        {
            playerPrefab = Resources.Load<GameObject>("Player");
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

    public bool IsMenuScene(string sceneName)
    {
        return sceneName == MAIN_MENU_SCENE;
    }

    public int GetLevelIndex(string sceneName)
    {
        for (int i = 0; i < AllLevelScenes.Length; i++)
        {
            if (AllLevelScenes[i] == sceneName) return i;
        }
        return -1;
    }

    public string GetNextSceneName(string currentScene)
    {
        int idx = GetLevelIndex(currentScene);
        if (idx >= 0 && idx < AllLevelScenes.Length - 1)
            return AllLevelScenes[idx + 1];
        return "";
    }

    public string GetDisplayLocationName(string sceneName)
    {
        if (sceneName == ENTRY_SCENE) return "Prolog: Przed Zamkiem";
        if (sceneName == MAIN_MENU_SCENE) return "Menu Główne";

        int idx = GetLevelIndex(sceneName);
        if (idx >= 0)
        {
            int loc = idx / 5;
            int lvl = (idx % 5) + 1;
            string locTitle = loc < LocationNames.Length ? LocationNames[loc] : $"Lokacja {loc + 1}";
            string bossTag = (lvl == 5) ? " [BOSS]" : "";
            return $"{locTitle} — Poziom {lvl}/5{bossTag}";
        }
        return sceneName;
    }

    // ─── PROGRESSION & WEAPON UNLOCKS ─────────────────────────────

    public void UnlockBow()
    {
        bowUnlocked = true;
        if (Player.instance != null)
        {
            WeaponSystem ws = Player.instance.GetComponent<WeaponSystem>();
            if (ws != null) ws.UnlockBow(true);
        }
        OnProgressionChanged?.Invoke();
    }

    public void UnlockGreatsword()
    {
        greatswordUnlocked = true;
        if (Player.instance != null)
        {
            WeaponSystem ws = Player.instance.GetComponent<WeaponSystem>();
            if (ws != null) ws.UnlockGreatsword(true);
        }
        OnProgressionChanged?.Invoke();
    }

    public bool IsPickupCollected(string id)
    {
        return !string.IsNullOrEmpty(id) && collectedPickups.Contains(id);
    }

    public void MarkPickupCollected(string id)
    {
        if (!string.IsNullOrEmpty(id))
            collectedPickups.Add(id);
    }

    public bool IsEnemyDefeated(string id)
    {
        return !string.IsNullOrEmpty(id) && defeatedEnemies.Contains(id);
    }

    public void MarkEnemyDefeated(string id)
    {
        if (!string.IsNullOrEmpty(id))
            defeatedEnemies.Add(id);
    }

    private StateSnapshot CaptureSnapshot()
    {
        int maxHp = 5;
        if (Player.instance != null)
        {
            Health h = Player.instance.GetComponent<Health>();
            if (h != null) maxHp = h.MaxHealth;
        }

        return new StateSnapshot
        {
            level = playerLevel,
            xp = playerXP,
            xpToNext = xpToNextLevel,
            bonusDamage = bonusDamage,
            bowUnlocked = bowUnlocked,
            greatswordUnlocked = greatswordUnlocked,
            maxHealth = maxHp,
            collectedPickups = new HashSet<string>(collectedPickups),
            defeatedEnemies = new HashSet<string>(defeatedEnemies),
            valid = true
        };
    }

    private void ApplySnapshot(StateSnapshot snap, Player player)
    {
        if (!snap.valid) return;

        playerLevel = snap.level;
        playerXP = snap.xp;
        xpToNextLevel = snap.xpToNext;
        bonusDamage = snap.bonusDamage;
        bowUnlocked = snap.bowUnlocked;
        greatswordUnlocked = snap.greatswordUnlocked;
        collectedPickups = snap.collectedPickups != null
            ? new HashSet<string>(snap.collectedPickups)
            : new HashSet<string>();
        defeatedEnemies = snap.defeatedEnemies != null
            ? new HashSet<string>(snap.defeatedEnemies)
            : new HashSet<string>();

        if (player != null)
        {
            Health h = player.GetComponent<Health>();
            if (h != null) h.SetMaxHealth(snap.maxHealth, true);

            WeaponSystem ws = player.GetComponent<WeaponSystem>();
            if (ws != null)
            {
                ws.SyncFromGameManager(bowUnlocked, greatswordUnlocked, bonusDamage);
                ws.RefillArrows();
            }
        }

        OnXPChanged?.Invoke(playerLevel, playerXP, xpToNextLevel);
        OnProgressionChanged?.Invoke();
    }

    public void AddBonusDamage(int amount)
    {
        bonusDamage += amount;
        if (Player.instance != null)
        {
            WeaponSystem ws = Player.instance.GetComponent<WeaponSystem>();
            if (ws != null) ws.SetBonusDamage(bonusDamage);
        }
        OnProgressionChanged?.Invoke();
    }

    public void AddXP(int amount)
    {
        if (amount <= 0) return;
        playerXP += amount;

        while (playerXP >= xpToNextLevel)
        {
            playerXP -= xpToNextLevel;
            playerLevel++;
            xpToNextLevel = 100 + (playerLevel - 1) * 40;

            bool grantDamage = (playerLevel % 2 == 0);
            string rewardMsg;
            if (grantDamage)
            {
                AddBonusDamage(1);
                rewardMsg = $"AWANS! POZIOM {playerLevel}  (+1 DMG)";
            }
            else
            {
                if (Player.instance != null)
                {
                    Health h = Player.instance.GetComponent<Health>();
                    if (h != null) h.IncreaseMaxHealth(1, true);
                }
                rewardMsg = $"AWANS! POZIOM {playerLevel}  (+1 MAX HP)";
            }

            if (Player.instance != null)
                HitEffect.SpawnBurst(Player.instance.transform.position, new Color(1f, 0.88f, 0.25f), 16, 6f, 0.6f);

            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowNotification(rewardMsg, 3.2f);
        }

        OnXPChanged?.Invoke(playerLevel, playerXP, xpToNextLevel);
    }

    public void UnlockLevelBySceneName(string sceneName)
    {
        int idx = GetLevelIndex(sceneName);
        if (idx > unlockedLevelIndex)
        {
            unlockedLevelIndex = idx;
            PlayerPrefs.SetInt(PREF_UNLOCKED_INDEX, unlockedLevelIndex);
            PlayerPrefs.Save();
        }
    }

    public void UnlockAllLevels()
    {
        unlockedLevelIndex = AllLevelScenes.Length - 1;
        PlayerPrefs.SetInt(PREF_UNLOCKED_INDEX, unlockedLevelIndex);
        PlayerPrefs.Save();
    }

    public bool IsLevelCompleted(string sceneName)
    {
        return !string.IsNullOrEmpty(sceneName) && completedLevels.Contains(sceneName);
    }

    public int GetCompletedLevelsCount()
    {
        int count = 0;
        for (int i = 0; i < AllLevelScenes.Length; i++)
            if (completedLevels.Contains(AllLevelScenes[i])) count++;
        return count;
    }

    public void MarkLevelCompleted(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        if (GetLevelIndex(sceneName) < 0) return;
        if (completedLevels.Add(sceneName))
        {
            PlayerPrefs.SetString(PREF_COMPLETED_LEVELS, string.Join(",", completedLevels));
            PlayerPrefs.Save();
        }
    }

    private void LoadCompletedLevels()
    {
        completedLevels.Clear();
        string raw = PlayerPrefs.GetString(PREF_COMPLETED_LEVELS, "");
        if (string.IsNullOrEmpty(raw)) return;
        string[] parts = raw.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            string s = parts[i].Trim();
            if (!string.IsNullOrEmpty(s)) completedLevels.Add(s);
        }
    }

    // ─── BOSS BAR HOOKS ───────────────────────────────────────────

    public void RegisterBoss(string bossName, Health health)
    {
        activeBossName = bossName;
        activeBossHealth = health;
        OnBossChanged?.Invoke(activeBossName, activeBossHealth);
    }

    public void UnregisterBoss(Health health)
    {
        if (activeBossHealth == health || health == null)
        {
            activeBossName = "";
            activeBossHealth = null;
            OnBossChanged?.Invoke("", null);
        }
    }

    // ─── PAUSE & VICTORY ──────────────────────────────────────────

    public void SetPaused(bool paused)
    {
        if (isVictory) return;
        isPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        OnPauseChanged?.Invoke(isPaused);
    }

    public void TogglePause()
    {
        if (IsMenuScene(SceneManager.GetActiveScene().name)) return;
        SetPaused(!isPaused);
    }

    public void TriggerVictory()
    {
        isVictory = true;
        isPaused = false;
        Time.timeScale = 0f;
        MarkLevelCompleted(SceneManager.GetActiveScene().name);
        UnlockAllLevels();
        OnVictoryTriggered?.Invoke();
    }

    // ─── CHECKPOINTS & DEATH ──────────────────────────────────────

    public void SetCheckpoint(Vector3 position, string sceneName)
    {
        lastCheckpointPosition = position;
        lastCheckpointScene = sceneName;
        hasCheckpoint = true;
        // Save exact game state snapshot at checkpoint (no XP/HP/DMG farming on death!)
        checkpointSnapshot = CaptureSnapshot();
    }

    public void OnPlayerDeath()
    {
        totalDeaths++;
        StartCoroutine(RespawnCoroutine());
    }

    private IEnumerator RespawnCoroutine()
    {
        yield return new WaitForSecondsRealtime(respawnDelay);
        Time.timeScale = 1f;
        RespawnPlayer();
    }

    private void RespawnPlayer()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        string targetScene = hasCheckpoint && lastCheckpointScene == currentScene
            ? lastCheckpointScene
            : currentScene;

        pendingRespawn = true;
        SceneManager.LoadScene(targetScene);
    }

    // ─── SCENE LOADING ────────────────────────────────────────────

    public void StartNewGame()
    {
        Time.timeScale = 1f;
        isPaused = false;
        OnPauseChanged?.Invoke(false);
        isVictory = false;
        hasCheckpoint = false;
        lastCheckpointScene = "";
        bowUnlocked = false;
        greatswordUnlocked = false;
        bonusDamage = 0;
        playerLevel = 1;
        playerXP = 0;
        xpToNextLevel = 100;
        totalDeaths = 0;
        activeBossName = "";
        activeBossHealth = null;
        collectedPickups.Clear();
        defeatedEnemies.Clear();
        levelStartSnapshot = default;
        checkpointSnapshot = default;
        EnemyTracker.Clear();
        OnXPChanged?.Invoke(playerLevel, playerXP, xpToNextLevel);

        if (Player.instance != null)
        {
            Destroy(Player.instance.gameObject);
            Player.instance = null;
        }

        // Start from Entry prologue if available, else Level1_1
        LoadLevel(ENTRY_SCENE);
    }

    public void LoadLevel(string sceneName)
    {
        Time.timeScale = 1f;
        isPaused = false;
        OnPauseChanged?.Invoke(false);
        isVictory = false;
        pendingRespawn = false;

        // Clear checkpoint when moving to a different scene!
        if (lastCheckpointScene != sceneName)
        {
            hasCheckpoint = false;
            lastCheckpointScene = "";
            checkpointSnapshot = default;
        }

        activeBossName = "";
        activeBossHealth = null;
        OnBossChanged?.Invoke("", null);
        EnemyTracker.Clear();

        UnlockLevelBySceneName(sceneName);

        // Grant weapons automatically if player jumped ahead via Level Select
        int lvlIdx = GetLevelIndex(sceneName);
        if (lvlIdx >= 2 && !bowUnlocked) bowUnlocked = true;
        if (lvlIdx >= 10 && !greatswordUnlocked) greatswordUnlocked = true;

        // Snapshot player state entering this new level
        levelStartSnapshot = CaptureSnapshot();

        SceneManager.LoadScene(sceneName);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        isPaused = false;
        OnPauseChanged?.Invoke(false);
        isVictory = false;
        hasCheckpoint = false;
        lastCheckpointScene = "";
        checkpointSnapshot = default;
        activeBossName = "";
        activeBossHealth = null;
        OnBossChanged?.Invoke("", null);
        EnemyTracker.Clear();
        SceneManager.LoadScene(MAIN_MENU_SCENE);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        isPaused = false;
        OnPauseChanged?.Invoke(false);
        isVictory = false;
        string currentScene = SceneManager.GetActiveScene().name;
        hasCheckpoint = false;
        lastCheckpointScene = "";
        checkpointSnapshot = default;
        activeBossName = "";
        activeBossHealth = null;
        OnBossChanged?.Invoke("", null);
        EnemyTracker.Clear();

        if (levelStartSnapshot.valid)
        {
            ApplySnapshot(levelStartSnapshot, Player.instance);
        }
        else if (Player.instance != null)
        {
            Health h = Player.instance.GetComponent<Health>();
            if (h != null) h.ResetHealth();
        }

        SceneManager.LoadScene(currentScene);
    }

    public void ClearCheckpoints()
    {
        hasCheckpoint = false;
        lastCheckpointScene = "";
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;
        isPaused = false;
        OnBossChanged?.Invoke(activeBossName, activeBossHealth);

        if (IsMenuScene(scene.name))
        {
            if (Player.instance != null)
                Player.instance.gameObject.SetActive(false);
            return;
        }

        // CRITICAL: Restore snapshot data (collectedPickups, defeatedEnemies, stats, unlocks)
        // SYNCHRONOUSLY before ANY PickupItem.Start() or EnemyAI.Start() runs on Frame 0!
        if (pendingRespawn)
        {
            if (hasCheckpoint && lastCheckpointScene == scene.name && checkpointSnapshot.valid)
                ApplySnapshot(checkpointSnapshot, Player.instance);
            else if (levelStartSnapshot.valid)
                ApplySnapshot(levelStartSnapshot, Player.instance);
        }

        // Gameplay scene: ensure player exists (even when loading LevelX_Y directly from MainMenu!)
        StartCoroutine(EnsurePlayerAndPositionCoroutine(scene));
    }

    private IEnumerator EnsurePlayerAndPositionCoroutine(Scene scene)
    {
        yield return null;

        Player player = FindAnyObjectByType<Player>(FindObjectsInactive.Include);
        if (player == null && playerPrefab != null)
        {
            GameObject spawned = Instantiate(playerPrefab);
            player = spawned.GetComponent<Player>();
        }

        if (player != null)
        {
            player.gameObject.SetActive(true);

            // Sync persistent upgrades
            WeaponSystem ws = player.GetComponent<WeaponSystem>();
            if (ws != null)
            {
                ws.SyncFromGameManager(bowUnlocked, greatswordUnlocked, bonusDamage);
            }

            // Position at checkpoint (if respawning in same scene) or SpawnPoint
            if (pendingRespawn && hasCheckpoint && lastCheckpointScene == scene.name)
            {
                player.transform.position = lastCheckpointPosition;
            }
            else
            {
                SpawnPoint spawn = FindAnyObjectByType<SpawnPoint>();
                if (spawn != null)
                    player.transform.position = spawn.transform.position;
            }

            if (pendingRespawn)
            {
                pendingRespawn = false;

                // Restore exact snapshot from checkpoint (or level start) -> blocks death-farming exploit!
                if (hasCheckpoint && lastCheckpointScene == scene.name && checkpointSnapshot.valid)
                    ApplySnapshot(checkpointSnapshot, player);
                else if (levelStartSnapshot.valid)
                    ApplySnapshot(levelStartSnapshot, player);

                Health playerHealth = player.GetComponent<Health>();
                if (playerHealth != null) playerHealth.ResetHealth();

                PlayerController controller = player.GetComponent<PlayerController>();
                if (controller != null) controller.enabled = true;

                PlayerCombat combat = player.GetComponent<PlayerCombat>();
                if (combat != null) combat.enabled = true;

                PlayerAnimator animator = player.GetComponent<PlayerAnimator>();
                if (animator != null) animator.ResetAnimationState();

                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.bodyType = RigidbodyType2D.Dynamic;
                }

                Collider2D col = player.GetComponent<Collider2D>();
                if (col != null) col.enabled = true;
            }
            else
            {
                // Make sure physics velocity is clean on scene enter
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
        }

        // Ensure a working camera exists
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camGo = new GameObject("Main Camera (Auto)");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.14f, 1f);
            camGo.AddComponent<AudioListener>();
        }

        // Attach SimpleCameraFollow if there is no Cinemachine brain actively driving it
        Behaviour brain = cam.GetComponent("CinemachineBrain") as Behaviour;
        bool hasCinemachine = brain != null && GameObject.Find("FollowPlayerCAM") != null;
        if (brain != null) brain.enabled = hasCinemachine;

        SimpleCameraFollow follow = cam.GetComponent<SimpleCameraFollow>();
        if (!hasCinemachine)
        {
            if (follow == null) follow = cam.gameObject.AddComponent<SimpleCameraFollow>();
            follow.enabled = true;
            follow.SnapToTarget();
        }
        else if (follow != null)
        {
            follow.enabled = false;
        }
    }
}
