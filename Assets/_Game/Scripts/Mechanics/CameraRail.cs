using UnityEngine;

// Level 49 runner track. Put inside the level prefab; camera moves forward while this level is active.
public class CameraRail : MonoBehaviour
{
    public float speed = 3f;
    public float distance = 40f;
    [Tooltip("Stop the camera while a boss that is not knocked out is closer than holdDistance ahead, so no boss can be left behind.")]
    public bool waitForEnemies = true;
    public float holdDistance = 7f;

    Transform cam;
    Vector3 startPos;
    Vector3 dir;
    RagdollEnemy[] enemies;

    void OnEnable()
    {
        cam = Camera.main.transform;
        startPos = cam.position;
        dir = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        Transform levelRoot = transform.parent != null ? transform.parent : transform;
        enemies = levelRoot.GetComponentsInChildren<RagdollEnemy>(true);
    }

    void Update()
    {
        if ((cam.position - startPos).magnitude >= distance) return;
        if (waitForEnemies && EnemyAhead()) return;
        cam.position += dir * speed * Time.deltaTime;
    }

    bool EnemyAhead()
    {
        foreach (RagdollEnemy enemy in enemies)
        {
            if (enemy == null || enemy.IsKO) continue;
            if (Vector3.Dot(enemy.transform.position - cam.position, dir) < holdDistance) return true;
        }
        return false;
    }

    void OnDisable()
    {
        if (cam != null) cam.position = startPos;   // reset for the next level
    }
}
