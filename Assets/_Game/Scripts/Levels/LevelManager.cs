using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Put on _Managers. Loads level prefabs, counts KOs, shows Level Complete.
public class LevelManager : MonoBehaviour
{
    public static LevelManager I;

    public LevelList levels;
    public Transform levelRoot;
    public UIManager ui;
    public float completeDelay = 1.5f;
    public float inputLockAfterNext = 0.3f;

    public GameObject CurrentLevel { get; private set; }
    public int CurrentLevelNumber => levelIndex + 1;
    public bool HasNextLevel => levels != null && levelIndex + 1 < levels.Count;

    readonly List<RagdollEnemy> enemies = new List<RagdollEnemy>();
    int levelIndex;
    bool completing;
    Coroutine completeRoutine;   // stopped on reload so a stale Level Complete screen never opens on the next level

    void Awake()
    {
        if (I != null && I != this)
        {
            Debug.LogError("Only one LevelManager can be active at a time.", this);
            enabled = false;
            return;
        }
        I = this;
        GameEvents.EnemyKnockedOut += HandleKO;
        GameEvents.EnemySpawned += HandleSpawned;
    }

    void OnDestroy()
    {
        GameEvents.EnemyKnockedOut -= HandleKO;
        GameEvents.EnemySpawned -= HandleSpawned;
        if (I == this) I = null;
    }

    void Start()
    {
        if (levels == null || levels.Count == 0)
        {
            Debug.LogError("Assign at least one level prefab to the LevelList before starting.", this);
            enabled = false;
            return;
        }
        int highestUnlocked = SaveService.GetHighestUnlockedLevel(levels.Count);
        int savedLevel = Mathf.Clamp(SaveService.Level, 0, highestUnlocked - 1);
        LoadLevel(savedLevel);
    }

    public void LoadLevel(int index)
    {
        if (levels == null || levels.Count == 0)
        {
            Debug.LogError("Cannot load a level: LevelList is missing or empty.", this);
            return;
        }

        if (index < 0 || index >= levels.Count)
        {
            Debug.LogWarning("Level index " + index + " is outside the LevelList.", this);
            return;
        }

        if (!SaveService.IsLevelUnlocked(index + 1, levels.Count))
        {
            Debug.LogWarning("Level " + (index + 1) + " is still locked.", this);
            return;
        }

        GameObject levelPrefab;
        try
        {
            levelPrefab = levels.Get(index);
        }
        catch (System.InvalidOperationException exception)
        {
            Debug.LogError(exception.Message, this);
            return;
        }

        if (completeRoutine != null)
        {
            StopCoroutine(completeRoutine);
            completeRoutine = null;
        }
        if (CurrentLevel != null) Destroy(CurrentLevel);
        enemies.Clear();
        completing = false;
        levelIndex = index;

        CurrentLevel = Instantiate(levelPrefab, levelRoot);
        enemies.AddRange(CurrentLevel.GetComponentsInChildren<RagdollEnemy>(true));

        SaveService.Level = levelIndex;
        SaveService.KO = 0;
        GameEvents.RaiseLevelStarted(CurrentLevelNumber, enemies.Count);
        if (ui != null)
        {
            ui.ShowLevel(levelIndex + 1);
            ui.SetKO(SaveService.KO, false);
        }
    }

    public void NextLevel()
    {
        if (!enabled || !HasNextLevel) return;
        LoadLevel(levelIndex + 1);
        StartCoroutine(LockInputBriefly());
    }

    public void RetryLevel()
    {
        if (!enabled || levels == null || levels.Count == 0) return;
        LoadLevel(levelIndex);
        StartCoroutine(LockInputBriefly());
    }

    IEnumerator LockInputBriefly()
    {
        PunchController.InputLocked = true;
        yield return new WaitForSeconds(inputLockAfterNext);
        PunchController.InputLocked = false;
    }

    void HandleSpawned(RagdollEnemy e)
    {
        if (e == null || CurrentLevel == null || !e.transform.IsChildOf(CurrentLevel.transform)) return;
        if (!enemies.Contains(e)) enemies.Add(e);
    }

    void HandleKO(RagdollEnemy e)
    {
        if (e == null || !enemies.Contains(e)) return;
        SaveService.KO++;
        SaveService.TotalKO++;
        if (ui != null) ui.SetKO(SaveService.KO, true);

        if (!completing && enemies.TrueForAll(x => x == null || x.IsKO) && WaveSpawner.PendingTotal <= 0)
            completeRoutine = StartCoroutine(Complete());
    }

    IEnumerator Complete()
    {
        completing = true;
        SaveService.RecordLevelComplete(CurrentLevelNumber, SaveService.KO, levels.Count);
        yield return new WaitForSeconds(completeDelay);
        GameEvents.RaiseLevelCompleted(CurrentLevelNumber);
        if (ui != null) ui.ShowComplete();
        completeRoutine = null;
    }
}
