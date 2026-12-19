using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Polished Canvas/UGUI Main Menu with animated floating embers/particles,
/// medieval emblem framing, 4x5 Level Select grid with Boss crowns, Controls, and Quit.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    private GameObject mainPanel;
    private GameObject levelSelectPanel;
    private GameObject controlsPanel;

    private readonly List<FloatingParticle> particles = new List<FloatingParticle>();

    private struct FloatingParticle
    {
        public RectTransform rect;
        public float speedY;
        public float swayAmp;
        public float swayFreq;
        public float baseX;
        public float phase;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        GameHUD.EnsureEventSystem();
        var _ = GameManager.Instance;
        BuildMenu();
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;
        for (int i = 0; i < particles.Count; i++)
        {
            var p = particles[i];
            if (p.rect == null) continue;
            Vector2 pos = p.rect.anchoredPosition;
            pos.y += p.speedY * dt;
            pos.x = p.baseX + Mathf.Sin(t * p.swayFreq + p.phase) * p.swayAmp;
            if (pos.y > 410f) pos.y = -410f;
            p.rect.anchoredPosition = pos;
        }
    }

    private void BuildMenu()
    {
        GameObject canvasGo = new GameObject("MainMenu_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        // Rich atmospheric gradient backdrop
        GameHUD.CreatePanel("BgSky", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.04f, 0.09f, 1f));
        GameHUD.CreatePanel("BgMidGlow", canvasGo.transform, new Vector2(0, 0), new Vector2(1, 0.55f), Vector2.zero, Vector2.zero, new Color(0.16f, 0.07f, 0.12f, 0.65f));
        GameHUD.CreatePanel("BgHorizon", canvasGo.transform, new Vector2(0, 0), new Vector2(1, 0.24f), Vector2.zero, Vector2.zero, new Color(0.24f, 0.09f, 0.08f, 0.55f));

        // Castle silhouette blocks along horizon
        float[] towerXs = { -580, -490, -390, 390, 490, 580 };
        float[] towerHs = { 160, 220, 140, 140, 240, 170 };
        for (int i = 0; i < towerXs.Length; i++)
        {
            GameObject t = GameHUD.CreatePanel($"Silhouette_{i}", canvasGo.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(towerXs[i], towerHs[i] * 0.5f), new Vector2(74, towerHs[i]), new Color(0.04f, 0.03f, 0.06f, 0.92f));
            // Tiny glowing window
            GameHUD.CreatePanel($"Win_{i}", t.transform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(10, 16), new Color(1f, 0.72f, 0.25f, 0.65f));
        }

        // Animated floating embers / stars
        GameObject fxLayer = GameHUD.CreatePanel("FXLayer", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
        for (int i = 0; i < 28; i++)
        {
            float x = (i * 97 % 1220) - 610f;
            float y = (i * 73 % 760) - 380f;
            float size = 3f + (i % 4) * 1.5f;
            Color col = (i % 3 == 0) ? new Color(1f, 0.78f, 0.28f, 0.55f) :
                        (i % 3 == 1) ? new Color(1f, 0.42f, 0.16f, 0.45f) :
                                       new Color(0.7f, 0.88f, 1f, 0.38f);
            GameObject dot = GameHUD.CreatePanel($"Ember_{i}", fxLayer.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(size, size), col);
            particles.Add(new FloatingParticle
            {
                rect = dot.GetComponent<RectTransform>(),
                baseX = x,
                speedY = 14f + (i % 5) * 9f,
                swayAmp = 10f + (i % 4) * 5f,
                swayFreq = 0.8f + (i % 3) * 0.45f,
                phase = i * 1.3f
            });
        }

        // ─── MAIN PANEL ───────────────────────────────────────────
        mainPanel = GameHUD.CreatePanel("MainPanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);

        // Decorative crest frame behind title
        GameObject banner = GameHUD.CreatePanel("TitleBanner", mainPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 158), new Vector2(780, 140), new Color(0.08f, 0.06f, 0.12f, 0.65f));
        GameHUD.AddOutline(banner, new Color(0.95f, 0.74f, 0.24f, 0.8f));

        Text crown = GameHUD.CreateText("Emblem", banner.transform, "⚔  •  ★  •  ⚔", 20, FontStyle.Bold, new Color(1f, 0.78f, 0.25f, 0.9f), TextAnchor.MiddleCenter);
        crown.rectTransform.anchoredPosition = new Vector2(0, 48);
        crown.rectTransform.sizeDelta = new Vector2(360, 26);

        Text title = GameHUD.CreateText("GameTitle", banner.transform, "PLATFORMER", 62, FontStyle.Bold, new Color(1f, 0.86f, 0.32f), TextAnchor.MiddleCenter);
        title.rectTransform.anchoredPosition = new Vector2(0, 2);
        title.rectTransform.sizeDelta = new Vector2(760, 74);
        Outline titleOutline = title.gameObject.AddComponent<Outline>();
        titleOutline.effectColor = new Color(0.32f, 0.08f, 0.03f, 1f);
        titleOutline.effectDistance = new Vector2(4, -4);

        Text subtitle = GameHUD.CreateText("Subtitle", banner.transform, "PLATFORMÓWKA 2D  •  4 LOKACJE  •  20 POZIOMÓW  •  4 BOSSÓW", 15, FontStyle.Bold, new Color(0.88f, 0.86f, 0.82f), TextAnchor.MiddleCenter);
        subtitle.rectTransform.anchoredPosition = new Vector2(0, -46);
        subtitle.rectTransform.sizeDelta = new Vector2(720, 28);

        // Button card
        GameObject btnCard = GameHUD.CreatePanel("MenuCard", mainPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -68), new Vector2(360, 276), new Color(0.07f, 0.07f, 0.12f, 0.72f));
        GameHUD.AddOutline(btnCard, new Color(0.85f, 0.68f, 0.28f, 0.6f));

        Button playBtn = GameHUD.CreateButton("PlayBtn", btnCard.transform, "▶  START GRY", new Vector2(0, 88), new Vector2(300, 52), new Color(0.2f, 0.54f, 0.28f));
        playBtn.onClick.AddListener(() => GameManager.Instance.StartNewGame());

        Button selectBtn = GameHUD.CreateButton("SelectBtn", btnCard.transform, "🗺  WYBÓR POZIOMU", new Vector2(0, 26), new Vector2(300, 48), new Color(0.22f, 0.36f, 0.6f));
        selectBtn.onClick.AddListener(() => ShowPanel(levelSelectPanel));

        Button ctrlBtn = GameHUD.CreateButton("ControlsBtn", btnCard.transform, "⌨  STEROWANIE", new Vector2(0, -34), new Vector2(300, 48), new Color(0.46f, 0.33f, 0.18f));
        ctrlBtn.onClick.AddListener(() => ShowPanel(controlsPanel));

        Button quitBtn = GameHUD.CreateButton("QuitBtn", btnCard.transform, "✕  WYJŚCIE", new Vector2(0, -94), new Vector2(300, 46), new Color(0.52f, 0.17f, 0.2f));
        quitBtn.onClick.AddListener(() =>
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });

        Text authors = GameHUD.CreateText("Authors", mainPanel.transform, "Autorzy: Gabriel Kałczuga & Karol Kaczmarczyk  |  Unity 6 (URP 2D)", 13, FontStyle.Italic, new Color(0.8f, 0.76f, 0.72f, 0.78f), TextAnchor.LowerCenter);
        authors.rectTransform.anchorMin = new Vector2(0.5f, 0);
        authors.rectTransform.anchorMax = new Vector2(0.5f, 0);
        authors.rectTransform.pivot = new Vector2(0.5f, 0);
        authors.rectTransform.anchoredPosition = new Vector2(0, 14);
        authors.rectTransform.sizeDelta = new Vector2(700, 24);

        // ─── LEVEL SELECT PANEL ───────────────────────────────────
        levelSelectPanel = GameHUD.CreatePanel("LevelSelectPanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
        GameObject lsBox = GameHUD.CreatePanel("LSBox", levelSelectPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 560), new Color(0.07f, 0.07f, 0.12f, 0.96f));
        GameHUD.AddOutline(lsBox, new Color(0.95f, 0.74f, 0.28f, 1f));

        Text lsTitle = GameHUD.CreateText("LSTitle", lsBox.transform, "WYBÓR LOKACJI I POZIOMU", 28, FontStyle.Bold, new Color(1f, 0.86f, 0.36f), TextAnchor.MiddleCenter);
        lsTitle.rectTransform.anchoredPosition = new Vector2(0, 236);
        lsTitle.rectTransform.sizeDelta = new Vector2(640, 40);

        int doneCount = GameManager.Instance != null ? GameManager.Instance.GetCompletedLevelsCount() : 0;
        Text lsProgress = GameHUD.CreateText("LSProgress", lsBox.transform, $"Ukończono: {doneCount} / {GameManager.AllLevelScenes.Length} poziomów  •  ✓ = ukończony", 13, FontStyle.Bold, new Color(0.5f, 1f, 0.65f), TextAnchor.MiddleCenter);
        lsProgress.rectTransform.anchoredPosition = new Vector2(0, 206);
        lsProgress.rectTransform.sizeDelta = new Vector2(640, 22);

        Color[] locColors = {
            new Color(0.46f, 0.32f, 0.22f),
            new Color(0.18f, 0.44f, 0.24f),
            new Color(0.18f, 0.4f, 0.62f),
            new Color(0.58f, 0.2f, 0.14f)
        };
        string[] bossSub = { "Boss: Król Świń", "Boss: Strażnik Bagien", "Boss: Król Mrozu", "Finał: Władca Popiołów" };

        for (int loc = 0; loc < 4; loc++)
        {
            float rowY = 140f - loc * 98f;
            Text locName = GameHUD.CreateText($"Loc_{loc}", lsBox.transform, GameManager.LocationNames[loc], 16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            locName.rectTransform.anchoredPosition = new Vector2(-300, rowY + 10);
            locName.rectTransform.sizeDelta = new Vector2(290, 28);

            Text bSub = GameHUD.CreateText($"BossSub_{loc}", lsBox.transform, bossSub[loc], 12, FontStyle.Italic, new Color(1f, 0.82f, 0.45f, 0.85f), TextAnchor.MiddleLeft);
            bSub.rectTransform.anchoredPosition = new Vector2(-300, rowY - 12);
            bSub.rectTransform.sizeDelta = new Vector2(290, 22);

            for (int lvl = 0; lvl < 5; lvl++)
            {
                int globalIdx = loc * 5 + lvl;
                string sceneName = GameManager.AllLevelScenes[globalIdx];
                bool completed = GameManager.Instance != null && GameManager.Instance.IsLevelCompleted(sceneName);

                string btnText = (lvl == 4)
                    ? (completed ? "✓ 5 BOSS" : "★ 5 BOSS")
                    : (completed ? $"✓ {lvl + 1}" : $"{lvl + 1}");

                Color c = (lvl == 4) ? Color.Lerp(locColors[loc], new Color(0.9f, 0.62f, 0.15f), 0.38f) : locColors[loc];
                if (completed) c = Color.Lerp(c, new Color(0.18f, 0.72f, 0.36f), 0.45f);

                float bx = -75f + lvl * 120f;

                Button b = GameHUD.CreateButton($"Btn_{sceneName}", lsBox.transform, btnText, new Vector2(bx, rowY), new Vector2(108, 50), c);
                if (completed)
                {
                    var outline = b.GetComponent<Outline>();
                    if (outline != null) outline.effectColor = new Color(0.4f, 1f, 0.58f, 1f);
                }
                string captured = sceneName;
                b.onClick.AddListener(() => GameManager.Instance.LoadLevel(captured));
            }
        }

        Button lsBack = GameHUD.CreateButton("LSBack", lsBox.transform, "POWRÓT", new Vector2(0, -234), new Vector2(220, 44), new Color(0.32f, 0.3f, 0.42f));
        lsBack.onClick.AddListener(() => ShowPanel(mainPanel));
        levelSelectPanel.SetActive(false);

        // ─── CONTROLS PANEL ───────────────────────────────────────
        controlsPanel = GameHUD.CreatePanel("ControlsPanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
        GameObject cBox = GameHUD.CreatePanel("CBox", controlsPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(580, 420), new Color(0.07f, 0.07f, 0.12f, 0.96f));
        GameHUD.AddOutline(cBox, new Color(0.95f, 0.74f, 0.28f, 1f));

        Text cTitle = GameHUD.CreateText("CTitle", cBox.transform, "STEROWANIE I PROGRES", 26, FontStyle.Bold, new Color(1f, 0.86f, 0.36f), TextAnchor.MiddleCenter);
        cTitle.rectTransform.anchoredPosition = new Vector2(0, 156);
        cTitle.rectTransform.sizeDelta = new Vector2(460, 40);

        Text cBody = GameHUD.CreateText("CBody", cBox.transform,
            "A / D  lub  ← / →    —  Ruch w lewo / prawo\n" +
            "W / Spacja / ↑       —  Skok (z coyote time)\n" +
            "LPM / J              —  Atak (Miecz / Łuk / Wielki Miecz)\n" +
            "1 / 2 / 3 / Q        —  Zmiana broni (Łuk: 1-2, Wielki Miecz: 2-3)\n" +
            "E                    —  Interakcja (Zamek / Drzwi wyjściowe)\n" +
            "ESC                  —  Menu Pauzy\n\n" +
            "Pokonuj wrogów, aby zdobywać XP i awansować (+DMG / +MAX HP).\n" +
            "Zbieraj złote klejnoty (+DMG) i serca (+HP) na ukrytych półkach!",
            15, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
        cBody.rectTransform.anchoredPosition = new Vector2(0, 12);
        cBody.rectTransform.sizeDelta = new Vector2(490, 225);

        Button cBack = GameHUD.CreateButton("CBack", cBox.transform, "POWRÓT", new Vector2(0, -152), new Vector2(220, 44), new Color(0.32f, 0.3f, 0.42f));
        cBack.onClick.AddListener(() => ShowPanel(mainPanel));
        controlsPanel.SetActive(false);
    }

    private void ShowPanel(GameObject target)
    {
        if (mainPanel != null) mainPanel.SetActive(target == mainPanel);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(target == levelSelectPanel);
        if (controlsPanel != null) controlsPanel.SetActive(target == controlsPanel);
    }
}
