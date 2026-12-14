using UnityEngine;

// Bob / hover / bounce / spin. Used for trampoline (7), plane (13), UFO beam (15), flyers (29), propellers.
public class SimpleMotion : MonoBehaviour
{
    public Vector3 moveAxis = Vector3.up;
    public float amount = 0.2f;
    public float speed = 2f;
    [Tooltip("true = only goes up from start (trampoline jump).")]
    public bool bounce;
    public Vector3 spinDegreesPerSecond;      // e.g. (0,0,720) for a propeller
    [Tooltip("Stop moving when this character is knocked out (leave empty for props).")]
    public RagdollEnemy stopWhenKO;

    Vector3 start;

    void Start() => start = transform.localPosition;

    void Update()
    {
        if (stopWhenKO != null && stopWhenKO.IsKO) return;
        float s = Mathf.Sin(Time.time * speed);
        if (bounce) s = Mathf.Abs(s);
        transform.localPosition = start + moveAxis * (s * amount);
        if (spinDegreesPerSecond != Vector3.zero)
            transform.Rotate(spinDegreesPerSecond * Time.deltaTime, Space.Self);
    }
}
