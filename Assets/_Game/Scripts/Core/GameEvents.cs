using System;

// Simple global events so scripts don't need references to each other.
public static class GameEvents
{
    public static event Action<RagdollEnemy> EnemyKnockedOut;
    public static event Action<RagdollEnemy> EnemySpawned;
    public static event Action<int, int> LevelStarted;

    public static void RaiseKO(RagdollEnemy e) => EnemyKnockedOut?.Invoke(e);
    public static void RaiseSpawned(RagdollEnemy e) => EnemySpawned?.Invoke(e);
    public static void RaiseLevelStarted(int levelNumber, int targetCount) => LevelStarted?.Invoke(levelNumber, targetCount);
}
