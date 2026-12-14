using System.Collections;
using UnityEngine;

// Level 6 pipes. Put on the pipe; drag the character inside into 'enemy'.
// Character moves out, waits, hides (colliders off), repeats until KO.
public class PopUpTarget : MonoBehaviour
{
    public RagdollEnemy enemy;
    public Vector3 hiddenOffset = new Vector3(0f, -1.5f, 0f);  // use +1.5 for an upside-down pipe
    public float shownTime = 1.2f;
    public float hiddenTime = 0.8f;
    public float moveTime = 0.15f;

    Vector3 shownPos;
    Collider[] cols;

    IEnumerator Start()
    {
        shownPos = enemy.transform.localPosition;
        cols = enemy.GetComponentsInChildren<Collider>();
        while (!enemy.IsKO)
        {
            yield return Move(shownPos, true);
            yield return new WaitForSeconds(shownTime);
            if (enemy.IsKO) break;
            yield return Move(shownPos + hiddenOffset, false);
            yield return new WaitForSeconds(hiddenTime);
        }
        SetColliders(true);
    }

    IEnumerator Move(Vector3 to, bool show)
    {
        if (show) SetColliders(true);
        Vector3 from = enemy.transform.localPosition;
        for (float t = 0f; t < moveTime; t += Time.deltaTime)
        {
            if (enemy.IsKO) yield break;
            enemy.transform.localPosition = Vector3.Lerp(from, to, t / moveTime);
            yield return null;
        }
        if (enemy.IsKO) yield break;
        enemy.transform.localPosition = to;
        if (!show) SetColliders(false);
    }

    void SetColliders(bool on)
    {
        foreach (Collider c in cols) if (c != null) c.enabled = on;
    }
}
