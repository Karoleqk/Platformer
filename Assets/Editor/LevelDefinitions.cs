#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Explicitly hand-crafted definitions for every level (Level1_2..Level4_5).
/// Zero procedural/random level generation — every platform, trap, enemy, checkpoint,
/// pickup, and boss arena is manually positioned within verified jump physics
/// (max jump height ~3.3u, max flat gap ~4.7u -> all steps <= 2u, gaps <= 3u or moving bridge).
/// </summary>
public static class LevelDefinitions
{
    public struct PlatformDef
    {
        public float x, y;
        public int width, height;
        public PlatformDef(float x, float y, int w, int h = 2) { this.x = x; this.y = y; this.width = w; this.height = h; }
    }

    public struct MovingPlatDef
    {
        public float x, y, dx, dy, speed;
        public MovingPlatDef(float x, float y, float dx, float dy, float speed = 2.4f) { this.x = x; this.y = y; this.dx = dx; this.dy = dy; this.speed = speed; }
    }

    public struct TrapDef
    {
        public enum Kind { Spike, FallingRock, CannonLeft, CannonRight }
        public Kind kind;
        public float x, y;
        public bool animated;
        public TrapDef(Kind k, float x, float y, bool anim = false) { kind = k; this.x = x; this.y = y; animated = anim; }
    }

    public struct EnemyDef
    {
        public enum Kind
        {
            PigMelee, PigRanged,
            SwampGoblin, SwampBat,
            FrostGolem, FrostWisp,
            FireKnight, FireImp,
            BossKingPig, BossSwampGuardian, BossFrostKing, BossAshLord
        }
        public Kind kind;
        public float x, y;
        public float patrolDist;
        public EnemyDef(Kind k, float x, float y, float patrol = 2.5f) { kind = k; this.x = x; this.y = y; patrolDist = patrol; }
    }

    public struct PickupDef
    {
        public PickupItem.PickupType type;
        public float x, y;
        public PickupDef(PickupItem.PickupType t, float x, float y) { type = t; this.x = x; this.y = y; }
    }

    public class LevelData
    {
        public string sceneName;
        public string nextSceneName;
        public int locationIndex; // 1..4
        public bool isFinalLevel;
        public Vector2 spawnPoint;
        public Vector2 doorPos;
        public Vector2[] checkpoints = new Vector2[0];
        public PlatformDef[] platforms = new PlatformDef[0];
        public MovingPlatDef[] movingPlatforms = new MovingPlatDef[0];
        public TrapDef[] traps = new TrapDef[0];
        public EnemyDef[] enemies = new EnemyDef[0];
        public PickupDef[] pickups = new PickupDef[0];
        public float killZoneY = -10f;
    }

    public static List<LevelData> GetAllGeneratedLevels()
    {
        return new List<LevelData>
        {
            // ═══════════════════════════════════════════════════════
            // LOCATION 1: ZAMEK ŚWIŃ (all 5 levels fully handcrafted!)
            // ═══════════════════════════════════════════════════════
            new LevelData
            {
                sceneName = "Level1_1", nextSceneName = "Level1_2", locationIndex = 1,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(54f, 2.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 12, 3),
                    new PlatformDef(14, 1, 9, 3),
                    new PlatformDef(25, 2, 10, 3),
                    new PlatformDef(40, 1, 8, 3),
                    new PlatformDef(50, 2, 7, 3),
                    // Bonus castle balcony
                    new PlatformDef(16, 4, 5, 1),
                    new PlatformDef(28, 5, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(36.2f, 1.5f, 2.6f, 0.5f, 2.3f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 19, 1.25f),
                    new TrapDef(TrapDef.Kind.FallingRock, 30, 7.5f),
                    new TrapDef(TrapDef.Kind.Spike, 44, 1.25f),
                },
                checkpoints = new[] { new Vector2(26.5f, 2.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.PigMelee, 9, 0.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.PigMelee, 20, 1.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.PigMelee, 31, 2.8f, 2.4f),
                    new EnemyDef(EnemyDef.Kind.PigRanged, 46, 1.8f, 1.2f),
                    new EnemyDef(EnemyDef.Kind.PigMelee, 52.5f, 2.8f, 1.5f),
                },
                pickups = new[]
                {
                    // Early Damage Power-Up + Heal on Level 1_1!
                    new PickupDef(PickupItem.PickupType.DamagePowerUp, 18.5f, 5.0f),
                    new PickupDef(PickupItem.PickupType.HealthRestore, 30f, 6.0f),
                }
            },
            new LevelData
            {
                sceneName = "Level1_2", nextSceneName = "Level1_3", locationIndex = 1,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(52f, 2.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 10, 3),
                    new PlatformDef(12, 1, 9, 3),
                    new PlatformDef(23, 0, 10, 3),
                    new PlatformDef(35, 2, 7, 3),
                    new PlatformDef(44, 2, 11, 3),
                    // High bonus ledges
                    new PlatformDef(15, 4, 4, 1),
                    new PlatformDef(35, 5, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(27.5f, 1.8f, 0f, 2.2f, 2.0f), // Vertical lift!
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 16, 1.25f),
                    new TrapDef(TrapDef.Kind.FallingRock, 27, 6.8f),
                    new TrapDef(TrapDef.Kind.FallingRock, 38, 7.5f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 49, 3.0f),
                },
                checkpoints = new[] { new Vector2(24.5f, 0.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.PigMelee, 8, 0.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.PigMelee, 19, 1.8f, 2.2f),
                    new EnemyDef(EnemyDef.Kind.PigMelee, 29, 0.8f, 2.5f),
                    new EnemyDef(EnemyDef.Kind.PigRanged, 46, 2.8f, 1.5f),
                },
                pickups = new[]
                {
                    // BOW UNLOCK right on Level 1_2!
                    new PickupDef(PickupItem.PickupType.BowUnlock, 13.5f, 2.2f),
                    new PickupDef(PickupItem.PickupType.HealthRestore, 16.5f, 5.0f),
                    new PickupDef(PickupItem.PickupType.MaxHealthUp, 36.5f, 6.0f),
                }
            },
            new LevelData
            {
                sceneName = "Level1_3", nextSceneName = "Level1_4", locationIndex = 1,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(56f, 2.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 9, 3),
                    new PlatformDef(11, 2, 8, 3),
                    new PlatformDef(25, 2, 10, 3),
                    new PlatformDef(38, 1, 9, 3),
                    new PlatformDef(50, 2, 9, 3),
                    new PlatformDef(28, 5, 5, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(20.5f, 2.0f, 3.0f, 0f, 2.2f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 14, 2.25f),
                    new TrapDef(TrapDef.Kind.Spike, 42, 1.25f),
                    new TrapDef(TrapDef.Kind.FallingRock, 31, 7.5f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 45, 2.0f),
                },
                checkpoints = new[] { new Vector2(26.5f, 2.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.PigMelee, 6.5f, 0.8f, 1.8f),
                    new EnemyDef(EnemyDef.Kind.PigRanged, 17, 2.8f, 1.2f),
                    new EnemyDef(EnemyDef.Kind.PigMelee, 32, 2.8f, 2.2f),
                    new EnemyDef(EnemyDef.Kind.PigRanged, 43.5f, 1.8f, 1.4f),
                    new EnemyDef(EnemyDef.Kind.PigMelee, 53, 2.8f, 2.0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.DamagePowerUp, 12.5f, 3.2f),
                    new PickupDef(PickupItem.PickupType.HealthRestore, 30, 6.0f),
                }
            },
            new LevelData
            {
                sceneName = "Level1_4", nextSceneName = "Level1_5", locationIndex = 1,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(61f, 3.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 8, 3),
                    new PlatformDef(10, 1, 7, 3),
                    new PlatformDef(19, 3, 8, 3),
                    new PlatformDef(33, 2, 10, 3),
                    new PlatformDef(45, 1, 8, 3),
                    new PlatformDef(55, 3, 9, 3),
                    new PlatformDef(22, 6, 4, 1),
                    new PlatformDef(36, 5, 5, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(28.5f, 2.5f, 3.0f, 0f, 2.5f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 13, 1.25f, true),
                    new TrapDef(TrapDef.Kind.FallingRock, 23, 8.5f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 41, 3.0f),
                    new TrapDef(TrapDef.Kind.Spike, 48, 1.25f),
                    new TrapDef(TrapDef.Kind.FallingRock, 50, 7.0f),
                },
                checkpoints = new[] { new Vector2(34.5f, 2.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.PigMelee, 14, 1.8f, 1.6f),
                    new EnemyDef(EnemyDef.Kind.PigRanged, 24, 3.8f, 1.5f),
                    new EnemyDef(EnemyDef.Kind.PigMelee, 37, 2.8f, 2.2f),
                    new EnemyDef(EnemyDef.Kind.PigRanged, 38.5f, 5.8f, 1.2f),
                    new EnemyDef(EnemyDef.Kind.PigMelee, 49, 1.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.PigRanged, 58, 3.8f, 1.5f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.MaxHealthUp, 23.5f, 7.0f),
                    new PickupDef(PickupItem.PickupType.HealthRestore, 37.5f, 6.0f),
                }
            },
            new LevelData // BOSS 1: KRÓL ŚWIŃ
            {
                sceneName = "Level1_5", nextSceneName = "Level2_1", locationIndex = 1,
                spawnPoint = new Vector2(2.0f, 1.5f), doorPos = new Vector2(27f, 0.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 30, 3),
                    // Arena side walls
                    new PlatformDef(-2, 0, 2, 11),
                    new PlatformDef(30, 0, 2, 11),
                    // Elevated dodge platforms
                    new PlatformDef(6, 3, 5, 1),
                    new PlatformDef(19, 3, 5, 1),
                    new PlatformDef(13, 5, 4, 1),
                },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.BossKingPig, 20, 1.4f, 0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.HealthRestore, 14.5f, 6.0f),
                }
            },

            // ═══════════════════════════════════════════════════════
            // LOCATION 2: CIEMNY LAS / BAGNA
            // ═══════════════════════════════════════════════════════
            new LevelData
            {
                sceneName = "Level2_1", nextSceneName = "Level2_2", locationIndex = 2,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(53f, 2.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 10, 3),
                    new PlatformDef(12, 1, 9, 3),
                    new PlatformDef(23, 2, 10, 3),
                    new PlatformDef(35, 1, 9, 3),
                    new PlatformDef(46, 2, 10, 3),
                    new PlatformDef(26, 5, 4, 1),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 16, 1.25f),
                    new TrapDef(TrapDef.Kind.Spike, 39, 1.25f),
                    new TrapDef(TrapDef.Kind.FallingRock, 28, 7.5f),
                },
                checkpoints = new[] { new Vector2(24.5f, 2.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 7.5f, 0.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.SwampBat, 18, 4.8f, 0f),
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 29, 2.8f, 2.4f),
                    new EnemyDef(EnemyDef.Kind.SwampBat, 40, 4.5f, 0f),
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 50, 2.8f, 2.0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.HealthRestore, 27.5f, 6.0f),
                }
            },
            new LevelData
            {
                sceneName = "Level2_2", nextSceneName = "Level2_3", locationIndex = 2,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(58f, 3.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 8, 3),
                    new PlatformDef(10, 2, 8, 3),
                    new PlatformDef(24, 2, 9, 3),
                    new PlatformDef(35, 4, 8, 3),
                    new PlatformDef(45, 2, 6, 3),
                    new PlatformDef(53, 3, 8, 3),
                    new PlatformDef(13, 5, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(19.5f, 2.2f, 3.0f, 0f, 2.4f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.FallingRock, 14, 7.8f),
                    new TrapDef(TrapDef.Kind.Spike, 28, 2.25f, true),
                    new TrapDef(TrapDef.Kind.FallingRock, 39, 8.5f),
                    new TrapDef(TrapDef.Kind.Spike, 48, 2.25f),
                },
                checkpoints = new[] { new Vector2(25.5f, 2.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 15, 2.8f, 1.8f),
                    new EnemyDef(EnemyDef.Kind.SwampBat, 22, 5.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 30, 2.8f, 2.2f),
                    new EnemyDef(EnemyDef.Kind.SwampBat, 38, 7.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 56, 3.8f, 1.8f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.DamagePowerUp, 14.5f, 6.0f),
                }
            },
            new LevelData
            {
                sceneName = "Level2_3", nextSceneName = "Level2_4", locationIndex = 2,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(63f, 2.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 8, 3),
                    new PlatformDef(10, 1, 8, 3),
                    new PlatformDef(20, 3, 8, 3),
                    new PlatformDef(30, 1, 9, 3),
                    new PlatformDef(45, 2, 9, 3),
                    new PlatformDef(56, 2, 10, 3),
                    new PlatformDef(32, 4, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(40.5f, 2.0f, 3.0f, 0f, 2.7f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 13, 1.25f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 27, 4.0f),
                    new TrapDef(TrapDef.Kind.FallingRock, 35, 7.5f),
                    new TrapDef(TrapDef.Kind.Spike, 49, 2.25f, true),
                    new TrapDef(TrapDef.Kind.CannonLeft, 60, 3.0f),
                },
                checkpoints = new[] { new Vector2(31.5f, 1.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 15, 1.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.SwampBat, 24, 6.0f, 0f),
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 36, 1.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.SwampBat, 43, 5.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 50, 2.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.SwampBat, 58, 5.5f, 0f),
                },
                pickups = new[]
                {
                    // GREATSWORD UNLOCK placed visibly in Level 2_3!
                    new PickupDef(PickupItem.PickupType.GreatswordUnlock, 32.5f, 5.2f),
                    new PickupDef(PickupItem.PickupType.HealthRestore, 34.5f, 5.2f),
                }
            },
            new LevelData
            {
                sceneName = "Level2_4", nextSceneName = "Level2_5", locationIndex = 2,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(66f, 4.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 8, 3),
                    new PlatformDef(10, 2, 7, 3),
                    new PlatformDef(19, 4, 8, 3),
                    new PlatformDef(29, 2, 10, 3),
                    new PlatformDef(41, 3, 7, 3),
                    new PlatformDef(54, 2, 6, 3),
                    new PlatformDef(62, 4, 7, 3),
                    new PlatformDef(32, 6, 5, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(49.5f, 2.5f, 3.0f, 0.8f, 2.8f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 12.5f, 2.25f, true),
                    new TrapDef(TrapDef.Kind.FallingRock, 23, 8.8f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 38, 3.0f),
                    new TrapDef(TrapDef.Kind.Spike, 44, 3.25f),
                    new TrapDef(TrapDef.Kind.FallingRock, 57, 7.2f),
                },
                checkpoints = new[] { new Vector2(30.5f, 2.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 14, 2.8f, 1.8f),
                    new EnemyDef(EnemyDef.Kind.SwampBat, 22, 6.8f, 0f),
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 34, 2.8f, 2.2f),
                    new EnemyDef(EnemyDef.Kind.SwampBat, 35, 8.0f, 0f),
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 45, 3.8f, 1.5f),
                    new EnemyDef(EnemyDef.Kind.SwampBat, 57, 5.8f, 0f),
                    new EnemyDef(EnemyDef.Kind.SwampGoblin, 64, 4.8f, 1.6f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.MaxHealthUp, 34, 7.0f),
                    new PickupDef(PickupItem.PickupType.HealthRestore, 56.5f, 3.2f),
                }
            },
            new LevelData // BOSS 2: STRAŻNIK BAGIEN
            {
                sceneName = "Level2_5", nextSceneName = "Level3_1", locationIndex = 2,
                spawnPoint = new Vector2(2.0f, 1.5f), doorPos = new Vector2(29f, 0.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 32, 3),
                    new PlatformDef(-2, 0, 2, 12),
                    new PlatformDef(32, 0, 2, 12),
                    new PlatformDef(5, 3, 5, 1),
                    new PlatformDef(22, 3, 5, 1),
                    new PlatformDef(13, 5, 6, 1),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 12, 0.25f, true),
                    new TrapDef(TrapDef.Kind.Spike, 20, 0.25f, true),
                },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.BossSwampGuardian, 22, 1.5f, 0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.HealthRestore, 15.5f, 6.0f),
                }
            },

            // ═══════════════════════════════════════════════════════
            // LOCATION 3: LODOWA JASKINIA
            // ═══════════════════════════════════════════════════════
            new LevelData
            {
                sceneName = "Level3_1", nextSceneName = "Level3_2", locationIndex = 3,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(56f, 2.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 9, 3),
                    new PlatformDef(11, 2, 8, 3),
                    new PlatformDef(21, 0, 10, 3),
                    new PlatformDef(33, 2, 9, 3),
                    new PlatformDef(49, 2, 10, 3),
                    new PlatformDef(24, 4, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(43.5f, 2.0f, 3.2f, 0f, 2.9f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 14, 2.25f),
                    new TrapDef(TrapDef.Kind.FallingRock, 26, 7.5f),
                    new TrapDef(TrapDef.Kind.Spike, 37, 2.25f, true),
                },
                checkpoints = new[] { new Vector2(22.5f, 0.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 7, 0.8f, 1.8f),
                    new EnemyDef(EnemyDef.Kind.FrostWisp, 16, 5.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 27, 0.8f, 2.2f),
                    new EnemyDef(EnemyDef.Kind.FrostWisp, 38, 5.4f, 0f),
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 52, 2.8f, 2.0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.HealthRestore, 25.5f, 5.0f),
                }
            },
            new LevelData
            {
                sceneName = "Level3_2", nextSceneName = "Level3_3", locationIndex = 3,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(61f, 3.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 8, 3),
                    new PlatformDef(10, 1, 8, 3),
                    new PlatformDef(20, 3, 8, 3),
                    new PlatformDef(34, 2, 9, 3),
                    new PlatformDef(45, 4, 7, 3),
                    new PlatformDef(55, 3, 9, 3),
                    new PlatformDef(22, 6, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(29.5f, 2.5f, 3.0f, 0f, 3.0f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.FallingRock, 14, 7.2f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 26, 4.0f),
                    new TrapDef(TrapDef.Kind.Spike, 38, 2.25f, true),
                    new TrapDef(TrapDef.Kind.FallingRock, 48, 8.8f),
                },
                checkpoints = new[] { new Vector2(35.5f, 2.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 15, 1.8f, 1.8f),
                    new EnemyDef(EnemyDef.Kind.FrostWisp, 23, 6.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 39, 2.8f, 2.2f),
                    new EnemyDef(EnemyDef.Kind.FrostWisp, 48, 7.0f, 0f),
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 58, 3.8f, 1.8f),
                    new EnemyDef(EnemyDef.Kind.FrostWisp, 58, 6.2f, 0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.DamagePowerUp, 23.5f, 7.0f),
                }
            },
            new LevelData
            {
                sceneName = "Level3_3", nextSceneName = "Level3_4", locationIndex = 3,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(65f, 2.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 8, 3),
                    new PlatformDef(10, 2, 7, 3),
                    new PlatformDef(19, 0, 8, 3),
                    new PlatformDef(33, 2, 9, 3),
                    new PlatformDef(44, 4, 8, 3),
                    new PlatformDef(58, 2, 10, 3),
                    new PlatformDef(36, 5, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(28.5f, 1.5f, 3.0f, 0.8f, 3.0f),
                    new MovingPlatDef(53.5f, 3.0f, 3.0f, -0.8f, 3.0f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 13, 2.25f),
                    new TrapDef(TrapDef.Kind.Spike, 23, 0.25f, true),
                    new TrapDef(TrapDef.Kind.CannonLeft, 40, 3.0f),
                    new TrapDef(TrapDef.Kind.FallingRock, 48, 8.6f),
                    new TrapDef(TrapDef.Kind.Spike, 61, 2.25f),
                },
                checkpoints = new[] { new Vector2(34.5f, 2.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 14, 2.8f, 1.5f),
                    new EnemyDef(EnemyDef.Kind.FrostWisp, 23, 4.5f, 0f),
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 38, 2.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.FrostWisp, 48, 7.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 62, 2.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.FrostWisp, 62, 5.5f, 0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.HealthRestore, 37.5f, 6.0f),
                }
            },
            new LevelData
            {
                sceneName = "Level3_4", nextSceneName = "Level3_5", locationIndex = 3,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(69f, 4.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 8, 3),
                    new PlatformDef(10, 2, 7, 3),
                    new PlatformDef(19, 4, 8, 3),
                    new PlatformDef(29, 2, 9, 3),
                    new PlatformDef(44, 3, 8, 3),
                    new PlatformDef(54, 1, 8, 3),
                    new PlatformDef(64, 4, 8, 3),
                    new PlatformDef(31, 6, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(39.5f, 2.5f, 3.0f, 0.5f, 3.2f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.FallingRock, 14, 7.8f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 25, 5.0f),
                    new TrapDef(TrapDef.Kind.Spike, 33, 2.25f, true),
                    new TrapDef(TrapDef.Kind.FallingRock, 47, 8.2f),
                    new TrapDef(TrapDef.Kind.Spike, 57, 1.25f, true),
                    new TrapDef(TrapDef.Kind.CannonLeft, 68, 5.0f),
                },
                checkpoints = new[] { new Vector2(30.5f, 2.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 13, 2.8f, 1.6f),
                    new EnemyDef(EnemyDef.Kind.FrostWisp, 23, 7.0f, 0f),
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 34, 2.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.FrostWisp, 42, 6.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 48, 3.8f, 1.8f),
                    new EnemyDef(EnemyDef.Kind.FrostGolem, 58, 1.8f, 1.8f),
                    new EnemyDef(EnemyDef.Kind.FrostWisp, 66, 7.0f, 0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.MaxHealthUp, 32.5f, 7.0f),
                    new PickupDef(PickupItem.PickupType.HealthRestore, 55.5f, 2.2f),
                }
            },
            new LevelData // BOSS 3: KRÓL MROZU
            {
                sceneName = "Level3_5", nextSceneName = "Level4_1", locationIndex = 3,
                spawnPoint = new Vector2(2.0f, 1.5f), doorPos = new Vector2(30f, 0.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 33, 3),
                    new PlatformDef(-2, 0, 2, 12),
                    new PlatformDef(33, 0, 2, 12),
                    new PlatformDef(5, 3, 5, 1),
                    new PlatformDef(23, 3, 5, 1),
                    new PlatformDef(13, 5, 6, 1),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 11, 0.25f, true),
                    new TrapDef(TrapDef.Kind.Spike, 22, 0.25f, true),
                },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.BossFrostKing, 23, 1.5f, 0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.HealthRestore, 15.5f, 6.0f),
                }
            },

            // ═══════════════════════════════════════════════════════
            // LOCATION 4: WULKANICZNA TWIERDZA
            // ═══════════════════════════════════════════════════════
            new LevelData
            {
                sceneName = "Level4_1", nextSceneName = "Level4_2", locationIndex = 4,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(58f, 3.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 9, 3),
                    new PlatformDef(11, 2, 8, 3),
                    new PlatformDef(21, 1, 9, 3),
                    new PlatformDef(32, 3, 9, 3),
                    new PlatformDef(48, 2, 13, 3),
                    new PlatformDef(24, 5, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(42.5f, 2.5f, 3.4f, 0f, 3.2f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 14, 2.25f, true),
                    new TrapDef(TrapDef.Kind.FallingRock, 25, 8.2f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 39, 4.0f),
                    new TrapDef(TrapDef.Kind.Spike, 52, 2.25f),
                },
                checkpoints = new[] { new Vector2(22.5f, 1.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.FireKnight, 7, 0.8f, 1.8f),
                    new EnemyDef(EnemyDef.Kind.FireImp, 16, 5.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.FireKnight, 27, 1.8f, 2.2f),
                    new EnemyDef(EnemyDef.Kind.FireImp, 37, 6.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.FireKnight, 54, 2.8f, 2.2f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.HealthRestore, 25.5f, 6.0f),
                }
            },
            new LevelData
            {
                sceneName = "Level4_2", nextSceneName = "Level4_3", locationIndex = 4,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(63f, 2.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 8, 3),
                    new PlatformDef(10, 2, 8, 3),
                    new PlatformDef(20, 4, 8, 3),
                    new PlatformDef(34, 2, 9, 3),
                    new PlatformDef(45, 0, 9, 3),
                    new PlatformDef(56, 2, 10, 3),
                    new PlatformDef(22, 7, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(29.5f, 3.0f, 3.0f, -0.5f, 3.2f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.FallingRock, 14, 7.6f),
                    new TrapDef(TrapDef.Kind.Spike, 24, 4.25f, true),
                    new TrapDef(TrapDef.Kind.CannonLeft, 41, 3.0f),
                    new TrapDef(TrapDef.Kind.FallingRock, 49, 6.8f),
                    new TrapDef(TrapDef.Kind.Spike, 59, 2.25f, true),
                },
                checkpoints = new[] { new Vector2(35.5f, 2.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.FireKnight, 15, 2.8f, 1.8f),
                    new EnemyDef(EnemyDef.Kind.FireImp, 24, 6.8f, 0f),
                    new EnemyDef(EnemyDef.Kind.FireKnight, 39, 2.8f, 2.2f),
                    new EnemyDef(EnemyDef.Kind.FireImp, 47, 4.6f, 0f),
                    new EnemyDef(EnemyDef.Kind.FireKnight, 50, 0.8f, 2.2f),
                    new EnemyDef(EnemyDef.Kind.FireImp, 60, 5.5f, 0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.DamagePowerUp, 23.5f, 8.0f),
                }
            },
            new LevelData
            {
                sceneName = "Level4_3", nextSceneName = "Level4_4", locationIndex = 4,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(67f, 3.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 8, 3),
                    new PlatformDef(10, 2, 7, 3),
                    new PlatformDef(19, 4, 7, 3),
                    new PlatformDef(32, 2, 9, 3),
                    new PlatformDef(43, 4, 8, 3),
                    new PlatformDef(58, 3, 12, 3),
                    new PlatformDef(35, 5, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(27.5f, 3.0f, 3.0f, -0.6f, 3.3f),
                    new MovingPlatDef(52.5f, 3.5f, 3.6f, 0f, 3.4f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 13, 2.25f, true),
                    new TrapDef(TrapDef.Kind.FallingRock, 22, 8.8f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 39, 3.0f),
                    new TrapDef(TrapDef.Kind.Spike, 47, 4.25f, true),
                    new TrapDef(TrapDef.Kind.FallingRock, 62, 8.5f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 65, 4.0f),
                },
                checkpoints = new[] { new Vector2(33.5f, 2.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.FireKnight, 14, 2.8f, 1.5f),
                    new EnemyDef(EnemyDef.Kind.FireImp, 22, 7.0f, 0f),
                    new EnemyDef(EnemyDef.Kind.FireKnight, 37, 2.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.FireImp, 47, 7.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.FireKnight, 48, 4.8f, 1.8f),
                    new EnemyDef(EnemyDef.Kind.FireKnight, 61, 3.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.FireImp, 64, 6.4f, 0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.HealthRestore, 36.5f, 6.0f),
                }
            },
            new LevelData
            {
                sceneName = "Level4_4", nextSceneName = "Level4_5", locationIndex = 4,
                spawnPoint = new Vector2(1.5f, 1.5f), doorPos = new Vector2(72f, 4.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 8, 3),
                    new PlatformDef(10, 2, 7, 3),
                    new PlatformDef(19, 1, 8, 3),
                    new PlatformDef(29, 3, 10, 3),
                    new PlatformDef(45, 2, 8, 3),
                    new PlatformDef(55, 4, 8, 3),
                    new PlatformDef(66, 4, 9, 3),
                    new PlatformDef(32, 6, 5, 1),
                    new PlatformDef(57, 7, 4, 1),
                },
                movingPlatforms = new[]
                {
                    new MovingPlatDef(40.5f, 2.5f, 3.0f, 0f, 3.5f),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 13, 2.25f, true),
                    new TrapDef(TrapDef.Kind.FallingRock, 23, 7.5f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 37, 4.0f),
                    new TrapDef(TrapDef.Kind.Spike, 48, 2.25f, true),
                    new TrapDef(TrapDef.Kind.FallingRock, 59, 8.8f),
                    new TrapDef(TrapDef.Kind.CannonLeft, 69, 5.0f),
                },
                checkpoints = new[] { new Vector2(30.5f, 3.2f) },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.FireKnight, 14, 2.8f, 1.5f),
                    new EnemyDef(EnemyDef.Kind.FireImp, 22, 5.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.FireKnight, 34, 3.8f, 2.2f),
                    new EnemyDef(EnemyDef.Kind.FireImp, 42, 6.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.FireKnight, 49, 2.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.FireImp, 58, 7.2f, 0f),
                    new EnemyDef(EnemyDef.Kind.FireKnight, 60, 4.8f, 2.0f),
                    new EnemyDef(EnemyDef.Kind.FireKnight, 69, 4.8f, 2.0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.MaxHealthUp, 34, 7.0f),
                    new PickupDef(PickupItem.PickupType.DamagePowerUp, 58.5f, 8.0f),
                }
            },
            new LevelData // FINAL BOSS 4: WŁADCA POPIOŁÓW (3 FAZY!)
            {
                sceneName = "Level4_5", nextSceneName = "", locationIndex = 4, isFinalLevel = true,
                spawnPoint = new Vector2(2.0f, 1.5f), doorPos = new Vector2(32f, 0.0f),
                platforms = new[]
                {
                    new PlatformDef(0, 0, 35, 3),
                    new PlatformDef(-2, 0, 2, 13),
                    new PlatformDef(35, 0, 2, 13),
                    new PlatformDef(5, 3, 5, 1),
                    new PlatformDef(25, 3, 5, 1),
                    new PlatformDef(14, 5, 7, 1),
                },
                traps = new[]
                {
                    new TrapDef(TrapDef.Kind.Spike, 12, 0.25f, true),
                    new TrapDef(TrapDef.Kind.Spike, 23, 0.25f, true),
                },
                enemies = new[]
                {
                    new EnemyDef(EnemyDef.Kind.BossAshLord, 24, 1.8f, 0f),
                },
                pickups = new[]
                {
                    new PickupDef(PickupItem.PickupType.HealthRestore, 17.5f, 6.0f),
                    new PickupDef(PickupItem.PickupType.HealthRestore, 7.5f, 4.0f),
                }
            },
        };
    }
}
#endif
