using UnityEngine;

/// <summary>
/// Place this on an invisible trigger collider at the bottom of the level.
/// Kills the Player and normal enemies who fall into the abyss (preventing LevelEnd soft-locks).
/// Bosses are safely teleported back to their arena spawn point so they cannot be accidentally soft-locked.
/// </summary>
public class KillZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        // 1. Player
        Player player = collision.GetComponent<Player>();
        if (player == null) player = collision.GetComponentInParent<Player>();
        if (player != null)
        {
            Health playerHealth = player.GetComponent<Health>();
            if (playerHealth != null && playerHealth.IsAlive)
                playerHealth.KillInstant();
            return;
        }

        // 2. Boss -> respawn back to arena instead of vanishing
        BossAI boss = collision.GetComponent<BossAI>();
        if (boss == null) boss = collision.GetComponentInParent<BossAI>();
        if (boss != null)
        {
            boss.ResetToSpawn();
            return;
        }

        // 3. Regular / flying enemies -> die cleanly so LevelEnd door opens!
        EnemyAI groundEnemy = collision.GetComponent<EnemyAI>();
        if (groundEnemy == null) groundEnemy = collision.GetComponentInParent<EnemyAI>();
        FlyingEnemyAI flyingEnemy = collision.GetComponent<FlyingEnemyAI>();
        if (flyingEnemy == null) flyingEnemy = collision.GetComponentInParent<FlyingEnemyAI>();

        if (groundEnemy != null || flyingEnemy != null)
        {
            Health enemyHealth = collision.GetComponent<Health>();
            if (enemyHealth == null) enemyHealth = collision.GetComponentInParent<Health>();
            if (enemyHealth != null && enemyHealth.IsAlive)
            {
                enemyHealth.KillInstant();
            }
            else
            {
                GameObject root = groundEnemy != null ? groundEnemy.gameObject : flyingEnemy.gameObject;
                EnemyTracker.Unregister(root);
                Destroy(root);
            }
        }
    }
}
