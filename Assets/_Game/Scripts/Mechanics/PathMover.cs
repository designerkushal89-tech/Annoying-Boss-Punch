using UnityEngine;

// Level 20 karts. Moves along waypoints in a loop. Put the driver (RagdollEnemy) as a child;
// RagdollEnemy leaves the kart automatically on KO and the empty kart keeps driving.
public class PathMover : MonoBehaviour
{
    public Transform[] points;
    public float speed = 6f;
    public int startPoint;

    int index;

    void Start()
    {
        index = startPoint % points.Length;
        transform.position = points[index].position;
    }

    void Update()
    {
        Vector3 target = points[index].position;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime);
        if ((transform.position - target).sqrMagnitude < 0.04f)
            index = (index + 1) % points.Length;
    }
}
