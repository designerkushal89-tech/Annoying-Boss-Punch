using System.Collections;
using UnityEngine;

// Door (layer Obstacle) or ball lid. Pivot must be on the hinge edge.
public class DoorHinge : MonoBehaviour
{
    public Vector3 axis = Vector3.up;     // (1,0,0) for a lid
    public float angle = -90f;            // -110 for the ball lid
    public float time = 0.4f;

    public void Open() => StartCoroutine(Rotate());

    IEnumerator Rotate()
    {
        Quaternion from = transform.localRotation;
        Quaternion to = from * Quaternion.AngleAxis(angle, axis);
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            transform.localRotation = Quaternion.Slerp(from, to, t / time);
            yield return null;
        }
        transform.localRotation = to;
    }
}
