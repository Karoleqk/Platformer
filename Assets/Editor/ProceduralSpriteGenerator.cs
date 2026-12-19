#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Generates crisp pixel-art PNG sprites (Player Knight, Pickups, Traps, Doors,
/// 4 Location tiles/backgrounds, Enemies, Flying units, and Bosses) and saves them
/// under Assets/Sprites/Generated/ (and Resources/Generated/ for Arrow fallback).
/// </summary>
public static class ProceduralSpriteGenerator
{
    public const string OUT_DIR = "Assets/Sprites/Generated";
    public const string RES_DIR = "Assets/Resources/Generated";
    public const string ANIM_DIR = "Assets/Animators/Generated";

    public static void GenerateAll()
    {
        EnsureDir(OUT_DIR);
        EnsureDir(RES_DIR);
        EnsureDir(ANIM_DIR);

        // 1. Player Knight frames (32x32 at 22 PPU -> heroic ~1.45 world units tall!)
        SaveSprite("Player_Idle_0", DrawKnight(0, false, false, false), 22f);
        SaveSprite("Player_Idle_1", DrawKnight(1, false, false, false), 22f);
        SaveSprite("Player_Run_0", DrawKnight(0, true, false, false), 22f);
        SaveSprite("Player_Run_1", DrawKnight(1, true, false, false), 22f);
        SaveSprite("Player_Attack_0", DrawKnight(0, false, true, false), 22f);
        SaveSprite("Player_Attack_1", DrawKnight(1, false, true, false), 22f);
        SaveSprite("Player_Jump", DrawKnight(2, false, false, false), 22f);
        SaveSprite("Player_Fall", DrawKnight(3, false, false, false), 22f);
        SaveSprite("Player_Hurt", DrawKnight(0, false, false, true), 22f);
        SaveSprite("Player_Death", DrawKnightDead(), 22f);

        // 2. Weapons & Pickups
        var arrowTex = DrawArrow();
        SaveSprite("Arrow", arrowTex, 20f, false);
        SavePngRaw(Path.Combine(RES_DIR, "Arrow.png"), arrowTex, 20f, true);
        SaveSprite("Pickup_Bow", DrawBowPickup(), 28f);
        SaveSprite("Pickup_Greatsword", DrawGreatswordPickup(), 28f);
        SaveSprite("Pickup_PowerUp", DrawPowerUpGem(), 28f);
        SaveSprite("Pickup_Heart", DrawHeartPickup(new Color(0.95f, 0.2f, 0.28f)), 24f);
        SaveSprite("Pickup_MaxHeart", DrawHeartPickup(new Color(0.25f, 0.95f, 0.55f)), 24f);

        // 3. Doors, Checkpoints & Traps
        SaveSprite("Door_Closed", DrawDoor(false), 32f);
        SaveSprite("Door_Open", DrawDoor(true), 32f);
        SaveSprite("Checkpoint_Stone", DrawCheckpoint(), 32f);
        SaveSprite("Trap_Spike", DrawSpike(), 32f);
        SaveSprite("Trap_FallingRock", DrawFallingRock(), 32f);
        SaveSprite("Trap_Cannon", DrawCannon(), 32f);
        SaveSprite("Trap_CannonBall", DrawOrb(16, new Color(0.25f, 0.25f, 0.3f), new Color(0.6f, 0.62f, 0.68f)), 20f);

        // 4. Tiles, Moving Platforms, 2-Layer Parallax Backgrounds & Environmental Props for all 4 Locations
        // Loc 1: Castle (bright moody twilight sky with golden moon!)
        SaveSprite("Tile_Loc1_Top", DrawTileTop(new Color(0.5f, 0.46f, 0.54f), new Color(0.7f, 0.65f, 0.74f), new Color(0.32f, 0.28f, 0.36f)), 32f);
        SaveSprite("Tile_Loc1_Fill", DrawTileFill(new Color(0.36f, 0.33f, 0.4f), new Color(0.22f, 0.2f, 0.26f)), 32f);
        SaveSprite("Platform_Loc1", DrawPlatform(new Color(0.74f, 0.5f, 0.26f), new Color(0.42f, 0.25f, 0.12f)), 32f);
        SaveSprite("BG_Loc1", DrawBackground(new Color(0.24f, 0.21f, 0.36f), new Color(0.42f, 0.32f, 0.48f), new Color(0.18f, 0.15f, 0.26f), 0), 32f);
        SaveSprite("BG_Near_Loc1", DrawNearParallax(0, new Color(0.16f, 0.13f, 0.22f, 0.9f)), 32f);
        SaveSprite("Prop_A_Loc1", DrawBanner(new Color(0.78f, 0.16f, 0.2f), new Color(0.96f, 0.8f, 0.28f)), 24f);
        SaveSprite("Prop_B_Loc1", DrawTorch(new Color(1f, 0.68f, 0.18f)), 28f);
        SaveSprite("Prop_C_Loc1", DrawCrate(new Color(0.62f, 0.4f, 0.2f)), 28f);

        // Loc 2: Dark Forest / Swamp (emerald misty woodland!)
        SaveSprite("Tile_Loc2_Top", DrawTileTop(new Color(0.34f, 0.26f, 0.18f), new Color(0.28f, 0.68f, 0.3f), new Color(0.15f, 0.4f, 0.18f)), 32f);
        SaveSprite("Tile_Loc2_Fill", DrawTileFill(new Color(0.26f, 0.2f, 0.15f), new Color(0.14f, 0.11f, 0.08f)), 32f);
        SaveSprite("Platform_Loc2", DrawPlatform(new Color(0.44f, 0.64f, 0.28f), new Color(0.26f, 0.18f, 0.1f)), 32f);
        SaveSprite("BG_Loc2", DrawBackground(new Color(0.11f, 0.24f, 0.18f), new Color(0.22f, 0.42f, 0.26f), new Color(0.08f, 0.16f, 0.12f), 1), 32f);
        SaveSprite("BG_Near_Loc2", DrawNearParallax(1, new Color(0.06f, 0.14f, 0.09f, 0.9f)), 32f);
        SaveSprite("Prop_A_Loc2", DrawTree(new Color(0.28f, 0.2f, 0.12f), new Color(0.18f, 0.54f, 0.24f)), 22f);
        SaveSprite("Prop_B_Loc2", DrawMushroom(new Color(0.42f, 0.95f, 0.38f)), 26f);
        SaveSprite("Prop_C_Loc2", DrawTorch(new Color(0.45f, 0.98f, 0.45f)), 28f);

        // Loc 3: Ice Cave (crisp bright glacial cavern!)
        SaveSprite("Tile_Loc3_Top", DrawTileTop(new Color(0.32f, 0.52f, 0.74f), new Color(0.9f, 0.96f, 1f), new Color(0.48f, 0.76f, 0.96f)), 32f);
        SaveSprite("Tile_Loc3_Fill", DrawTileFill(new Color(0.24f, 0.4f, 0.6f), new Color(0.12f, 0.24f, 0.4f)), 32f);
        SaveSprite("Platform_Loc3", DrawPlatform(new Color(0.75f, 0.92f, 1f), new Color(0.28f, 0.54f, 0.78f)), 32f);
        SaveSprite("BG_Loc3", DrawBackground(new Color(0.14f, 0.28f, 0.46f), new Color(0.3f, 0.52f, 0.74f), new Color(0.1f, 0.2f, 0.36f), 2), 32f);
        SaveSprite("BG_Near_Loc3", DrawNearParallax(2, new Color(0.08f, 0.18f, 0.32f, 0.88f)), 32f);
        SaveSprite("Prop_A_Loc3", DrawTree(new Color(0.38f, 0.32f, 0.28f), new Color(0.72f, 0.92f, 1f)), 22f);
        SaveSprite("Prop_B_Loc3", DrawCrystal(new Color(0.42f, 0.9f, 1f)), 26f);
        SaveSprite("Prop_C_Loc3", DrawBanner(new Color(0.2f, 0.52f, 0.88f), new Color(0.88f, 0.98f, 1f)), 24f);

        // Loc 4: Volcanic Fortress (vivid fiery magma sky!)
        SaveSprite("Tile_Loc4_Top", DrawTileTop(new Color(0.28f, 0.18f, 0.2f), new Color(1f, 0.44f, 0.12f), new Color(0.52f, 0.2f, 0.16f)), 32f);
        SaveSprite("Tile_Loc4_Fill", DrawTileFill(new Color(0.22f, 0.14f, 0.15f), new Color(0.1f, 0.06f, 0.07f)), 32f);
        SaveSprite("Platform_Loc4", DrawPlatform(new Color(0.54f, 0.26f, 0.2f), new Color(1f, 0.42f, 0.12f)), 32f);
        SaveSprite("BG_Loc4", DrawBackground(new Color(0.34f, 0.09f, 0.08f), new Color(0.62f, 0.2f, 0.1f), new Color(0.18f, 0.05f, 0.06f), 3), 32f);
        SaveSprite("BG_Near_Loc4", DrawNearParallax(3, new Color(0.14f, 0.04f, 0.05f, 0.92f)), 32f);
        SaveSprite("Prop_A_Loc4", DrawBanner(new Color(0.88f, 0.22f, 0.08f), new Color(1f, 0.84f, 0.22f)), 24f);
        SaveSprite("Prop_B_Loc4", DrawTorch(new Color(1f, 0.42f, 0.08f)), 26f);
        SaveSprite("Prop_C_Loc4", DrawCrystal(new Color(1f, 0.48f, 0.14f)), 26f);

        // 5. Enemies (Loc 2, 3, 4 ground + flying)
        SaveSprite("Enemy_SwampGoblin_0", DrawBipedEnemy(32, new Color(0.32f, 0.68f, 0.24f), new Color(0.18f, 0.32f, 0.14f), new Color(1f, 0.9f, 0.2f), 0), 32f);
        SaveSprite("Enemy_SwampGoblin_1", DrawBipedEnemy(32, new Color(0.32f, 0.68f, 0.24f), new Color(0.18f, 0.32f, 0.14f), new Color(1f, 0.9f, 0.2f), 1), 32f);
        SaveSprite("Enemy_SwampBat_0", DrawFlyingEnemy(28, new Color(0.34f, 0.22f, 0.42f), new Color(0.48f, 0.92f, 0.32f), 0), 28f);
        SaveSprite("Enemy_SwampBat_1", DrawFlyingEnemy(28, new Color(0.34f, 0.22f, 0.42f), new Color(0.48f, 0.92f, 0.32f), 1), 28f);

        SaveSprite("Enemy_FrostGolem_0", DrawBipedEnemy(32, new Color(0.55f, 0.82f, 0.96f), new Color(0.26f, 0.44f, 0.65f), new Color(0.95f, 1f, 1f), 0), 32f);
        SaveSprite("Enemy_FrostGolem_1", DrawBipedEnemy(32, new Color(0.55f, 0.82f, 0.96f), new Color(0.26f, 0.44f, 0.65f), new Color(0.95f, 1f, 1f), 1), 32f);
        SaveSprite("Enemy_FrostWisp_0", DrawFlyingEnemy(28, new Color(0.45f, 0.82f, 1f), new Color(1f, 1f, 1f), 0), 28f);
        SaveSprite("Enemy_FrostWisp_1", DrawFlyingEnemy(28, new Color(0.45f, 0.82f, 1f), new Color(1f, 1f, 1f), 1), 28f);

        SaveSprite("Enemy_FireKnight_0", DrawBipedEnemy(32, new Color(0.36f, 0.16f, 0.16f), new Color(0.85f, 0.28f, 0.1f), new Color(1f, 0.88f, 0.22f), 0), 32f);
        SaveSprite("Enemy_FireKnight_1", DrawBipedEnemy(32, new Color(0.36f, 0.16f, 0.16f), new Color(0.85f, 0.28f, 0.1f), new Color(1f, 0.88f, 0.22f), 1), 32f);
        SaveSprite("Enemy_FireImp_0", DrawFlyingEnemy(28, new Color(0.92f, 0.26f, 0.1f), new Color(1f, 0.9f, 0.25f), 0), 28f);
        SaveSprite("Enemy_FireImp_1", DrawFlyingEnemy(28, new Color(0.92f, 0.26f, 0.1f), new Color(1f, 0.9f, 0.25f), 1), 28f);

        // 6. Bosses (Loc 2, 3, 4 — Loc 1 uses existing King Pig!)
        SaveSprite("Boss_SwampGuardian_0", DrawBoss(48, new Color(0.24f, 0.56f, 0.22f), new Color(0.15f, 0.25f, 0.12f), new Color(0.75f, 1f, 0.2f), 0), 32f);
        SaveSprite("Boss_SwampGuardian_1", DrawBoss(48, new Color(0.24f, 0.56f, 0.22f), new Color(0.15f, 0.25f, 0.12f), new Color(0.75f, 1f, 0.2f), 1), 32f);
        SaveSprite("Boss_FrostKing_0", DrawBoss(48, new Color(0.45f, 0.78f, 0.98f), new Color(0.18f, 0.34f, 0.58f), new Color(0.95f, 1f, 1f), 0), 32f);
        SaveSprite("Boss_FrostKing_1", DrawBoss(48, new Color(0.45f, 0.78f, 0.98f), new Color(0.18f, 0.34f, 0.58f), new Color(0.95f, 1f, 1f), 1), 32f);
        SaveSprite("Boss_AshLord_0", DrawBoss(56, new Color(0.22f, 0.1f, 0.12f), new Color(0.92f, 0.24f, 0.08f), new Color(1f, 0.88f, 0.22f), 0), 32f);
        SaveSprite("Boss_AshLord_1", DrawBoss(56, new Color(0.22f, 0.1f, 0.12f), new Color(0.92f, 0.24f, 0.08f), new Color(1f, 0.88f, 0.22f), 1), 32f);

        // 7. Projectiles
        SaveSprite("Proj_Acid", DrawOrb(16, new Color(0.32f, 0.95f, 0.24f), new Color(0.85f, 1f, 0.6f)), 24f);
        SaveSprite("Proj_Ice", DrawOrb(16, new Color(0.35f, 0.82f, 1f), Color.white), 24f);
        SaveSprite("Proj_Fire", DrawOrb(16, new Color(1f, 0.32f, 0.08f), new Color(1f, 0.92f, 0.3f)), 24f);
        SaveSprite("Proj_Bomb", DrawOrb(16, new Color(0.18f, 0.18f, 0.22f), new Color(1f, 0.58f, 0.1f)), 24f);

        AssetDatabase.Refresh();
        BuildAnimators();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ProceduralSpriteGenerator] Wygenerowano wszystkie sprite'y pixel-art i kontrolery animacji!");
    }

    public static Sprite LoadSprite(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{OUT_DIR}/{name}.png");
    }

    public static RuntimeAnimatorController LoadAnimator(string name)
    {
        return AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{ANIM_DIR}/{name}.controller");
    }

    // ─── ANIMATOR CONTROLLERS ─────────────────────────────────────

    private static void BuildAnimators()
    {
        BuildPlayerAnimator();
        BuildSimpleEnemyAnimator("SwampGoblin", "Enemy_SwampGoblin_0", "Enemy_SwampGoblin_1", 0.22f);
        BuildSimpleEnemyAnimator("SwampBat", "Enemy_SwampBat_0", "Enemy_SwampBat_1", 0.14f);
        BuildSimpleEnemyAnimator("FrostGolem", "Enemy_FrostGolem_0", "Enemy_FrostGolem_1", 0.26f);
        BuildSimpleEnemyAnimator("FrostWisp", "Enemy_FrostWisp_0", "Enemy_FrostWisp_1", 0.16f);
        BuildSimpleEnemyAnimator("FireKnight", "Enemy_FireKnight_0", "Enemy_FireKnight_1", 0.2f);
        BuildSimpleEnemyAnimator("FireImp", "Enemy_FireImp_0", "Enemy_FireImp_1", 0.12f);
        BuildSimpleEnemyAnimator("SwampGuardian", "Boss_SwampGuardian_0", "Boss_SwampGuardian_1", 0.28f);
        BuildSimpleEnemyAnimator("FrostKing", "Boss_FrostKing_0", "Boss_FrostKing_1", 0.26f);
        BuildSimpleEnemyAnimator("AshLord", "Boss_AshLord_0", "Boss_AshLord_1", 0.22f);
    }

    private static void BuildPlayerAnimator()
    {
        string path = $"{ANIM_DIR}/PlayerAnimator.controller";
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Death", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("IsDead", AnimatorControllerParameterType.Bool);

        var sm = ctrl.layers[0].stateMachine;

        var idleClip = CreateSpriteClip("Player_Idle", new[] { "Player_Idle_0", "Player_Idle_1" }, 0.35f, true);
        var runClip = CreateSpriteClip("Player_Run", new[] { "Player_Run_0", "Player_Run_1" }, 0.14f, true);
        var jumpClip = CreateSpriteClip("Player_Jump", new[] { "Player_Jump" }, 0.2f, false);
        var fallClip = CreateSpriteClip("Player_Fall", new[] { "Player_Fall" }, 0.2f, false);
        var atkClip = CreateSpriteClip("Player_Attack", new[] { "Player_Attack_0", "Player_Attack_1" }, 0.1f, false);
        var hurtClip = CreateSpriteClip("Player_Hurt", new[] { "Player_Hurt" }, 0.2f, false);
        var deathClip = CreateSpriteClip("Player_Death", new[] { "Player_Death" }, 0.5f, false);

        var sIdle = sm.AddState("Idle"); sIdle.motion = idleClip;
        var sRun = sm.AddState("Run"); sRun.motion = runClip;
        var sJump = sm.AddState("Jump"); sJump.motion = jumpClip;
        var sFall = sm.AddState("Fall"); sFall.motion = fallClip;
        var sAtk = sm.AddState("Attack"); sAtk.motion = atkClip;
        var sHurt = sm.AddState("Hurt"); sHurt.motion = hurtClip;
        var sDead = sm.AddState("Death"); sDead.motion = deathClip;
        sm.defaultState = sIdle;

        var tIdleRun = sIdle.AddTransition(sRun); tIdleRun.hasExitTime = false; tIdleRun.duration = 0f; tIdleRun.AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed");
        var tRunIdle = sRun.AddTransition(sIdle); tRunIdle.hasExitTime = false; tRunIdle.duration = 0f; tRunIdle.AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed");

        var tAnyJump = sm.AddAnyStateTransition(sJump); tAnyJump.hasExitTime = false; tAnyJump.duration = 0f;
        tAnyJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
        tAnyJump.AddCondition(AnimatorConditionMode.Greater, 0.2f, "VerticalVelocity");
        tAnyJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");

        var tJumpFall = sJump.AddTransition(sFall); tJumpFall.hasExitTime = false; tJumpFall.duration = 0f;
        tJumpFall.AddCondition(AnimatorConditionMode.Less, 0f, "VerticalVelocity");

        var tFallIdle = sFall.AddTransition(sIdle); tFallIdle.hasExitTime = false; tFallIdle.duration = 0f;
        tFallIdle.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");

        var tJumpIdle = sJump.AddTransition(sIdle); tJumpIdle.hasExitTime = false; tJumpIdle.duration = 0f;
        tJumpIdle.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");

        var tAnyAtk = sm.AddAnyStateTransition(sAtk); tAnyAtk.hasExitTime = false; tAnyAtk.duration = 0f;
        tAnyAtk.AddCondition(AnimatorConditionMode.If, 0, "Attack");
        tAnyAtk.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
        var tAtkBack = sAtk.AddTransition(sIdle); tAtkBack.hasExitTime = true; tAtkBack.exitTime = 0.95f; tAtkBack.duration = 0f;

        var tAnyHurt = sm.AddAnyStateTransition(sHurt); tAnyHurt.hasExitTime = false; tAnyHurt.duration = 0f;
        tAnyHurt.AddCondition(AnimatorConditionMode.If, 0, "Hurt");
        tAnyHurt.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
        var tHurtBack = sHurt.AddTransition(sIdle); tHurtBack.hasExitTime = true; tHurtBack.exitTime = 0.9f; tHurtBack.duration = 0f;

        var tAnyDead = sm.AddAnyStateTransition(sDead); tAnyDead.hasExitTime = false; tAnyDead.duration = 0f;
        tAnyDead.AddCondition(AnimatorConditionMode.If, 0, "Death");
    }

    private static void BuildSimpleEnemyAnimator(string name, string frame0, string frame1, float frameTime)
    {
        string path = $"{ANIM_DIR}/{name}Animator.controller";
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);

        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Death", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("IsDead", AnimatorControllerParameterType.Bool);

        var sm = ctrl.layers[0].stateMachine;
        var clip = CreateSpriteClip($"{name}_Loop", new[] { frame0, frame1 }, frameTime, true);
        var state = sm.AddState("Loop");
        state.motion = clip;
        sm.defaultState = state;
    }

    private static AnimationClip CreateSpriteClip(string clipName, string[] spriteNames, float frameDuration, bool loop)
    {
        string path = $"{ANIM_DIR}/{clipName}.anim";
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);

        AnimationClip clip = new AnimationClip { name = clipName, frameRate = 60f };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");

        var keys = new ObjectReferenceKeyframe[spriteNames.Length + 1];
        for (int i = 0; i < spriteNames.Length; i++)
        {
            keys[i] = new ObjectReferenceKeyframe
            {
                time = i * frameDuration,
                value = LoadSprite(spriteNames[i])
            };
        }
        keys[spriteNames.Length] = new ObjectReferenceKeyframe
        {
            time = spriteNames.Length * frameDuration,
            value = LoadSprite(spriteNames[spriteNames.Length - 1])
        };

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    // ─── PIXEL ART DRAWING HELPERS ────────────────────────────────

    private static Texture2D NewTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] clear = new Color[w * h];
        tex.SetPixels(clear);
        return tex;
    }

    private static void RectFill(Texture2D tex, int x, int y, int w, int h, Color c)
    {
        for (int py = Mathf.Max(0, y); py < Mathf.Min(tex.height, y + h); py++)
            for (int px = Mathf.Max(0, x); px < Mathf.Min(tex.width, x + w); px++)
                tex.SetPixel(px, py, c);
    }

    private static void SaveSprite(string name, Texture2D tex, float ppu, bool destroyAfter = true)
    {
        string path = $"{OUT_DIR}/{name}.png";
        SavePngRaw(path, tex, ppu, destroyAfter);
    }

    private static void SavePngRaw(string path, Texture2D tex, float ppu, bool destroyAfter = true)
    {
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        if (destroyAfter) Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = ppu;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
    }

    private static void EnsureDir(string path)
    {
        if (!Directory.Exists(path)) Directory.CreateDirectory(path);
    }

    // ─── SPRITE ARTISTS ───────────────────────────────────────────

    private static Texture2D DrawKnight(int pose, bool run, bool attack, bool hurt)
    {
        var t = NewTex(32, 32);
        Color armor = hurt ? new Color(1f, 0.35f, 0.35f) : new Color(0.76f, 0.82f, 0.9f);
        Color dark = hurt ? new Color(0.7f, 0.15f, 0.15f) : new Color(0.32f, 0.38f, 0.48f);
        Color cape = new Color(0.84f, 0.18f, 0.22f);
        Color visor = new Color(0.1f, 0.12f, 0.18f);
        Color gold = new Color(0.95f, 0.78f, 0.25f);
        Color blade = new Color(0.94f, 0.96f, 1f);

        int bob = (!run && pose == 1) ? 1 : 0;
        int legOff = run ? (pose == 0 ? 2 : -2) : (pose == 2 ? 2 : 0);

        // Cape
        RectFill(t, 6, 8 + bob, 6, 13, cape);
        RectFill(t, 4, 6 + bob, 4, 9, new Color(0.65f, 0.12f, 0.16f));

        // Legs
        RectFill(t, 11 + legOff, 2, 4, 7, dark);
        RectFill(t, 17 - legOff, 2, 4, 7, dark);
        RectFill(t, 11 + legOff, 2, 4, 2, visor);
        RectFill(t, 17 - legOff, 2, 4, 2, visor);

        // Torso
        RectFill(t, 10, 9 + bob, 12, 10, armor);
        RectFill(t, 10, 9 + bob, 12, 2, dark);
        RectFill(t, 11, 13 + bob, 10, 2, gold);

        // Helmet
        RectFill(t, 10, 19 + bob, 12, 9, armor);
        RectFill(t, 10, 26 + bob, 12, 2, gold);
        RectFill(t, 13, 28 + bob, 6, 3, cape); // plume
        RectFill(t, 15, 22 + bob, 7, 3, visor); // visor slit
        RectFill(t, 19, 23 + bob, 2, 1, new Color(0.55f, 0.9f, 1f)); // eye gleam

        // Sword
        if (attack)
        {
            RectFill(t, 21, 14, 3, 4, gold);
            RectFill(t, 23, 14, 9, 3, blade);
            RectFill(t, 29, 13, 3, 5, new Color(1f, 0.95f, 0.6f, 0.9f));
        }
        else
        {
            RectFill(t, 22, 12 + bob, 3, 3, gold);
            RectFill(t, 23, 15 + bob, 2, 11, blade);
        }
        return t;
    }

    private static Texture2D DrawKnightDead()
    {
        var t = NewTex(32, 32);
        RectFill(t, 4, 2, 22, 6, new Color(0.75f, 0.2f, 0.2f));
        RectFill(t, 6, 4, 16, 7, new Color(0.6f, 0.65f, 0.72f));
        RectFill(t, 20, 4, 8, 8, new Color(0.72f, 0.78f, 0.85f));
        RectFill(t, 24, 7, 3, 2, new Color(0.1f, 0.1f, 0.15f));
        return t;
    }

    private static Texture2D DrawArrow()
    {
        var t = NewTex(20, 8);
        RectFill(t, 2, 3, 14, 2, new Color(0.65f, 0.42f, 0.2f));
        RectFill(t, 15, 2, 3, 4, new Color(0.88f, 0.94f, 1f));
        RectFill(t, 18, 3, 2, 2, Color.white);
        RectFill(t, 1, 1, 3, 2, new Color(0.95f, 0.3f, 0.25f));
        RectFill(t, 1, 5, 3, 2, new Color(0.95f, 0.3f, 0.25f));
        return t;
    }

    private static Texture2D DrawBowPickup()
    {
        var t = NewTex(28, 28);
        Color wood = new Color(0.72f, 0.46f, 0.2f);
        Color glow = new Color(0.45f, 0.9f, 1f);
        Color str = new Color(0.95f, 0.95f, 0.95f);
        for (int i = 0; i < 16; i++)
        {
            int y = 6 + i;
            int curve = (int)(Mathf.Sin((i / 15f) * Mathf.PI) * 7f);
            RectFill(t, 10 + curve, y, 3, 2, wood);
            t.SetPixel(10, y, str);
        }
        RectFill(t, 7, 13, 16, 2, glow);
        RectFill(t, 21, 12, 3, 4, Color.white);
        return t;
    }

    private static Texture2D DrawGreatswordPickup()
    {
        var t = NewTex(32, 32);
        Color blade = new Color(0.92f, 0.96f, 1f);
        Color edge = new Color(1f, 0.68f, 0.2f);
        Color grip = new Color(0.42f, 0.24f, 0.14f);
        Color guard = new Color(0.95f, 0.78f, 0.25f);
        // Diagonal massive greatsword blade
        for (int i = 0; i < 18; i++)
        {
            int px = 10 + i;
            int py = 10 + i;
            RectFill(t, px - 2, py - 1, 5, 4, blade);
            RectFill(t, px - 2, py + 2, 3, 2, edge);
        }
        // Crossguard & hilt
        RectFill(t, 6, 8, 9, 3, guard);
        RectFill(t, 8, 6, 3, 9, guard);
        RectFill(t, 3, 3, 5, 5, grip);
        RectFill(t, 2, 2, 3, 3, guard);
        return t;
    }

    private static Texture2D DrawPowerUpGem()
    {
        var t = NewTex(28, 28);
        Color outer = new Color(0.95f, 0.55f, 0.08f);
        Color mid = new Color(1f, 0.85f, 0.2f);
        Color core = new Color(1f, 0.98f, 0.78f);
        for (int y = 0; y < 28; y++)
            for (int x = 0; x < 28; x++)
            {
                int d = Mathf.Abs(x - 14) + Mathf.Abs(y - 14);
                if (d <= 4) t.SetPixel(x, y, core);
                else if (d <= 8) t.SetPixel(x, y, mid);
                else if (d <= 10) t.SetPixel(x, y, outer);
            }
        return t;
    }

    private static Texture2D DrawHeartPickup(Color fill)
    {
        var t = NewTex(22, 20);
        Color b = new Color(0.15f, 0.06f, 0.08f);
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
        for (int y = 0; y < 10; y++)
            for (int x = 0; x < 11; x++)
            {
                int v = map[9 - y, x];
                if (v == 0) continue;
                RectFill(t, x * 2, y * 2, 2, 2, v == 2 ? fill : b);
            }
        return t;
    }

    private static Texture2D DrawDoor(bool open)
    {
        var t = NewTex(36, 48);
        Color frame = new Color(0.32f, 0.28f, 0.36f);
        Color trim = new Color(0.9f, 0.74f, 0.28f);
        RectFill(t, 2, 0, 32, 46, frame);
        RectFill(t, 5, 0, 26, 42, open ? new Color(0.25f, 0.95f, 0.55f, 0.92f) : new Color(0.38f, 0.22f, 0.12f));
        if (open)
        {
            RectFill(t, 8, 2, 20, 37, new Color(0.08f, 0.22f, 0.18f));
            RectFill(t, 12, 6, 12, 28, new Color(0.5f, 1f, 0.75f, 0.85f));
        }
        else
        {
            RectFill(t, 5, 20, 26, 2, trim);
            RectFill(t, 23, 18, 4, 4, trim);
            RectFill(t, 17, 0, 2, 42, new Color(0.2f, 0.1f, 0.05f));
        }
        return t;
    }

    private static Texture2D DrawCheckpoint()
    {
        var t = NewTex(24, 38);
        RectFill(t, 3, 0, 18, 8, new Color(0.35f, 0.35f, 0.42f));
        RectFill(t, 6, 8, 12, 24, new Color(0.52f, 0.56f, 0.65f));
        RectFill(t, 9, 32, 6, 5, new Color(0.52f, 0.56f, 0.65f));
        RectFill(t, 10, 14, 4, 14, new Color(0.3f, 0.95f, 0.75f));
        return t;
    }

    private static Texture2D DrawSpike()
    {
        var t = NewTex(32, 16);
        Color c = new Color(0.76f, 0.8f, 0.88f);
        Color edge = new Color(0.32f, 0.34f, 0.42f);
        for (int s = 0; s < 3; s++)
        {
            int bx = s * 10 + 1;
            for (int y = 0; y < 14; y++)
            {
                int half = (14 - y) / 3;
                RectFill(t, bx + 5 - half, y, Mathf.Max(2, half * 2), 1, y > 10 ? Color.white : (half <= 1 ? edge : c));
            }
        }
        return t;
    }

    private static Texture2D DrawFallingRock()
    {
        var t = NewTex(32, 32);
        Color b = new Color(0.36f, 0.32f, 0.34f);
        Color h = new Color(0.56f, 0.52f, 0.55f);
        Color d = new Color(0.18f, 0.16f, 0.18f);
        RectFill(t, 3, 5, 26, 22, b);
        RectFill(t, 6, 2, 20, 28, b);
        RectFill(t, 6, 22, 18, 5, h);
        RectFill(t, 8, 4, 16, 4, d);
        RectFill(t, 10, 14, 12, 3, d);
        return t;
    }

    private static Texture2D DrawCannon()
    {
        var t = NewTex(36, 24);
        RectFill(t, 2, 8, 28, 12, new Color(0.22f, 0.24f, 0.28f));
        RectFill(t, 0, 6, 6, 16, new Color(0.38f, 0.4f, 0.46f));
        RectFill(t, 10, 2, 18, 8, new Color(0.45f, 0.28f, 0.14f));
        RectFill(t, 12, 0, 6, 6, new Color(0.2f, 0.16f, 0.14f));
        RectFill(t, 22, 0, 6, 6, new Color(0.2f, 0.16f, 0.14f));
        return t;
    }

    private static Texture2D DrawOrb(int size, Color outer, Color core)
    {
        var t = NewTex(size, size);
        Vector2 c = new Vector2(size / 2f - 0.5f, size / 2f - 0.5f);
        float r = size * 0.44f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                if (d <= r * 0.48f) t.SetPixel(x, y, core);
                else if (d <= r * 0.85f) t.SetPixel(x, y, outer);
                else if (d <= r) t.SetPixel(x, y, Color.Lerp(outer, Color.black, 0.55f));
            }
        return t;
    }

    private static Texture2D DrawTileTop(Color baseCol, Color topCol, Color accentCol)
    {
        var t = NewTex(32, 32);
        RectFill(t, 0, 0, 32, 32, baseCol);
        RectFill(t, 0, 24, 32, 8, topCol);
        RectFill(t, 0, 21, 32, 3, accentCol);
        for (int x = 0; x < 32; x += 8)
            RectFill(t, x, 16, 4, 5, accentCol);
        // Brick details
        RectFill(t, 0, 10, 32, 2, Color.Lerp(baseCol, Color.black, 0.35f));
        RectFill(t, 15, 0, 2, 10, Color.Lerp(baseCol, Color.black, 0.35f));
        RectFill(t, 7, 12, 2, 9, Color.Lerp(baseCol, Color.black, 0.35f));
        RectFill(t, 23, 12, 2, 9, Color.Lerp(baseCol, Color.black, 0.35f));
        return t;
    }

    private static Texture2D DrawTileFill(Color baseCol, Color mortarCol)
    {
        var t = NewTex(32, 32);
        RectFill(t, 0, 0, 32, 32, baseCol);
        RectFill(t, 0, 15, 32, 2, mortarCol);
        RectFill(t, 0, 30, 32, 2, mortarCol);
        RectFill(t, 15, 0, 2, 15, mortarCol);
        RectFill(t, 7, 17, 2, 13, mortarCol);
        RectFill(t, 23, 17, 2, 13, mortarCol);
        return t;
    }

    private static Texture2D DrawPlatform(Color topCol, Color baseCol)
    {
        var t = NewTex(64, 16);
        RectFill(t, 0, 0, 64, 16, baseCol);
        RectFill(t, 2, 10, 60, 4, topCol);
        RectFill(t, 0, 0, 64, 2, Color.Lerp(baseCol, Color.black, 0.45f));
        for (int x = 16; x < 64; x += 16)
            RectFill(t, x, 2, 2, 12, Color.Lerp(baseCol, Color.black, 0.45f));
        return t;
    }

    private static Texture2D DrawBackground(Color skyTop, Color skyBottom, Color hillCol, int motif)
    {
        int w = 256, h = 144;
        var t = NewTex(w, h);
        for (int y = 0; y < h; y++)
        {
            Color c = Color.Lerp(skyBottom, skyTop, y / (float)h);
            for (int x = 0; x < w; x++) t.SetPixel(x, y, c);
        }

        // Far hills / spires
        for (int x = 0; x < w; x++)
        {
            int hh = 34 + (int)(Mathf.Sin(x * 0.04f) * 18f + Mathf.Cos(x * 0.11f) * 9f);
            if (motif == 2) hh = 40 + Mathf.Abs((x % 32) - 16) * 2; // icicles / peaks
            if (motif == 3) hh = 28 + (int)(Mathf.Abs(Mathf.Sin(x * 0.03f)) * 42f); // volcano peaks
            RectFill(t, x, 0, 1, hh, hillCol);
        }

        // Subtle atmospheric stars / embers / snowflakes
        Color speck = motif == 3 ? new Color(1f, 0.55f, 0.18f, 0.85f) :
                      motif == 2 ? new Color(0.85f, 0.96f, 1f, 0.8f) :
                      motif == 1 ? new Color(0.55f, 1f, 0.55f, 0.6f) :
                                   new Color(0.95f, 0.92f, 0.8f, 0.7f);
        for (int i = 0; i < 40; i++)
        {
            int sx = (i * 53 + 17) % w;
            int sy = (i * 37 + 62) % (h - 20) + 18;
            RectFill(t, sx, sy, 2, 2, speck);
        }

        // Moon / glowing orb in sky
        Color moonCol = motif == 3 ? new Color(1f, 0.55f, 0.15f, 0.95f) :
                        motif == 2 ? new Color(0.85f, 0.96f, 1f, 0.9f) :
                        motif == 1 ? new Color(0.72f, 0.95f, 0.68f, 0.82f) :
                                     new Color(1f, 0.94f, 0.74f, 0.95f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(190, 108));
                if (d < 13f) t.SetPixel(x, y, moonCol);
                else if (d < 19f) t.SetPixel(x, y, Color.Lerp(t.GetPixel(x, y), moonCol, 0.25f));
            }
        return t;
    }

    private static Texture2D DrawNearParallax(int motif, Color col)
    {
        int w = 256, h = 112;
        var t = NewTex(w, h);
        for (int i = 0; i < 6; i++)
        {
            int bx = i * 44 + 8;
            if (motif == 0) // Castle towers & battlements
            {
                int th = 42 + (i % 3) * 18;
                RectFill(t, bx, 0, 26, th, col);
                RectFill(t, bx - 2, th, 6, 8, col);
                RectFill(t, bx + 10, th, 6, 8, col);
                RectFill(t, bx + 22, th, 6, 8, col);
                RectFill(t, bx + 10, th - 18, 6, 10, new Color(1f, 0.78f, 0.32f, 0.7f));
            }
            else if (motif == 1) // Forest pine silhouettes
            {
                RectFill(t, bx + 10, 0, 6, 26, col);
                for (int y = 0; y < 38; y++)
                {
                    int hw = Mathf.Max(2, (38 - y) / 2);
                    RectFill(t, bx + 13 - hw, 18 + y, hw * 2, 1, col);
                }
            }
            else if (motif == 2) // Ice cavern spires
            {
                for (int y = 0; y < 56; y++)
                {
                    int hw = Mathf.Max(2, (56 - y) / 4);
                    RectFill(t, bx + 12 - hw, y, hw * 2, 1, col);
                }
                RectFill(t, bx + 10, 38, 4, 8, new Color(0.55f, 0.9f, 1f, 0.55f));
            }
            else // Volcanic jagged arches / pillars
            {
                int th = 38 + (i % 2) * 24;
                RectFill(t, bx + 4, 0, 18, th, col);
                RectFill(t, bx + 11, 10, 4, th - 14, new Color(1f, 0.38f, 0.08f, 0.65f));
            }
        }
        return t;
    }

    private static Texture2D DrawBanner(Color fabric, Color trim)
    {
        var t = NewTex(24, 40);
        RectFill(t, 11, 0, 2, 38, new Color(0.42f, 0.32f, 0.22f));
        RectFill(t, 4, 34, 16, 3, trim);
        RectFill(t, 5, 10, 14, 24, fabric);
        RectFill(t, 7, 14, 10, 2, trim);
        RectFill(t, 11, 14, 2, 14, trim);
        RectFill(t, 5, 6, 5, 4, fabric);
        RectFill(t, 14, 6, 5, 4, fabric);
        return t;
    }

    private static Texture2D DrawTorch(Color flame)
    {
        var t = NewTex(20, 32);
        RectFill(t, 8, 0, 4, 16, new Color(0.38f, 0.26f, 0.16f));
        RectFill(t, 6, 14, 8, 4, new Color(0.28f, 0.28f, 0.34f));
        RectFill(t, 5, 18, 10, 8, flame);
        RectFill(t, 7, 20, 6, 8, Color.Lerp(flame, Color.white, 0.55f));
        RectFill(t, 9, 24, 2, 5, Color.white);
        return t;
    }

    private static Texture2D DrawCrate(Color wood)
    {
        var t = NewTex(28, 26);
        Color dark = Color.Lerp(wood, Color.black, 0.4f);
        RectFill(t, 2, 0, 24, 24, wood);
        RectFill(t, 2, 0, 24, 2, dark);
        RectFill(t, 2, 22, 24, 2, dark);
        RectFill(t, 2, 0, 2, 24, dark);
        RectFill(t, 24, 0, 2, 24, dark);
        RectFill(t, 2, 11, 24, 2, dark);
        for (int i = 0; i < 20; i++) t.SetPixel(4 + i, 2 + i, dark);
        return t;
    }

    private static Texture2D DrawTree(Color trunk, Color leaves)
    {
        var t = NewTex(36, 52);
        RectFill(t, 15, 0, 6, 18, trunk);
        for (int y = 0; y < 34; y++)
        {
            int hw = Mathf.Max(2, (34 - y) / 2 + 1);
            RectFill(t, 18 - hw, 14 + y, hw * 2, 1, y % 8 < 3 ? Color.Lerp(leaves, Color.white, 0.16f) : leaves);
        }
        return t;
    }

    private static Texture2D DrawMushroom(Color cap)
    {
        var t = NewTex(24, 24);
        RectFill(t, 9, 0, 6, 10, new Color(0.86f, 0.82f, 0.72f));
        RectFill(t, 3, 10, 18, 8, cap);
        RectFill(t, 6, 18, 12, 4, cap);
        RectFill(t, 6, 13, 3, 3, Color.white);
        RectFill(t, 14, 15, 3, 3, Color.white);
        return t;
    }

    private static Texture2D DrawCrystal(Color col)
    {
        var t = NewTex(24, 34);
        Color hi = Color.Lerp(col, Color.white, 0.5f);
        for (int y = 0; y < 28; y++)
        {
            int hw = y < 18 ? 4 : Mathf.Max(1, (28 - y) / 2);
            RectFill(t, 12 - hw, y, hw * 2, 1, col);
            RectFill(t, 12, y, Mathf.Max(1, hw / 2), 1, hi);
        }
        RectFill(t, 4, 0, 5, 14, Color.Lerp(col, Color.black, 0.2f));
        RectFill(t, 16, 0, 5, 11, hi);
        return t;
    }

    private static Texture2D DrawBipedEnemy(int s, Color body, Color trim, Color eye, int frame)
    {
        var t = NewTex(s, s);
        int bob = frame == 1 ? 2 : 0;
        int leg = frame == 1 ? 2 : -2;
        RectFill(t, 9 + leg, 2, 5, 7, trim);
        RectFill(t, 18 - leg, 2, 5, 7, trim);
        RectFill(t, 7, 9 + bob, 18, 12, body);
        RectFill(t, 9, 19 + bob, 14, 9, body);
        RectFill(t, 7, 26 + bob, 18, 3, trim);
        RectFill(t, 17, 22 + bob, 4, 3, eye);
        RectFill(t, 23, 12 + bob, 5, 4, trim);
        return t;
    }

    private static Texture2D DrawFlyingEnemy(int s, Color wing, Color core, int frame)
    {
        var t = NewTex(s, s);
        int wy = frame == 0 ? 15 : 9;
        RectFill(t, 2, wy, 9, 6, wing);
        RectFill(t, 17, wy, 9, 6, wing);
        RectFill(t, 9, 10, 10, 10, Color.Lerp(wing, Color.black, 0.25f));
        RectFill(t, 11, 13, 6, 4, core);
        RectFill(t, 15, 14, 2, 2, Color.black);
        return t;
    }

    private static Texture2D DrawBoss(int s, Color body, Color trim, Color eye, int frame)
    {
        var t = NewTex(s, s);
        int bob = frame == 1 ? 2 : 0;
        int cx = s / 2;
        int bw = (int)(s * 0.6f);
        int bh = (int)(s * 0.56f);
        // Legs
        RectFill(t, cx - bw / 3, 2, bw / 4, 8, trim);
        RectFill(t, cx + bw / 10, 2, bw / 4, 8, trim);
        // Heavy torso
        RectFill(t, cx - bw / 2, 10 + bob, bw, bh, body);
        // Shoulder plates
        RectFill(t, cx - bw / 2 - 3, 10 + bh - 8 + bob, 7, 10, trim);
        RectFill(t, cx + bw / 2 - 4, 10 + bh - 8 + bob, 7, 10, trim);
        // Crown / horns
        RectFill(t, cx - bw / 3, 10 + bh + bob, 4, 9, eye);
        RectFill(t, cx + bw / 3 - 4, 10 + bh + bob, 4, 9, eye);
        RectFill(t, cx - 3, 10 + bh + bob, 6, 6, trim);
        // Glowing eyes
        RectFill(t, cx + 2, 10 + bh - 12 + bob, 5, 4, eye);
        RectFill(t, cx - 8, 10 + bh - 12 + bob, 4, 4, eye);
        // Weapon glow
        RectFill(t, cx + bw / 2 + 1, 14 + bob, 5, bh - 4, trim);
        return t;
    }
}
#endif
