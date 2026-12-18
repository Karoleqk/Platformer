using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

/// <summary>
/// Persistent Canvas/UGUI HUD covering all gameplay UI:
/// - Hearts + HP Bar
/// - Active Weapon badge (Sword / Bow) + Power-Up Bonus DMG
/// - Current Location/Level label + Remaining Enemies counter
/// - Boss Health Bar (auto-appears during boss encounters)
/// - Notification banner (checkpoints, pickups, doors)
/// - Interact prompt ([E] Następny poziom)
/// - Game Over overlay
/// - Victory Screen overlay (after defeating final boss)
/// Automatically builds a clean Canvas hierarchy if not manually wired in Inspector.
/// </summary>
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    private Canvas canvas;
    private GameObject gameplayGroup;
    private Font uiFont;

    // Health UI
    private readonly List<Image> heartImages = new List<Image>();
    private Transform heartsContainer;
    private Image hpFill;
    private Text hpLabel;
    private Sprite fullHeartSprite;
    private Sprite emptyHeartSprite;
    private Sprite whiteBarSprite;

    // Weapon & XP UI
    private Text weaponText;
    private Text bonusDmgText;
    private Image weaponFrame;
    private Image xpFill;
    private Text xpLabel;

    // Level & Enemies UI
    private Text levelLabel;
    private Text enemyCountLabel;

    // Boss bar UI
    private GameObject bossPanel;
    private Text bossNameText;
    private Image bossFill;
    private Health currentBossHealth;

    // Notifications & prompts
    private GameObject notifPanel;
    private Text notifText;
    private float notifTimer = 0f;

    private GameObject promptPanel;
    private Text promptText;

    // Overlays
    private GameObject gameOverPanel;
    private GameObject victoryPanel;
    private Text victoryStatsText;

    // Player bindings
    private Health playerHealth;
    private WeaponSystem playerWeapons;
    private int lastMaxHearts = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        uiFont = GetDefaultFont();
        fullHeartSprite = CreateHeartSprite(new Color(0.95f, 0.2f, 0.26f), new Color(0.15f, 0.05f, 0.08f));
        emptyHeartSprite = CreateHeartSprite(new Color(0.28f, 0.26f, 0.3f, 0.8f), new Color(0.1f, 0.1f, 0.12f));
        whiteBarSprite = CreateSolidSprite(Color.white);

        EnsureEventSystem();
        BuildCanvasHierarchy();

        if (GetComponent<PauseMenuUI>() == null)
        {
            gameObject.AddComponent<PauseMenuUI>();
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnemyTracker.OnEnemyCountChanged += UpdateEnemyCount;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnBossChanged += OnBossChanged;
            GameManager.Instance.OnVictoryTriggered += ShowVictoryScreen;
            GameManager.Instance.OnXPChanged += OnXPChanged;
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        EnemyTracker.OnEnemyCountChanged -= UpdateEnemyCount;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnBossChanged -= OnBossChanged;
            GameManager.Instance.OnVictoryTriggered -= ShowVictoryScreen;
            GameManager.Instance.OnXPChanged -= OnXPChanged;
        }
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnBossChanged -= OnBossChanged;
            GameManager.Instance.OnBossChanged += OnBossChanged;
            GameManager.Instance.OnVictoryTriggered -= ShowVictoryScreen;
            GameManager.Instance.OnVictoryTriggered += ShowVictoryScreen;
            GameManager.Instance.OnXPChanged -= OnXPChanged;
            GameManager.Instance.OnXPChanged += OnXPChanged;
            OnXPChanged(GameManager.Instance.PlayerLevel, GameManager.Instance.PlayerXP, GameManager.Instance.XPToNextLevel);
        }

        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureEventSystem();
        bool inMenu = GameManager.Instance != null && GameManager.Instance.IsMenuScene(scene.name);

        if (gameplayGroup != null) gameplayGroup.SetActive(!inMenu);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        SetInteractPrompt("");

        if (!inMenu && levelLabel != null)
        {
            levelLabel.text = GameManager.Instance != null
                ? GameManager.Instance.GetDisplayLocationName(scene.name)
                : scene.name;
        }

        UpdateEnemyCount(EnemyTracker.AliveCount);
        RebindPlayer();
    }

    private void Update()
    {
        bool inMenu = GameManager.Instance != null && GameManager.Instance.IsMenuScene(SceneManager.GetActiveScene().name);
        if (inMenu) return;

        if (playerHealth == null || playerWeapons == null)
        {
            RebindPlayer();
        }

        // Notification fade timer (uses unscaled time so it stays crisp)
        if (notifTimer > 0f)
        {
            notifTimer -= Time.unscaledDeltaTime;
            if (notifTimer <= 0f && notifPanel != null)
                notifPanel.SetActive(false);
        }

        // Boss bar live sync & update (failsafe in case event fired before HUD subscribed)
        if (GameManager.Instance != null && currentBossHealth != GameManager.Instance.ActiveBossHealth)
        {
            OnBossChanged(GameManager.Instance.ActiveBossName, GameManager.Instance.ActiveBossHealth);
        }
        if (currentBossHealth != null && bossPanel != null && bossPanel.activeSelf)
        {
            float pct = currentBossHealth.MaxHealth > 0
                ? (float)currentBossHealth.CurrentHealth / currentBossHealth.MaxHealth
                : 0f;
            if (bossFill != null) bossFill.fillAmount = Mathf.Clamp01(pct);
            if (bossNameText != null && GameManager.Instance != null)
                bossNameText.text = $"{GameManager.Instance.ActiveBossName.ToUpperInvariant()}  ({currentBossHealth.CurrentHealth} / {currentBossHealth.MaxHealth})";
        }

        // Game Over visibility
        if (playerHealth != null && gameOverPanel != null)
        {
            bool dead = !playerHealth.IsAlive && (GameManager.Instance == null || !GameManager.Instance.IsVictory);
            if (gameOverPanel.activeSelf != dead)
                gameOverPanel.SetActive(dead);
        }

        // Safety keep enemy counter accurate
        if (enemyCountLabel != null)
        {
            UpdateEnemyCount(EnemyTracker.AliveCount);
        }
    }

    private void RebindPlayer()
    {
        Player p = Player.instance != null ? Player.instance : FindAnyObjectByType<Player>();
        if (p == null) return;

        Health h = p.GetComponent<Health>();
        if (h != null && h != playerHealth)
        {
            if (playerHealth != null) playerHealth.OnHealthChanged.RemoveListener(OnHealthChanged);
            playerHealth = h;
            playerHealth.OnHealthChanged.AddListener(OnHealthChanged);
            OnHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }

        WeaponSystem ws = p.GetComponent<WeaponSystem>();
        if (ws != null && ws != playerWeapons)
        {
            if (playerWeapons != null) playerWeapons.OnWeaponStateChanged -= OnWeaponChanged;
            playerWeapons = ws;
            playerWeapons.OnWeaponStateChanged += OnWeaponChanged;
            OnWeaponChanged(ws.CurrentWeapon, ws.IsBowUnlocked, ws.IsGreatswordUnlocked, ws.BonusDamage);
        }
    }

    private void OnHealthChanged(int current, int max)
    {
        if (heartsContainer != null && lastMaxHearts != max)
        {
            lastMaxHearts = max;
            foreach (var img in heartImages)
                if (img != null) Destroy(img.gameObject);
            heartImages.Clear();

            for (int i = 0; i < max; i++)
            {
                GameObject hGo = new GameObject($"Heart_{i}", typeof(RectTransform), typeof(Image));
                hGo.transform.SetParent(heartsContainer, false);
                RectTransform rt = hGo.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(28, 26);
                Image img = hGo.GetComponent<Image>();
                img.preserveAspect = true;
                heartImages.Add(img);
            }
        }

        for (int i = 0; i < heartImages.Count; i++)
        {
            if (heartImages[i] != null)
                heartImages[i].sprite = (i < current) ? fullHeartSprite : emptyHeartSprite;
        }

        float pct = max > 0 ? (float)current / max : 0f;
        if (hpFill != null) hpFill.fillAmount = Mathf.Clamp01(pct);
        if (hpLabel != null) hpLabel.text = $"{current} / {max} HP";
    }

    private void OnWeaponChanged(WeaponSystem.WeaponType weapon, bool bowUnlocked, bool greatswordUnlocked, int bonusDmg)
    {
        string keysHint = (bowUnlocked || greatswordUnlocked)
            ? (greatswordUnlocked ? "  [1/2/3/Q]" : "  [1/2/Q]")
            : "";

        if (weaponText != null)
        {
            if (weapon == WeaponSystem.WeaponType.Sword)
            {
                weaponText.text = $"Broń: MIECZ{keysHint}";
            }
            else if (weapon == WeaponSystem.WeaponType.Greatsword)
            {
                weaponText.text = $"Broń: WIELKI MIECZ{keysHint}";
            }
            else
            {
                int cur = playerWeapons != null ? playerWeapons.CurrentArrows : 6;
                int max = playerWeapons != null ? playerWeapons.MaxArrows : 6;
                string dots = new string('●', cur) + new string('○', Mathf.Max(0, max - cur));
                weaponText.text = $"ŁUK  {dots}{keysHint}";
            }
        }

        if (weaponFrame != null)
        {
            weaponFrame.color = weapon switch
            {
                WeaponSystem.WeaponType.Bow => new Color(0.18f, 0.34f, 0.45f, 0.92f),
                WeaponSystem.WeaponType.Greatsword => new Color(0.42f, 0.22f, 0.12f, 0.92f),
                _ => new Color(0.22f, 0.17f, 0.14f, 0.92f)
            };
        }

        if (bonusDmgText != null)
        {
            int swordDmg = 1 + bonusDmg;
            int bowDmg = 1 + (bonusDmg / 2);
            int gsDmg = 2 + bonusDmg;

            if (greatswordUnlocked && bowUnlocked)
                bonusDmgText.text = $"Miecz: {swordDmg} | Łuk: {bowDmg} | Wielki: {gsDmg}";
            else if (bowUnlocked)
                bonusDmgText.text = $"Miecz: {swordDmg} DMG  |  Łuk: {bowDmg} DMG";
            else if (greatswordUnlocked)
                bonusDmgText.text = $"Miecz: {swordDmg} DMG  |  Wielki: {gsDmg} DMG";
            else
                bonusDmgText.text = $"Siła: {swordDmg} DMG";
        }
    }

    private void OnXPChanged(int level, int xp, int xpToNext)
    {
        if (xpFill != null)
            xpFill.fillAmount = xpToNext > 0 ? Mathf.Clamp01((float)xp / xpToNext) : 0f;
        if (xpLabel != null)
            xpLabel.text = $"LVL {level}  •  XP {xp}/{xpToNext}";
    }

    private void UpdateEnemyCount(int count)
    {
        if (enemyCountLabel == null) return;
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == GameManager.ENTRY_SCENE)
        {
            enemyCountLabel.text = "Wejdź do zamku [E]";
            enemyCountLabel.color = new Color(0.95f, 0.85f, 0.45f);
            return;
        }

        if (count > 0)
        {
            enemyCountLabel.text = $"Wrogowie: {count}";
            enemyCountLabel.color = new Color(1f, 0.55f, 0.45f);
        }
        else
        {
            enemyCountLabel.text = "DRZWI OTWARTE!";
            enemyCountLabel.color = new Color(0.4f, 1f, 0.55f);
        }
    }

    private void OnBossChanged(string bossName, Health bossHealth)
    {
        currentBossHealth = bossHealth;
        if (bossPanel == null) return;

        bool active = bossHealth != null && bossHealth.IsAlive && !string.IsNullOrEmpty(bossName);
        bossPanel.SetActive(active);
        if (active && bossNameText != null)
        {
            bossNameText.text = bossName.ToUpperInvariant();
        }
    }

    public void ShowNotification(string message, float duration = 2.5f)
    {
        if (notifPanel == null || notifText == null) return;
        notifText.text = message;
        notifTimer = duration;
        notifPanel.SetActive(true);
    }

    public void SetInteractPrompt(string text)
    {
        if (promptPanel == null || promptText == null) return;
        if (string.IsNullOrEmpty(text))
        {
            promptPanel.SetActive(false);
        }
        else
        {
            promptText.text = text;
            promptPanel.SetActive(true);
        }
    }

    public void ShowVictoryScreen()
    {
        if (victoryPanel == null) return;
        if (bossPanel != null) bossPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        int deaths = GameManager.Instance != null ? GameManager.Instance.TotalDeaths : 0;
        int dmg = GameManager.Instance != null ? 1 + GameManager.Instance.BonusDamage : 1;
        if (victoryStatsText != null)
        {
            victoryStatsText.text =
                "Ukończyłeś wszystkie 4 lokacje (20 poziomów)\n" +
                "i pokonałeś finałowego bossa — Władcę Popiołów!\n\n" +
                $"Moc ataku: {dmg} DMG   |   Liczba śmierci: {deaths}";
        }

        victoryPanel.SetActive(true);
    }

    public Canvas GetCanvas() => canvas;

    // ─── CANVAS CONSTRUCTION ──────────────────────────────────────

    private void BuildCanvasHierarchy()
    {
        GameObject canvasGo = new GameObject("GameHUD_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        gameplayGroup = CreatePanel("GameplayHUD", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);

        // Top-Left: Hearts + HP Bar + XP Bar + Weapon Badge
        GameObject topLeft = CreatePanel("TopLeft", gameplayGroup.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -20), new Vector2(310, 156), new Color(0.06f, 0.06f, 0.1f, 0.78f));
        RectTransform tlRt = topLeft.GetComponent<RectTransform>();
        tlRt.pivot = new Vector2(0, 1);
        AddOutline(topLeft, new Color(0.85f, 0.68f, 0.28f, 0.9f));

        GameObject hcGo = new GameObject("Hearts", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        hcGo.transform.SetParent(topLeft.transform, false);
        RectTransform hcRt = hcGo.GetComponent<RectTransform>();
        hcRt.anchorMin = new Vector2(0, 1);
        hcRt.anchorMax = new Vector2(1, 1);
        hcRt.pivot = new Vector2(0, 1);
        hcRt.anchoredPosition = new Vector2(12, -10);
        hcRt.sizeDelta = new Vector2(-24, 30);
        HorizontalLayoutGroup hlg = hcGo.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 6;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        heartsContainer = hcGo.transform;

        // HP Bar
        GameObject barBg = CreatePanel("HPBarBg", topLeft.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(12, -46), new Vector2(-24, 22), new Color(0.15f, 0.08f, 0.08f, 1f));
        barBg.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1);
        barBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -46);
        AddOutline(barBg, new Color(0.75f, 0.6f, 0.25f, 0.9f));

        GameObject fillGo = CreatePanel("HPFill", barBg.transform, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-4, -4), new Color(0.88f, 0.18f, 0.22f, 1f));
        hpFill = fillGo.GetComponent<Image>();
        hpFill.sprite = whiteBarSprite; // REQUIRED for Image.Type.Filled to actually animate fillAmount!
        hpFill.type = Image.Type.Filled;
        hpFill.fillMethod = Image.FillMethod.Horizontal;
        hpFill.fillOrigin = 0;

        hpLabel = CreateText("HPLabel", barBg.transform, "5 / 5 HP", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        StretchFull(hpLabel.rectTransform);

        // XP Bar
        GameObject xpBg = CreatePanel("XPBarBg", topLeft.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -72), new Vector2(-24, 18), new Color(0.08f, 0.1f, 0.18f, 1f));
        xpBg.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1);
        AddOutline(xpBg, new Color(0.35f, 0.7f, 0.95f, 0.85f));
        GameObject xpFillGo = CreatePanel("XPFill", xpBg.transform, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-4, -4), new Color(0.28f, 0.78f, 1f, 1f));
        xpFill = xpFillGo.GetComponent<Image>();
        xpFill.sprite = whiteBarSprite;
        xpFill.type = Image.Type.Filled;
        xpFill.fillMethod = Image.FillMethod.Horizontal;
        xpFill.fillAmount = 0f;
        xpLabel = CreateText("XPLabel", xpBg.transform, "LVL 1  •  XP 0/100", 11, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        StretchFull(xpLabel.rectTransform);

        // Weapon Row
        GameObject wRow = CreatePanel("WeaponBox", topLeft.transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(12, 10), new Vector2(-24, 42), new Color(0.22f, 0.17f, 0.14f, 0.9f));
        wRow.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0);
        wRow.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 10);
        weaponFrame = wRow.GetComponent<Image>();
        AddOutline(wRow, new Color(0.7f, 0.55f, 0.3f, 0.8f));

        weaponText = CreateText("WeaponText", wRow.transform, "Broń: MIECZ", 14, FontStyle.Bold, new Color(1f, 0.92f, 0.72f), TextAnchor.MiddleLeft);
        RectTransform wtRt = weaponText.rectTransform;
        wtRt.anchorMin = new Vector2(0, 0.45f); wtRt.anchorMax = new Vector2(1, 1);
        wtRt.offsetMin = new Vector2(10, 0); wtRt.offsetMax = new Vector2(-10, -2);

        bonusDmgText = CreateText("DmgText", wRow.transform, "Siła: 1 DMG", 12, FontStyle.Normal, new Color(0.85f, 0.9f, 1f), TextAnchor.MiddleLeft);
        RectTransform btRt = bonusDmgText.rectTransform;
        btRt.anchorMin = new Vector2(0, 0); btRt.anchorMax = new Vector2(1, 0.5f);
        btRt.offsetMin = new Vector2(10, 2); btRt.offsetMax = new Vector2(-10, 0);

        // Top-Right: Location/Level & Enemies Counter
        GameObject topRight = CreatePanel("TopRight", gameplayGroup.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(310, 68), new Color(0.06f, 0.06f, 0.1f, 0.72f));
        topRight.GetComponent<RectTransform>().pivot = new Vector2(1, 1);
        AddOutline(topRight, new Color(0.85f, 0.68f, 0.28f, 0.9f));

        levelLabel = CreateText("LevelLabel", topRight.transform, "Lokacja 1 — Poziom 1/5", 14, FontStyle.Bold, Color.white, TextAnchor.MiddleRight);
        RectTransform llRt = levelLabel.rectTransform;
        llRt.anchorMin = new Vector2(0, 0.5f); llRt.anchorMax = new Vector2(1, 1);
        llRt.offsetMin = new Vector2(10, 0); llRt.offsetMax = new Vector2(-12, -4);

        enemyCountLabel = CreateText("EnemyCount", topRight.transform, "Wrogowie: 0", 14, FontStyle.Bold, new Color(1f, 0.55f, 0.45f), TextAnchor.MiddleRight);
        RectTransform ecRt = enemyCountLabel.rectTransform;
        ecRt.anchorMin = new Vector2(0, 0); ecRt.anchorMax = new Vector2(1, 0.5f);
        ecRt.offsetMin = new Vector2(10, 4); ecRt.offsetMax = new Vector2(-12, 0);

        // Top-Center: Notification banner
        notifPanel = CreatePanel("NotificationBanner", gameplayGroup.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(460, 42), new Color(0.08f, 0.08f, 0.12f, 0.88f));
        notifPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1);
        AddOutline(notifPanel, new Color(0.35f, 1f, 0.6f, 0.9f));
        notifText = CreateText("NotifText", notifPanel.transform, "", 16, FontStyle.Bold, new Color(0.5f, 1f, 0.72f), TextAnchor.MiddleCenter);
        StretchFull(notifText.rectTransform);
        notifPanel.SetActive(false);

        // Bottom-Center: Boss Bar
        bossPanel = CreatePanel("BossBarPanel", gameplayGroup.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(560, 54), new Color(0.08f, 0.04f, 0.06f, 0.88f));
        bossPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0);
        AddOutline(bossPanel, new Color(0.95f, 0.35f, 0.2f, 0.95f));

        bossNameText = CreateText("BossName", bossPanel.transform, "BOSS", 15, FontStyle.Bold, new Color(1f, 0.85f, 0.45f), TextAnchor.MiddleCenter);
        RectTransform bnRt = bossNameText.rectTransform;
        bnRt.anchorMin = new Vector2(0, 0.5f); bnRt.anchorMax = new Vector2(1, 1);
        bnRt.offsetMin = Vector2.zero; bnRt.offsetMax = Vector2.zero;

        GameObject bBg = CreatePanel("BossFillBg", bossPanel.transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(14, 8), new Vector2(-28, 18), new Color(0.18f, 0.06f, 0.08f, 1f));
        bBg.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0);
        bBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 8);
        GameObject bFillGo = CreatePanel("BossFill", bBg.transform, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-4, -4), new Color(0.95f, 0.22f, 0.12f, 1f));
        bossFill = bFillGo.GetComponent<Image>();
        bossFill.sprite = whiteBarSprite;
        bossFill.type = Image.Type.Filled;
        bossFill.fillMethod = Image.FillMethod.Horizontal;
        bossFill.fillOrigin = 0;
        bossPanel.SetActive(false);

        // Bottom-Center: Interact Prompt
        promptPanel = CreatePanel("InteractPrompt", gameplayGroup.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(360, 34), new Color(0.06f, 0.06f, 0.1f, 0.85f));
        promptPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0);
        AddOutline(promptPanel, new Color(1f, 0.85f, 0.35f, 0.9f));
        promptText = CreateText("PromptText", promptPanel.transform, "[E] Interakcja", 14, FontStyle.Bold, new Color(1f, 0.95f, 0.7f), TextAnchor.MiddleCenter);
        StretchFull(promptText.rectTransform);
        promptPanel.SetActive(false);

        // Subtle controls hint bottom-left
        Text hintText = CreateText("Hint", gameplayGroup.transform, "ESC: Pauza | A/D: Ruch | W/Spacja: Skok | LPM/J: Atak | 1/2/Q: Broń | E: Interakcja", 11, FontStyle.Normal, new Color(1f, 1f, 1f, 0.55f), TextAnchor.LowerLeft);
        RectTransform hr = hintText.rectTransform;
        hr.anchorMin = new Vector2(0, 0); hr.anchorMax = new Vector2(0.5f, 0);
        hr.pivot = new Vector2(0, 0);
        hr.anchoredPosition = new Vector2(14, 6);
        hr.sizeDelta = new Vector2(560, 20);

        // Game Over Overlay
        gameOverPanel = CreatePanel("GameOverPanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.15f, 0.02f, 0.02f, 0.65f));
        Text goTitle = CreateText("GOTitle", gameOverPanel.transform, "GAME OVER", 48, FontStyle.Bold, new Color(1f, 0.25f, 0.22f), TextAnchor.MiddleCenter);
        goTitle.rectTransform.anchoredPosition = new Vector2(0, 24);
        goTitle.rectTransform.sizeDelta = new Vector2(500, 70);
        Text goSub = CreateText("GOSub", gameOverPanel.transform, "Odrodzenie przy ostatnim punkcie kontrolnym...", 18, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
        goSub.rectTransform.anchoredPosition = new Vector2(0, -28);
        goSub.rectTransform.sizeDelta = new Vector2(500, 40);
        gameOverPanel.SetActive(false);

        // Victory Screen Overlay
        victoryPanel = CreatePanel("VictoryPanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.05f, 0.1f, 0.88f));
        GameObject vBox = CreatePanel("VictoryBox", victoryPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 380), new Color(0.1f, 0.1f, 0.16f, 0.96f));
        AddOutline(vBox, new Color(1f, 0.82f, 0.25f, 1f));

        Text vTitle = CreateText("VictoryTitle", vBox.transform, "ZWYCIĘSTWO!", 44, FontStyle.Bold, new Color(1f, 0.85f, 0.28f), TextAnchor.MiddleCenter);
        vTitle.rectTransform.anchoredPosition = new Vector2(0, 118);
        vTitle.rectTransform.sizeDelta = new Vector2(560, 64);

        victoryStatsText = CreateText("VictoryStats", vBox.transform, "", 18, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
        victoryStatsText.rectTransform.anchoredPosition = new Vector2(0, 12);
        victoryStatsText.rectTransform.sizeDelta = new Vector2(540, 120);

        Button playAgainBtn = CreateButton("PlayAgainBtn", vBox.transform, "ZAGRAJ PONOWNIE", new Vector2(-120, -110), new Vector2(210, 48), new Color(0.2f, 0.55f, 0.3f));
        playAgainBtn.onClick.AddListener(() => GameManager.Instance?.StartNewGame());

        Button menuBtn = CreateButton("MenuBtn", vBox.transform, "MENU GŁÓWNE", new Vector2(120, -110), new Vector2(210, 48), new Color(0.35f, 0.28f, 0.5f));
        menuBtn.onClick.AddListener(() => GameManager.Instance?.LoadMainMenu());

        victoryPanel.SetActive(false);
    }

    // ─── STATIC UI FACTORY HELPERS ────────────────────────────────

    public static Font GetDefaultFont()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 16);
        return f;
    }

    public static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        DontDestroyOnLoad(es);
    }

    public static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        Image img = go.GetComponent<Image>();
        img.color = color;
        return go;
    }

    public static Text CreateText(string name, Transform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text txt = go.GetComponent<Text>();
        txt.font = GetDefaultFont();
        txt.text = content;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = alignment;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        return txt;
    }

    public static Button CreateButton(string name, Transform parent, string label, Vector2 anchoredPos, Vector2 size, Color bgColor)
    {
        GameObject go = CreatePanel(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, size, bgColor);
        AddOutline(go, new Color(0.9f, 0.78f, 0.38f, 0.9f));
        Button btn = go.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = bgColor;
        cb.highlightedColor = Color.Lerp(bgColor, Color.white, 0.22f);
        cb.pressedColor = Color.Lerp(bgColor, Color.black, 0.2f);
        btn.colors = cb;

        Text txt = CreateText("Label", go.transform, label, 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        StretchFull(txt.rectTransform);
        return btn;
    }

    public static void AddOutline(GameObject go, Color color)
    {
        Outline o = go.AddComponent<Outline>();
        o.effectColor = color;
        o.effectDistance = new Vector2(2, -2);
    }

    public static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Sprite CreateSolidSprite(Color col)
    {
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.SetPixels(new[] { col, col, col, col });
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
    }

    private static Sprite CreateHeartSprite(Color fill, Color border)
    {
        int w = 11, h = 10;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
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
                tex.SetPixel(x, y, v == 2 ? fill : (v == 1 ? border : Color.clear));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 11f);
    }
}
