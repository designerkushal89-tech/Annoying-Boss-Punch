using System.Collections;
using UnityEngine;

// Levels 29, 33, 42, 48, 50. Put inside the level prefab.
// Every time any enemy is knocked out, the next prefab in 'waves' spawns (until the list is used up).
public class WaveSpawner : MonoBehaviour
{
    public static int PendingTotal;       // LevelManager waits until this is 0

    public RagdollEnemy[] waves;          // character prefabs, in spawn order
    public Transform[] spawnPoints;
    public float delay = 0.5f;
    [Header("Parachute (Level 33)")]
    public bool parachute;
    public float dropHeight = 6f;
    public float dropTime = 2f;

    int queued;    // spawns requested
    int spawned;   // spawns done

    void OnEnable()
    {
        int remaining = waves == null ? 0 : Mathf.Max(0, waves.Length - spawned);
        PendingTotal += remaining;
        GameEvents.EnemyKnockedOut += OnKO;
    }

    void OnDisable()
    {
        int remaining = waves == null ? 0 : Mathf.Max(0, waves.Length - spawned);
        PendingTotal = Mathf.Max(0, PendingTotal - remaining);
        GameEvents.EnemyKnockedOut -= OnKO;
    }

    void OnKO(RagdollEnemy e)
    {
        if (waves == null || queued >= waves.Length) return;
        if (transform.parent != null && e != null && !e.transform.IsChildOf(transform.parent)) return;
        StartCoroutine(Spawn(queued));
        queued++;
    }

    IEnumerator Spawn(int i)
    {
        yield return new WaitForSeconds(delay);
        if (spawnPoints == null || spawnPoints.Length == 0 || waves == null || i >= waves.Length || waves[i] == null)
        {
            PendingTotal = Mathf.Max(0, PendingTotal - 1);
            Debug.LogError("WaveSpawner needs a valid wave prefab and at least one spawn point.", this);
            yield break;
        }

        Transform p = spawnPoints[i % spawnPoints.Length];
        if (p == null)
        {
            PendingTotal = Mathf.Max(0, PendingTotal - 1);
            Debug.LogError("WaveSpawner contains an empty spawn point reference.", this);
            yield break;
        }
        Vector3 startPos = parachute ? p.position + Vector3.up * dropHeight : p.position;
        RagdollEnemy e = Instantiate(waves[i], startPos, p.rotation, transform.parent);
        spawned++;
        PendingTotal--;
        GameEvents.RaiseSpawned(e);

        if (!parachute) yield break;
        for (float t = 0f; t < dropTime; t += Time.deltaTime)
        {
            if (e == null || e.IsKO) yield break;
            e.transform.position = Vector3.Lerp(startPos, p.position, t / dropTime);
            yield return null;
        }
        if (e != null && !e.IsKO) e.transform.position = p.position;
    }
}
