using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pause menu toggled by ESC key during gameplay.
/// Always hides cleanly on scene changes and when returning to MainMenu.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    private InputAction pauseAction;
    private GameObject pauseOverlay;
    private GameObject controlsOverlay;

    private void Awake()
    {
        pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
    }

    private void OnEnable()
    {
        pauseAction?.Enable();
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (GameManager.Instance != null)
            GameManager.Instance.OnPauseChanged += OnPauseChanged;
    }

    private void OnDisable()
    {
        pauseAction?.Disable();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (GameManager.Instance != null)
            GameManager.Instance.OnPauseChanged -= OnPauseChanged;
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPauseChanged -= OnPauseChanged;
            GameManager.Instance.OnPauseChanged += OnPauseChanged;
        }

        BuildPauseUI();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Always close pause/controls overlays on any scene transition (fixes ESC menu sticking in MainMenu!)
        if (pauseOverlay != null) pauseOverlay.SetActive(false);
        if (controlsOverlay != null) controlsOverlay.SetActive(false);
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsMenuScene(SceneManager.GetActiveScene().name))
            return;

        if (pauseAction != null && pauseAction.WasPressedThisFrame())
        {
            if (controlsOverlay != null && controlsOverlay.activeSelf)
            {
                controlsOverlay.SetActive(false);
                if (pauseOverlay != null) pauseOverlay.SetActive(true);
                return;
            }
            GameManager.Instance?.TogglePause();
        }
    }

    private void OnPauseChanged(bool paused)
    {
        if (pauseOverlay != null) pauseOverlay.SetActive(paused);
        if (!paused && controlsOverlay != null) controlsOverlay.SetActive(false);
    }

    private void BuildPauseUI()
    {
        GameHUD hud = GetComponent<GameHUD>();
        if (hud == null || hud.GetCanvas() == null) return;
        Transform root = hud.GetCanvas().transform;

        pauseOverlay = GameHUD.CreatePanel("PauseOverlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.06f, 0.72f));
        GameObject box = GameHUD.CreatePanel("PauseBox", pauseOverlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 380), new Color(0.09f, 0.09f, 0.14f, 0.96f));
        GameHUD.AddOutline(box, new Color(0.9f, 0.72f, 0.3f, 1f));

        Text title = GameHUD.CreateText("PauseTitle", box.transform, "PAUZA", 32, FontStyle.Bold, new Color(1f, 0.88f, 0.45f), TextAnchor.MiddleCenter);
        title.rectTransform.anchoredPosition = new Vector2(0, 125);
        title.rectTransform.sizeDelta = new Vector2(300, 50);

        Button resumeBtn = GameHUD.CreateButton("ResumeBtn", box.transform, "WZNÓW GRĘ", new Vector2(0, 55), new Vector2(240, 44), new Color(0.2f, 0.5f, 0.3f));
        resumeBtn.onClick.AddListener(() => GameManager.Instance?.SetPaused(false));

        Button restartBtn = GameHUD.CreateButton("RestartBtn", box.transform, "RESTART POZIOMU", new Vector2(0, -2), new Vector2(240, 44), new Color(0.55f, 0.38f, 0.15f));
        restartBtn.onClick.AddListener(() =>
        {
            if (pauseOverlay != null) pauseOverlay.SetActive(false);
            GameManager.Instance?.RestartLevel();
        });

        Button controlsBtn = GameHUD.CreateButton("ControlsBtn", box.transform, "STEROWANIE", new Vector2(0, -59), new Vector2(240, 44), new Color(0.22f, 0.34f, 0.52f));
        controlsBtn.onClick.AddListener(() =>
        {
            pauseOverlay.SetActive(false);
            controlsOverlay.SetActive(true);
        });

        Button menuBtn = GameHUD.CreateButton("MainMenuBtn", box.transform, "MENU GŁÓWNE", new Vector2(0, -116), new Vector2(240, 44), new Color(0.48f, 0.2f, 0.22f));
        menuBtn.onClick.AddListener(() =>
        {
            if (pauseOverlay != null) pauseOverlay.SetActive(false);
            if (controlsOverlay != null) controlsOverlay.SetActive(false);
            GameManager.Instance?.LoadMainMenu();
        });

        pauseOverlay.SetActive(false);

        controlsOverlay = GameHUD.CreatePanel("ControlsOverlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.06f, 0.8f));
        GameObject cBox = GameHUD.CreatePanel("ControlsBox", controlsOverlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480, 340), new Color(0.09f, 0.09f, 0.14f, 0.96f));
        GameHUD.AddOutline(cBox, new Color(0.9f, 0.72f, 0.3f, 1f));

        Text cTitle = GameHUD.CreateText("CTitle", cBox.transform, "STEROWANIE", 26, FontStyle.Bold, new Color(1f, 0.88f, 0.45f), TextAnchor.MiddleCenter);
        cTitle.rectTransform.anchoredPosition = new Vector2(0, 118);
        cTitle.rectTransform.sizeDelta = new Vector2(400, 40);

        Text cBody = GameHUD.CreateText("CBody", cBox.transform,
            "A / D  lub  ← / →    —  Ruch w lewo / prawo\n" +
            "W / Spacja / ↑       —  Skok\n" +
            "LPM / J              —  Atak (Miecz / Łuk)\n" +
            "1 / 2 / Q            —  Zmiana broni\n" +
            "E                    —  Interakcja (Zamek / Drzwi)\n" +
            "ESC                  —  Pauza",
            15, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
        cBody.rectTransform.anchoredPosition = new Vector2(0, 10);
        cBody.rectTransform.sizeDelta = new Vector2(400, 170);

        Button backBtn = GameHUD.CreateButton("BackBtn", cBox.transform, "POWRÓT", new Vector2(0, -110), new Vector2(180, 42), new Color(0.32f, 0.32f, 0.42f));
        backBtn.onClick.AddListener(() =>
        {
            controlsOverlay.SetActive(false);
            pauseOverlay.SetActive(true);
        });

        controlsOverlay.SetActive(false);
    }
}
