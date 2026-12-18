using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central registry for all living enemies in the current scene (ground, flying, and bosses).
/// Ensures LevelEnd doors and GameHUD always know the exact remaining enemy count.
/// </summary>
public static class EnemyTracker
{
    private static readonly HashSet<GameObject> aliveEnemies = new HashSet<GameObject>();

    public static event Action<int> OnEnemyCountChanged;

    public static int AliveCount
    {
        get
        {
            CleanupNulls();
            return aliveEnemies.Count;
        }
    }

    public static void Register(GameObject enemy)
    {
        if (enemy == null) return;
        CleanupNulls();
        if (aliveEnemies.Add(enemy))
        {
            OnEnemyCountChanged?.Invoke(aliveEnemies.Count);
        }
    }

    public static void Unregister(GameObject enemy)
    {
        if (enemy == null) return;
        CleanupNulls();
        if (aliveEnemies.Remove(enemy))
        {
            OnEnemyCountChanged?.Invoke(aliveEnemies.Count);
        }
    }

    public static void Clear()
    {
        aliveEnemies.Clear();
        OnEnemyCountChanged?.Invoke(0);
    }

    private static void CleanupNulls()
    {
        aliveEnemies.RemoveWhere(e => e == null);
    }
}
