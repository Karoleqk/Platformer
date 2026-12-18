#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-click Unity Editor builder under Tools -> Platformer Builder.
/// Safely generates sprites, animators, prefabs, upgrades Entry & Level1_1 (preserving user layout!),
/// builds all 19 remaining hand-crafted scenes (Level1_2..Level4_5), builds MainMenu,
/// and configures EditorBuildSettings cleanly while Unity is open.
/// </summary>
public static class PlatformerProjectBuilder
{
    private const string PREFAB_DIR = "Assets/Prefabs/Generated";
    private const string RESOURCES_DIR = "Assets/Resources";

    [MenuItem("Tools/Platformer Builder/★ Build EVERYTHING (One Click)", false, 0)]
    public static void BuildEverything()
    {
        if (!EditorUtility.DisplayDialog(
            "Platformer Builder",
            "To wygeneruje:\n" +
            "• Sprite'y pixel-art i kontrolery animacji\n" +
            "• Prefaby przeciwników, bossów, pułapek i znajdziek\n" +
            "• Zaktualizuje Entry.unity i Level1_1.unity (zachowując Twój układ!)\n" +
            "• Zbuduje ręcznie zaprojektowane poziomy Level1_2..Level4_5\n" +
            "• Zbuduje scenę MainMenu.unity i skonfiguruje Build Settings\n\nKontynuować?",
            "Tak, buduj!", "Anuluj"))
        {
            return;
        }

        Step1_GenerateSpritesAndAnimators();
        Step2_UpgradeEntryAndLevel1_1();
        Step3_BuildAllRemainingLevels();
        Step4_BuildMainMenuAndSettings();

        EditorUtility.DisplayDialog("Gotowe!", "Cała gra (20 poziomów, 4 lokacje, 4 bossowie, łuk + power-upy, menu, pauza, HUD) została zbudowana! Otwórz MainMenu.unity i kliknij Play!", "Super!");
    }

    [MenuItem("Tools/Platformer Builder/1. Generate Sprites, Animators & Prefabs", false, 20)]
    public static void Step1_GenerateSpritesAndAnimators()
    {
        ProceduralSpriteGenerator.GenerateAll();
        EnsureDir(PREFAB_DIR);
        EnsureDir(RESOURCES_DIR);

        UpgradeExistingPigPrefabAndAnimator();
        BuildRealKingsAndPigsAnimators();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[PlatformerBuilder] Krok 1 zakończony.");
    }

    private static Sprite LoadFirstSubSprite(string path)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        foreach (var a in assets)
            if (a is Sprite s) return s;
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite[] LoadAllSubSprites(string path)
    {
        var list = new List<Sprite>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
            if (a is Sprite s) list.Add(s);
        return list.ToArray();
    }

    private static void BuildRealKingsAndPigsAnimators()
    {
        // Fix imported PPU (100 -> 32) and Point filtering on Kings & Pigs sheets used in Location 1
        EnsureSpritePPU("Assets/Locations/Location 1/Sprites/02-King Pig/Idle (38x28).png", 32f);
        EnsureSpritePPU("Assets/Locations/Location 1/Sprites/02-King Pig/Run (38x28).png", 32f);
        EnsureSpritePPU("Assets/Locations/Location 1/Sprites/05-Pig Thowing a Bomb/Idle (26x26).png", 32f);
        EnsureSpritePPU("Assets/Locations/Location 1/Sprites/05-Pig Thowing a Bomb/Run (26x26).png", 32f);
        EnsureSpritePPU("Assets/Locations/Location 1/Sprites/08-Box/Idle.png", 32f);
        EnsureSpritePPU("Assets/Locations/Location 1/Sprites/09-Bomb/Bomb Off.png", 32f);
        EnsureSpritePPU("Assets/Locations/Location 1/Sprites/10-Cannon/Idle.png", 32f);
        EnsureSpritePPU("Assets/Locations/Location 1/Sprites/10-Cannon/Cannon Ball.png", 32f);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        BuildClipControllerFromSheet(
            "Assets/Animators/Generated/KingPigAnimator.controller",
            "Assets/Locations/Location 1/Sprites/02-King Pig/Idle (38x28).png",
            "Assets/Locations/Location 1/Sprites/02-King Pig/Run (38x28).png",
            0.1f
        );
        BuildClipControllerFromSheet(
            "Assets/Animators/Generated/PigBomberAnimator.controller",
            "Assets/Locations/Location 1/Sprites/05-Pig Thowing a Bomb/Idle (26x26).png",
            "Assets/Locations/Location 1/Sprites/05-Pig Thowing a Bomb/Run (26x26).png",
            0.11f
        );
    }

    private static void EnsureSpritePPU(string assetPath, float ppu)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return;
        bool changed = false;
        if (Mathf.Abs(imp.spritePixelsPerUnit - ppu) > 0.01f) { imp.spritePixelsPerUnit = ppu; changed = true; }
        if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; changed = true; }
        if (changed) imp.SaveAndReimport();
    }

    private static void BuildClipControllerFromSheet(string ctrlPath, string idleSheet, string runSheet, float frameTime)
    {
        var idleSprites = LoadAllSubSprites(idleSheet);
        if (idleSprites.Length == 0) return;

        if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        EnsureParam(ctrl, "Speed", AnimatorControllerParameterType.Float);
        EnsureParam(ctrl, "Attack", AnimatorControllerParameterType.Trigger);
        EnsureParam(ctrl, "Hurt", AnimatorControllerParameterType.Trigger);
        EnsureParam(ctrl, "Death", AnimatorControllerParameterType.Trigger);
        EnsureParam(ctrl, "IsDead", AnimatorControllerParameterType.Bool);

        string clipPath = ctrlPath.Replace(".controller", "_Idle.anim");
        if (File.Exists(clipPath)) AssetDatabase.DeleteAsset(clipPath);
        var clip = new AnimationClip { name = "Idle", frameRate = 60f };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[idleSprites.Length + 1];
        for (int i = 0; i < idleSprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i * frameTime, value = idleSprites[i] };
        keys[idleSprites.Length] = new ObjectReferenceKeyframe { time = idleSprites.Length * frameTime, value = idleSprites[0] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        AssetDatabase.CreateAsset(clip, clipPath);

        var sm = ctrl.layers[0].stateMachine;
        var st = sm.AddState("Idle");
        st.motion = clip;
        sm.defaultState = st;
    }

    [MenuItem("Tools/Platformer Builder/2. Update Entry Scene (Knight Scale & Prefab)", false, 21)]
    public static void Step2_UpgradeEntryAndLevel1_1()
    {
        UpgradeEntryScene();
        AssetDatabase.SaveAssets();
        Debug.Log("[PlatformerBuilder] Krok 2 zakończony.");
    }

    [MenuItem("Tools/Platformer Builder/3. Build ALL 20 Hand-Crafted Levels", false, 22)]
    public static void Step3_BuildAllRemainingLevels()
    {
        var levels = LevelDefinitions.GetAllGeneratedLevels();
        foreach (var data in levels)
        {
            BuildLevelScene(data);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[PlatformerBuilder] Krok 3 zakończony — zbudowano {levels.Count} pełnych poziomów!");
    }

    [MenuItem("Tools/Platformer Builder/4. Build MainMenu & Configure Build Settings", false, 23)]
    public static void Step4_BuildMainMenuAndSettings()
    {
        BuildMainMenuScene();
        ConfigureBuildSettings();
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("[PlatformerBuilder] Krok 4 zakończony — Build Settings zaktualizowane!");
    }

    // ─── STEP 1: FIX EXISTING PIG PREFAB & ANIMATOR ─────────────

    private static void UpgradeExistingPigPrefabAndAnimator()
    {
        // Upgrade PigAnimator.controller with full parameters expected by EnemyAnimator
        string ctrlPath = "Assets/Animators/Location_1/NormalPig/PigAnimator.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
        if (ctrl != null)
        {
            EnsureParam(ctrl, "Speed", AnimatorControllerParameterType.Float);
            EnsureParam(ctrl, "Attack", AnimatorControllerParameterType.Trigger);
            EnsureParam(ctrl, "Hurt", AnimatorControllerParameterType.Trigger);
            EnsureParam(ctrl, "Death", AnimatorControllerParameterType.Trigger);
            EnsureParam(ctrl, "IsDead", AnimatorControllerParameterType.Bool);
            EditorUtility.SetDirty(ctrl);
        }

        // Add Health + EnemyAI + EnemyAnimator to existing Pig.prefab if missing
        string pigPath = "Assets/Locations/Location 1/Prefabs/Pig.prefab";
        if (File.Exists(pigPath))
        {
            var root = PrefabUtility.LoadPrefabContents(pigPath);
            if (root != null)
            {
                root.layer = LayerMask.NameToLayer("Enemy");
                root.transform.localScale = new Vector3(1.45f, 1.45f, 1f);
                if (root.GetComponent<Health>() == null)
                {
                    var h = root.AddComponent<Health>();
                    h.SetMaxHealth(3, true);
                }
                if (root.GetComponent<EnemyAnimator>() == null)
                    root.AddComponent<EnemyAnimator>();
                if (root.GetComponent<EnemyAI>() == null)
                {
                    var ai = root.AddComponent<EnemyAI>();
                    ai.Configure(EnemyAI.EnemyArchetype.Melee, 2.2f, 1, 7f, 1.4f, 2.5f);
                }

                PrefabUtility.SaveAsPrefabAsset(root, pigPath);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    private static void EnsureParam(AnimatorController ctrl, string name, AnimatorControllerParameterType type)
    {
        foreach (var p in ctrl.parameters)
            if (p.name == name) return;
        ctrl.AddParameter(name, type);
    }

    // ─── STEP 2: UPGRADE ENTRY & LEVEL1_1 ─────────────────────────

    private static void UpgradeEntryScene()
    {
        string path = "Assets/Scenes/Entry.unity";
        if (!File.Exists(path)) return;

        var scene = EditorSceneManager.OpenScene(path);
        Player player = Object.FindAnyObjectByType<Player>();
        if (player != null)
        {
            // Give Player heroic Knight sprite (22 PPU -> ~1.45u tall!) + full Animator
            player.transform.localScale = Vector3.one;
            SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
            Sprite idle0 = ProceduralSpriteGenerator.LoadSprite("Player_Idle_0");
            if (sr != null && idle0 != null)
            {
                sr.sprite = idle0;
                sr.color = Color.white;
                sr.sortingLayerName = "Player";
                sr.sortingOrder = 6;
            }

            // Tune BoxCollider2D & child transforms to match the taller Knight boots cleanly
            BoxCollider2D col = player.GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.size = new Vector2(0.72f, 1.24f);
                col.offset = new Vector2(0f, -0.02f);
            }
            Transform groundCheck = player.transform.Find("GroundCheck");
            if (groundCheck != null) groundCheck.localPosition = new Vector3(0f, -0.66f, 0f);
            Transform attackPt = player.transform.Find("AttackPoint");
            if (attackPt != null) attackPt.localPosition = new Vector3(0.78f, 0.05f, 0f);

            Animator anim = player.GetComponent<Animator>();
            if (anim == null) anim = player.gameObject.AddComponent<Animator>();
            var playerCtrl = ProceduralSpriteGenerator.LoadAnimator("PlayerAnimator");
            if (playerCtrl != null) anim.runtimeAnimatorController = playerCtrl;

            if (player.GetComponent<WeaponSystem>() == null)
                player.gameObject.AddComponent<WeaponSystem>();

            // Set Player arrow sprite
            var ws = player.GetComponent<WeaponSystem>();
            var arrowSpr = ProceduralSpriteGenerator.LoadSprite("Arrow");
            if (ws != null && arrowSpr != null) ws.SetArrowSprite(arrowSpr);

            // Save a clean Player prefab inside Resources/Player.prefab so ANY scene launched directly can spawn Player!
            EnsureDir(RESOURCES_DIR);
            PrefabUtility.SaveAsPrefabAsset(player.gameObject, $"{RESOURCES_DIR}/Player.prefab");
            EditorUtility.SetDirty(player.gameObject);
        }

        // Ensure GameHUD exists in Entry scene
        if (Object.FindAnyObjectByType<GameHUD>() == null)
        {
            var hudGo = new GameObject("GameHUD");
            hudGo.AddComponent<GameHUD>();
        }

        // Ensure GameManager exists
        if (Object.FindAnyObjectByType<GameManager>() == null)
        {
            var gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void UpgradeLevel1_1Scene()
    {
        string path = "Assets/Scenes/Location1/Level1_1.unity";
        if (!File.Exists(path)) return;

        var scene = EditorSceneManager.OpenScene(path);

        // Remove previous builder additions if re-run (idempotent!)
        GameObject oldExtras = GameObject.Find("BuilderAdditions_Level1_1");
        if (oldExtras != null) Object.DestroyImmediate(oldExtras);

        GameObject root = new GameObject("BuilderAdditions_Level1_1");

        // Ensure GameHUD exists
        if (Object.FindAnyObjectByType<GameHUD>() == null)
        {
            var hudGo = new GameObject("GameHUD");
            hudGo.transform.SetParent(root.transform);
            hudGo.AddComponent<GameHUD>();
        }

        // Raycast helper to land objects precisely on existing Level1_1 tile floor
        float FindFloorY(float x, float startY = 8f, float fallback = 0.5f)
        {
            RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(x, startY), Vector2.down, 20f);
            foreach (var h in hits)
            {
                if (h.collider != null && !h.collider.isTrigger)
                    return h.point.y;
            }
            return fallback;
        }

        // Add 3 Pig enemies along Level1_1
        float[] pigXs = { 16f, 34f, 52f };
        foreach (float px in pigXs)
        {
            float py = FindFloorY(px, 8f, 0.5f) + 0.6f;
            var pig = CreateEnemyFromDef(new LevelDefinitions.EnemyDef(LevelDefinitions.EnemyDef.Kind.PigMelee, px, py, 2.2f), root.transform);
            pig.name = $"Pig_L1_{px}";
        }

        // Add a Damage Power-Up bonus pickup near Checkpoint
        float cpY = FindFloorY(58f, 8f, -1.5f) + 1.0f;
        CreatePickup(new LevelDefinitions.PickupDef(PickupItem.PickupType.HealthRestore, 57f, cpY), root.transform);

        // Add LevelEnd door near the right side of Level1_1 pointing to Level1_2
        float doorX = 63f;
        float doorY = FindFloorY(doorX, 8f, -2.0f) + 0.75f;
        CreateDoor(new Vector2(doorX, doorY), "Level1_2", false, root.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ─── STEP 3: BUILD 19 HAND-CRAFTED SCENES ─────────────────────

    private static void BuildLevelScene(LevelDefinitions.LevelData data)
    {
        string folder = $"Assets/Scenes/Location{data.locationIndex}";
        EnsureDir(folder);
        string scenePath = $"{folder}/{data.sceneName}.unity";

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Camera with SimpleCameraFollow
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.6f;
        cam.backgroundColor = data.locationIndex switch
        {
            1 => new Color(0.14f, 0.12f, 0.2f),
            2 => new Color(0.06f, 0.12f, 0.09f),
            3 => new Color(0.07f, 0.15f, 0.25f),
            4 => new Color(0.16f, 0.05f, 0.05f),
            _ => new Color(0.1f, 0.1f, 0.15f)
        };
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<SimpleCameraFollow>();
        camGo.transform.position = new Vector3(data.spawnPoint.x + 2f, data.spawnPoint.y + 1.5f, -10f);

        // 2. Global 2D Light (real URP 17 assembly: Unity.RenderPipelines.Universal.2D.Runtime!)
        System.Type light2DType = FindLight2DType();
        if (light2DType != null)
        {
            GameObject lightGo = new GameObject("Global Light 2D");
            Component l = lightGo.AddComponent(light2DType);
            SerializedObject lso = new SerializedObject(l);
            var propType = lso.FindProperty("m_LightType");
            if (propType != null) propType.intValue = 4; // LightType.Global
            var propInt = lso.FindProperty("m_Intensity");
            if (propInt != null) propInt.floatValue = 1.2f;
            var propCol = lso.FindProperty("m_Color");
            if (propCol != null)
            {
                propCol.colorValue = data.locationIndex switch
                {
                    1 => new Color(1f, 0.96f, 0.92f, 1f),
                    2 => new Color(0.92f, 1f, 0.94f, 1f),
                    3 => new Color(0.92f, 0.97f, 1f, 1f),
                    4 => new Color(1f, 0.9f, 0.84f, 1f),
                    _ => Color.white
                };
            }
            // Apply to ALL sorting layers so nothing is ever pitch black!
            var propLayers = lso.FindProperty("m_ApplyToSortingLayers");
            if (propLayers != null && propLayers.isArray)
            {
                var layers = SortingLayer.layers;
                propLayers.arraySize = layers.Length;
                for (int li = 0; li < layers.Length; li++)
                    propLayers.GetArrayElementAtIndex(li).intValue = layers[li].id;
            }
            lso.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Debug.LogWarning("[PlatformerBuilder] Nie znaleziono typu Light2D — sprawdzam rendering sprite'ów!");
        }

        // 3. GameHUD & GameManager bootstrap
        var gmGo = new GameObject("GameManager");
        gmGo.AddComponent<GameManager>();
        var hudGo = new GameObject("GameHUD");
        hudGo.AddComponent<GameHUD>();

        // 4. 2-Layer Parallax Background (far sky/moon + near silhouettes!)
        Sprite bgFar = ProceduralSpriteGenerator.LoadSprite($"BG_Loc{data.locationIndex}");
        Sprite bgNear = ProceduralSpriteGenerator.LoadSprite($"BG_Near_Loc{data.locationIndex}");
        GameObject bgRoot = new GameObject("Background");
        if (bgFar != null)
        {
            float scale = 2.6f;
            float tileW = bgFar.bounds.size.x * scale;
            for (int i = -1; i <= 5; i++)
            {
                GameObject bg = new GameObject($"BG_Far_{i}");
                bg.transform.SetParent(bgRoot.transform);
                bg.transform.position = new Vector3(i * tileW, 2.8f, 8f);
                bg.transform.localScale = new Vector3(scale, scale, 1f);
                var sr = bg.AddComponent<SpriteRenderer>();
                sr.sprite = bgFar;
                sr.sortingLayerName = "Sky";
                sr.sortingOrder = -20;
                var pb = bg.AddComponent<ParallaxBackground>();
                var pso = new SerializedObject(pb);
                pso.FindProperty("parallaxFactor").floatValue = 0.2f;
                pso.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        if (bgNear != null)
        {
            float scale = 2.2f;
            float tileW = bgNear.bounds.size.x * scale;
            for (int i = -1; i <= 6; i++)
            {
                GameObject bg = new GameObject($"BG_Near_{i}");
                bg.transform.SetParent(bgRoot.transform);
                bg.transform.position = new Vector3(i * tileW, 0.2f, 4f);
                bg.transform.localScale = new Vector3(scale, scale, 1f);
                var sr = bg.AddComponent<SpriteRenderer>();
                sr.sprite = bgNear;
                sr.sortingLayerName = "Background_2";
                sr.sortingOrder = -10;
                var pb = bg.AddComponent<ParallaxBackground>();
                var pso = new SerializedObject(pb);
                pso.FindProperty("parallaxFactor").floatValue = 0.45f;
                pso.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // 5. Terrain Platforms (using crisp top + fill tiles)
        Sprite topTile = ProceduralSpriteGenerator.LoadSprite($"Tile_Loc{data.locationIndex}_Top");
        Sprite fillTile = ProceduralSpriteGenerator.LoadSprite($"Tile_Loc{data.locationIndex}_Fill");
        GameObject terrainRoot = new GameObject("Terrain");
        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0) groundLayer = 0;

        for (int pIdx = 0; pIdx < data.platforms.Length; pIdx++)
        {
            var p = data.platforms[pIdx];
            GameObject pGo = new GameObject($"Platform_{pIdx}");
            pGo.transform.SetParent(terrainRoot.transform);
            pGo.layer = groundLayer;

            // Single clean BoxCollider2D per platform for rock-solid player movement (no internal tile seam snags!)
            BoxCollider2D col = pGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(p.width, p.height);
            col.offset = new Vector2(p.x + p.width * 0.5f, p.y - p.height * 0.5f);

            for (int ix = 0; ix < p.width; ix++)
            {
                for (int iy = 0; iy < p.height; iy++)
                {
                    GameObject tile = new GameObject($"T_{ix}_{iy}");
                    tile.transform.SetParent(pGo.transform);
                    tile.transform.position = new Vector3(p.x + ix + 0.5f, p.y - iy - 0.5f, 0f);
                    var sr = tile.AddComponent<SpriteRenderer>();
                    sr.sprite = (iy == 0) ? topTile : fillTile;
                    sr.sortingLayerName = "Midground";
                    sr.sortingOrder = 0;
                }
            }
        }

        // 5b. Environmental Decorations & Props placed cleanly along each platform!
        Sprite propA = ProceduralSpriteGenerator.LoadSprite($"Prop_A_Loc{data.locationIndex}");
        Sprite propB = ProceduralSpriteGenerator.LoadSprite($"Prop_B_Loc{data.locationIndex}");
        Sprite propC = data.locationIndex == 1
            ? (LoadFirstSubSprite("Assets/Locations/Location 1/Sprites/08-Box/Idle.png") ?? ProceduralSpriteGenerator.LoadSprite("Prop_C_Loc1"))
            : ProceduralSpriteGenerator.LoadSprite($"Prop_C_Loc{data.locationIndex}");
        GameObject decorRoot = new GameObject("Decorations");
        for (int pIdx = 0; pIdx < data.platforms.Length; pIdx++)
        {
            var p = data.platforms[pIdx];
            if (p.height > 6 || p.width < 4) continue; // skip side arena walls
            int count = Mathf.Max(1, p.width / 4);
            for (int k = 0; k < count; k++)
            {
                float px = p.x + 1.4f + k * 3.8f;
                if (px > p.x + p.width - 1.2f) continue;
                int pick = (pIdx + k) % 3;
                Sprite spr = pick == 0 ? propA : (pick == 1 ? propB : propC);
                if (spr == null) continue;
                GameObject d = new GameObject($"Prop_{pIdx}_{k}");
                d.transform.SetParent(decorRoot.transform);
                d.transform.position = new Vector3(px, p.y + spr.bounds.extents.y, 0f);
                var sr = d.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.sortingLayerName = "Midground";
                sr.sortingOrder = 2;
                // Keep real Kings & Pigs box prop nicely sized (32 PPU -> ~0.7u tall)
                if (data.locationIndex == 1 && pick == 2)
                {
                    float s = 1.4f;
                    d.transform.localScale = new Vector3(s, s, 1f);
                    d.transform.position = new Vector3(px, p.y + (spr.bounds.extents.y * s), 0f);
                }
            }
        }

        // 6. Moving Platforms
        Sprite platSpr = ProceduralSpriteGenerator.LoadSprite($"Platform_Loc{data.locationIndex}");
        GameObject movRoot = new GameObject("MovingPlatforms");
        foreach (var mp in data.movingPlatforms)
        {
            GameObject mGo = new GameObject("MovingPlatform");
            mGo.transform.SetParent(movRoot.transform);
            mGo.transform.position = new Vector3(mp.x, mp.y, 0f);
            mGo.layer = groundLayer;

            var sr = mGo.AddComponent<SpriteRenderer>();
            sr.sprite = platSpr;
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 5;

            var col = mGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2f, 0.48f);

            var rb = mGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;

            var comp = mGo.AddComponent<MovingPlatform>();
            var so = new SerializedObject(comp);
            so.FindProperty("localOffset").vector2Value = new Vector2(mp.dx, mp.dy);
            so.FindProperty("speed").floatValue = mp.speed;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 7. Traps (Spikes, Falling Rocks, Cannons)
        GameObject trapRoot = new GameObject("Traps");
        foreach (var tr in data.traps)
        {
            CreateTrap(tr, trapRoot.transform);
        }

        // 8. Checkpoints
        Sprite cpSpr = ProceduralSpriteGenerator.LoadSprite("Checkpoint_Stone");
        GameObject cpRoot = new GameObject("Checkpoints");
        foreach (var cpPos in data.checkpoints)
        {
            GameObject cp = new GameObject("Checkpoint");
            cp.transform.SetParent(cpRoot.transform);
            cp.transform.position = new Vector3(cpPos.x, cpPos.y + 0.4f, 0f);
            var sr = cp.AddComponent<SpriteRenderer>();
            sr.sprite = cpSpr;
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 5;
            var col = cp.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.9f, 1.3f);
            cp.AddComponent<Checkpoint>();
        }

        // 9. Enemies & Bosses
        GameObject enemyRoot = new GameObject("Enemies");
        foreach (var e in data.enemies)
        {
            CreateEnemyFromDef(e, enemyRoot.transform);
        }

        // 10. Pickups (Bow, Power-Ups, Hearts)
        GameObject pickupRoot = new GameObject("Pickups");
        foreach (var pk in data.pickups)
        {
            CreatePickup(pk, pickupRoot.transform);
        }

        // 11. SpawnPoint
        GameObject spGo = new GameObject("SpawnPoint");
        spGo.transform.position = new Vector3(data.spawnPoint.x, data.spawnPoint.y, 0f);
        spGo.AddComponent<SpawnPoint>();

        // 12. KillZone (Abyss)
        GameObject kzGo = new GameObject("KillZone");
        kzGo.transform.position = new Vector3(35f, data.killZoneY, 0f);
        var kzCol = kzGo.AddComponent<BoxCollider2D>();
        kzCol.isTrigger = true;
        kzCol.size = new Vector2(180f, 4f);
        kzGo.AddComponent<KillZone>();

        // 13. LevelEnd Door
        CreateDoor(data.doorPos, data.nextSceneName, data.isFinalLevel, null);

        EditorSceneManager.SaveScene(scene, scenePath);
    }

    // ─── ENTITY FACTORIES ─────────────────────────────────────────

    private static void CreateTrap(LevelDefinitions.TrapDef tr, Transform parent)
    {
        if (tr.kind == LevelDefinitions.TrapDef.Kind.Spike)
        {
            GameObject go = new GameObject("SpikeTrap");
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(tr.x, tr.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteGenerator.LoadSprite("Trap_Spike");
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 5;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.9f, 0.35f);
            var st = go.AddComponent<SpikeTrap>();
            if (tr.animated)
            {
                var so = new SerializedObject(st);
                so.FindProperty("isAnimated").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        else if (tr.kind == LevelDefinitions.TrapDef.Kind.FallingRock)
        {
            GameObject go = new GameObject("FallingRock");
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(tr.x, tr.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteGenerator.LoadSprite("Trap_FallingRock");
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 6;
            go.AddComponent<BoxCollider2D>().size = new Vector2(0.9f, 0.9f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 3f;
            var fo = go.AddComponent<FallingObject>();
            var so = new SerializedObject(fo);
            so.FindProperty("detectionRange").floatValue = 7.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            bool shootLeft = tr.kind == LevelDefinitions.TrapDef.Kind.CannonLeft;
            GameObject go = new GameObject("CannonTrap");
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(tr.x, tr.y - 0.5f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            Sprite realCannon = LoadFirstSubSprite("Assets/Locations/Location 1/Sprites/10-Cannon/Idle.png");
            sr.sprite = realCannon != null ? realCannon : ProceduralSpriteGenerator.LoadSprite("Trap_Cannon");
            sr.flipX = !shootLeft;
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 5;
            if (realCannon != null)
            {
                go.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
            }

            var ct = go.AddComponent<CannonTrap>();
            var so = new SerializedObject(ct);
            so.FindProperty("fireDirection").vector2Value = shootLeft ? Vector2.left : Vector2.right;
            so.FindProperty("fireRate").floatValue = 2.8f;
            so.FindProperty("requirePlayerDetection").boolValue = true;
            so.FindProperty("detectionRange").floatValue = 11f;
            so.FindProperty("cannonBallPrefab").objectReferenceValue = GetOrCreateCannonBallPrefab();
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static GameObject GetOrCreateCannonBallPrefab()
    {
        EnsureDir(PREFAB_DIR);
        string path = $"{PREFAB_DIR}/CannonBall.prefab";
        // Refresh scale if prefab already exists so CannonBall is always ~0.55u wide
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            var contents = PrefabUtility.LoadPrefabContents(path);
            contents.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        GameObject ball = new GameObject("CannonBall");
        var sr = ball.AddComponent<SpriteRenderer>();
        Sprite realBall = LoadFirstSubSprite("Assets/Locations/Location 1/Sprites/10-Cannon/Cannon Ball.png");
        sr.sprite = realBall != null ? realBall : ProceduralSpriteGenerator.LoadSprite("Trap_CannonBall");
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = 14;
        ball.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
        var col = ball.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.25f;
        var rb = ball.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        ball.AddComponent<CannonBall>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(ball, path);
        Object.DestroyImmediate(ball);
        return prefab;
    }

    private static GameObject CreateEnemyFromDef(LevelDefinitions.EnemyDef def, Transform parent)
    {
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer < 0) enemyLayer = 7;

        GameObject go = new GameObject(def.kind.ToString());
        go.transform.SetParent(parent);
        go.transform.position = new Vector3(def.x, def.y, 0f);
        go.layer = enemyLayer;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Enemy";
        sr.sortingOrder = 4;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<BoxCollider2D>();
        var anim = go.AddComponent<Animator>();
        var health = go.AddComponent<Health>();
        go.AddComponent<EnemyAnimator>();

        Sprite projAcid = ProceduralSpriteGenerator.LoadSprite("Proj_Acid");
        Sprite projIce = ProceduralSpriteGenerator.LoadSprite("Proj_Ice");
        Sprite projFire = ProceduralSpriteGenerator.LoadSprite("Proj_Fire");
        Sprite projBomb = LoadFirstSubSprite("Assets/Locations/Location 1/Sprites/09-Bomb/Bomb Off.png") ?? ProceduralSpriteGenerator.LoadSprite("Proj_Bomb");

        switch (def.kind)
        {
            case LevelDefinitions.EnemyDef.Kind.PigRanged:
                {
                    // Standalone GameObject (no PrefabInstance override fights!) with real bomber pig sprites at 32 PPU
                    var bomberSpr = LoadFirstSubSprite("Assets/Locations/Location 1/Sprites/05-Pig Thowing a Bomb/Idle (26x26).png");
                    var bomberCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animators/Generated/PigBomberAnimator.controller");
                    if (bomberSpr != null)
                    {
                        sr.sprite = bomberSpr;
                        if (bomberCtrl != null) anim.runtimeAnimatorController = bomberCtrl;
                        // At 32 PPU bomber pig is ~0.69u tall -> scale 1.25 = ~0.86u (exact match to melee pig!)
                        go.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
                        col.size = new Vector2(0.65f, 0.72f);
                    }
                    else
                    {
                        sr.sprite = ProceduralSpriteGenerator.LoadSprite("Enemy_SwampGoblin_0");
                        col.size = new Vector2(0.8f, 0.9f);
                    }
                    rb.gravityScale = 5f;
                    health.SetMaxHealth(3, true);
                    go.AddComponent<EnemyAI>().Configure(EnemyAI.EnemyArchetype.Ranged, 2.0f, 1, 8.5f, 6.0f, def.patrolDist, projBomb, new Color(1f, 0.45f, 0.1f));
                    break;
                }
            case LevelDefinitions.EnemyDef.Kind.PigMelee:
                {
                    var pigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Locations/Location 1/Prefabs/Pig.prefab");
                    if (pigPrefab != null)
                    {
                        Object.DestroyImmediate(go);
                        go = (GameObject)PrefabUtility.InstantiatePrefab(pigPrefab, parent);
                        go.transform.position = new Vector3(def.x, def.y, 0f);
                        go.name = def.kind.ToString();
                        go.layer = enemyLayer;
                        var h = go.GetComponent<Health>() ?? go.AddComponent<Health>();
                        h.SetMaxHealth(3, true);
                        var ai = go.GetComponent<EnemyAI>() ?? go.AddComponent<EnemyAI>();
                        ai.Configure(EnemyAI.EnemyArchetype.Melee, 2.2f, 1, 7.0f, 1.4f, def.patrolDist);
                        return go;
                    }
                    sr.sprite = ProceduralSpriteGenerator.LoadSprite("Enemy_FireKnight_0");
                    rb.gravityScale = 5f; col.size = new Vector2(0.8f, 0.9f); health.SetMaxHealth(3, true);
                    go.AddComponent<EnemyAI>().Configure(EnemyAI.EnemyArchetype.Melee, 2.2f, 1, 7f, 1.4f, def.patrolDist);
                    break;
                }
            case LevelDefinitions.EnemyDef.Kind.SwampGoblin:
                sr.sprite = ProceduralSpriteGenerator.LoadSprite("Enemy_SwampGoblin_0");
                anim.runtimeAnimatorController = ProceduralSpriteGenerator.LoadAnimator("SwampGoblinAnimator");
                rb.gravityScale = 5f; col.size = new Vector2(0.8f, 0.9f); health.SetMaxHealth(4, true);
                go.AddComponent<EnemyAI>().Configure(EnemyAI.EnemyArchetype.Charger, 2.8f, 1, 8.0f, 2.0f, def.patrolDist);
                break;
            case LevelDefinitions.EnemyDef.Kind.SwampBat:
                sr.sprite = ProceduralSpriteGenerator.LoadSprite("Enemy_SwampBat_0");
                anim.runtimeAnimatorController = ProceduralSpriteGenerator.LoadAnimator("SwampBatAnimator");
                rb.gravityScale = 0f; col.isTrigger = true; col.size = new Vector2(0.8f, 0.7f); health.SetMaxHealth(3, true);
                go.AddComponent<FlyingEnemyAI>().Configure(3.2f, 1, false, new Color(0.45f, 0.95f, 0.3f), projAcid);
                break;
            case LevelDefinitions.EnemyDef.Kind.FrostGolem:
                sr.sprite = ProceduralSpriteGenerator.LoadSprite("Enemy_FrostGolem_0");
                anim.runtimeAnimatorController = ProceduralSpriteGenerator.LoadAnimator("FrostGolemAnimator");
                rb.gravityScale = 5f; col.size = new Vector2(0.85f, 0.95f); health.SetMaxHealth(5, true);
                go.AddComponent<EnemyAI>().Configure(EnemyAI.EnemyArchetype.Ranged, 2.3f, 1, 9.0f, 6.5f, def.patrolDist, projIce, new Color(0.35f, 0.88f, 1f));
                break;
            case LevelDefinitions.EnemyDef.Kind.FrostWisp:
                sr.sprite = ProceduralSpriteGenerator.LoadSprite("Enemy_FrostWisp_0");
                anim.runtimeAnimatorController = ProceduralSpriteGenerator.LoadAnimator("FrostWispAnimator");
                rb.gravityScale = 0f; col.isTrigger = true; col.size = new Vector2(0.75f, 0.75f); health.SetMaxHealth(4, true);
                go.AddComponent<FlyingEnemyAI>().Configure(3.0f, 1, true, new Color(0.35f, 0.88f, 1f), projIce);
                break;
            case LevelDefinitions.EnemyDef.Kind.FireKnight:
                sr.sprite = ProceduralSpriteGenerator.LoadSprite("Enemy_FireKnight_0");
                anim.runtimeAnimatorController = ProceduralSpriteGenerator.LoadAnimator("FireKnightAnimator");
                rb.gravityScale = 5f; col.size = new Vector2(0.85f, 1.0f); health.SetMaxHealth(6, true);
                go.AddComponent<EnemyAI>().Configure(EnemyAI.EnemyArchetype.Charger, 3.2f, 1, 9.5f, 2.4f, def.patrolDist);
                break;
            case LevelDefinitions.EnemyDef.Kind.FireImp:
                sr.sprite = ProceduralSpriteGenerator.LoadSprite("Enemy_FireImp_0");
                anim.runtimeAnimatorController = ProceduralSpriteGenerator.LoadAnimator("FireImpAnimator");
                rb.gravityScale = 0f; col.isTrigger = true; col.size = new Vector2(0.8f, 0.8f); health.SetMaxHealth(4, true);
                go.AddComponent<FlyingEnemyAI>().Configure(3.6f, 1, true, new Color(1f, 0.35f, 0.1f), projFire);
                break;

            // ─── 4 BOSSES ─────────────────────────────────────────
            case LevelDefinitions.EnemyDef.Kind.BossKingPig:
                {
                    Sprite kingSpr = LoadFirstSubSprite("Assets/Locations/Location 1/Sprites/02-King Pig/Idle (38x28).png");
                    var kingCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animators/Generated/KingPigAnimator.controller");
                    if (kingSpr != null)
                    {
                        sr.sprite = kingSpr;
                        if (kingCtrl != null) anim.runtimeAnimatorController = kingCtrl;
                        // At 32 PPU King Pig is ~0.66u tall -> scale 2.8 = ~1.85u (imposing boss!)
                        go.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
                        col.size = new Vector2(0.62f, 0.68f);
                        sr.color = Color.white;
                    }
                    else
                    {
                        var pigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Locations/Location 1/Prefabs/Pig.prefab");
                        if (pigPrefab != null)
                        {
                            var pigSr = pigPrefab.GetComponent<SpriteRenderer>();
                            if (pigSr != null) sr.sprite = pigSr.sprite;
                            var pigAnim = pigPrefab.GetComponent<Animator>();
                            if (pigAnim != null && pigAnim.runtimeAnimatorController != null)
                                anim.runtimeAnimatorController = pigAnim.runtimeAnimatorController;
                        }
                        else
                        {
                            sr.sprite = ProceduralSpriteGenerator.LoadSprite("Boss_SwampGuardian_0");
                        }
                        go.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
                        sr.color = new Color(1f, 0.92f, 0.55f); // Royal golden tint
                    }
                    rb.gravityScale = 5f; col.size = new Vector2(0.75f, 0.72f);
                    go.AddComponent<BossAI>().Configure(BossAI.BossVariant.KingPig, "Król Świń", 18, 1, false, new Color(1f, 0.55f, 0.12f), projBomb);
                    break;
                }
            case LevelDefinitions.EnemyDef.Kind.BossSwampGuardian:
                sr.sprite = ProceduralSpriteGenerator.LoadSprite("Boss_SwampGuardian_0");
                anim.runtimeAnimatorController = ProceduralSpriteGenerator.LoadAnimator("SwampGuardianAnimator");
                go.transform.localScale = new Vector3(1.8f, 1.8f, 1f);
                rb.gravityScale = 5f; col.size = new Vector2(1.2f, 1.3f);
                go.AddComponent<BossAI>().Configure(BossAI.BossVariant.SwampGuardian, "Strażnik Bagien", 24, 1, false, new Color(0.35f, 1f, 0.28f), projAcid);
                break;
            case LevelDefinitions.EnemyDef.Kind.BossFrostKing:
                sr.sprite = ProceduralSpriteGenerator.LoadSprite("Boss_FrostKing_0");
                anim.runtimeAnimatorController = ProceduralSpriteGenerator.LoadAnimator("FrostKingAnimator");
                go.transform.localScale = new Vector3(1.9f, 1.9f, 1f);
                rb.gravityScale = 5f; col.size = new Vector2(1.2f, 1.4f);
                go.AddComponent<BossAI>().Configure(BossAI.BossVariant.FrostKing, "Król Mrozu", 30, 1, false, new Color(0.38f, 0.88f, 1f), projIce);
                break;
            case LevelDefinitions.EnemyDef.Kind.BossAshLord:
                sr.sprite = ProceduralSpriteGenerator.LoadSprite("Boss_AshLord_0");
                anim.runtimeAnimatorController = ProceduralSpriteGenerator.LoadAnimator("AshLordAnimator");
                go.transform.localScale = new Vector3(2.1f, 2.1f, 1f);
                rb.gravityScale = 5f; col.size = new Vector2(1.4f, 1.55f);
                go.AddComponent<BossAI>().Configure(BossAI.BossVariant.AshLord, "Władca Popiołów", 40, 1, true, new Color(1f, 0.32f, 0.08f), projFire);
                break;
        }

        return go;
    }

    private static void CreatePickup(LevelDefinitions.PickupDef pk, Transform parent)
    {
        GameObject go = new GameObject($"Pickup_{pk.type}");
        go.transform.SetParent(parent);
        go.transform.position = new Vector3(pk.x, pk.y, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = 10;
        sr.sprite = pk.type switch
        {
            PickupItem.PickupType.BowUnlock => ProceduralSpriteGenerator.LoadSprite("Pickup_Bow"),
            PickupItem.PickupType.GreatswordUnlock => ProceduralSpriteGenerator.LoadSprite("Pickup_Greatsword"),
            PickupItem.PickupType.DamagePowerUp => ProceduralSpriteGenerator.LoadSprite("Pickup_PowerUp"),
            PickupItem.PickupType.HealthRestore => ProceduralSpriteGenerator.LoadSprite("Pickup_Heart"),
            PickupItem.PickupType.MaxHealthUp => ProceduralSpriteGenerator.LoadSprite("Pickup_MaxHeart"),
            _ => ProceduralSpriteGenerator.LoadSprite("Pickup_PowerUp")
        };

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.55f;

        var item = go.AddComponent<PickupItem>();
        item.Configure(pk.type, 1);
    }

    private static void CreateDoor(Vector2 pos, string nextSceneName, bool isFinal, Transform parent)
    {
        GameObject go = new GameObject("LevelEndDoor");
        if (parent != null) go.transform.SetParent(parent);
        go.transform.position = new Vector3(pos.x, pos.y + 0.75f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        Sprite closed = ProceduralSpriteGenerator.LoadSprite("Door_Closed");
        Sprite open = ProceduralSpriteGenerator.LoadSprite("Door_Open");
        sr.sprite = closed;
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = 3;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.4f, 1.9f);

        var end = go.AddComponent<LevelEnd>();
        var so = new SerializedObject(end);
        so.FindProperty("nextSceneName").stringValue = nextSceneName ?? "";
        so.FindProperty("isFinalLevel").boolValue = isFinal;
        so.FindProperty("closedSprite").objectReferenceValue = closed;
        so.FindProperty("openSprite").objectReferenceValue = open;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ─── STEP 4: MAIN MENU & BUILD SETTINGS ───────────────────────

    private static void BuildMainMenuScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.backgroundColor = new Color(0.06f, 0.05f, 0.1f, 1f);
        camGo.AddComponent<AudioListener>();

        GameObject menuGo = new GameObject("MainMenuUI");
        menuGo.AddComponent<MainMenuUI>();

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
    }

    private static void ConfigureBuildSettings()
    {
        var scenePaths = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Entry.unity", true),
        };

        for (int i = 0; i < GameManager.AllLevelScenes.Length; i++)
        {
            int loc = (i / 5) + 1;
            string name = GameManager.AllLevelScenes[i];
            string path = $"Assets/Scenes/Location{loc}/{name}.unity";
            if (File.Exists(path))
                scenePaths.Add(new EditorBuildSettingsScene(path, true));
        }

        EditorBuildSettings.scenes = scenePaths.ToArray();
    }

    private static System.Type FindLight2DType()
    {
        var t = System.Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.2D.Runtime");
        if (t != null) return t;
        t = System.Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
        if (t != null) return t;
        foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            t = asm.GetType("UnityEngine.Rendering.Universal.Light2D");
            if (t != null) return t;
        }
        return null;
    }

    private static void EnsureDir(string path)
    {
        if (!Directory.Exists(path)) Directory.CreateDirectory(path);
    }
}
#endif
