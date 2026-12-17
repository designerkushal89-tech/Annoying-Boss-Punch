using System;
using UnityEngine;

// Simple global events so scripts don't need references to each other.
public static class GameEvents
{
    public static event Action<RagdollEnemy> EnemyKnockedOut;
    public static event Action<RagdollEnemy> EnemySpawned;
    public static event Action<int, int> LevelStarted;
    public static event Action<int> LevelCompleted;
    public static event Action PunchThrown;
    public static event Action<Vector3, bool> PunchLanded;   // hit point, whether it hit an enemy-layer collider

    public static void RaiseKO(RagdollEnemy e) => EnemyKnockedOut?.Invoke(e);
    public static void RaiseSpawned(RagdollEnemy e) => EnemySpawned?.Invoke(e);
    public static void RaiseLevelStarted(int levelNumber, int targetCount) => LevelStarted?.Invoke(levelNumber, targetCount);
    public static void RaiseLevelCompleted(int levelNumber) => LevelCompleted?.Invoke(levelNumber);
    public static void RaisePunchThrown() => PunchThrown?.Invoke();
    public static void RaisePunchLanded(Vector3 point, bool hitEnemy) => PunchLanded?.Invoke(point, hitEnemy);
}
