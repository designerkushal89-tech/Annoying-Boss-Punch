using UnityEngine;

// Level 49 runner track. Put inside the level prefab; camera moves forward while this level is active.
public class CameraRail : MonoBehaviour
{
    public float speed = 3f;
    public float distance = 40f;

    Transform cam;
    Vector3 startPos;
    Vector3 dir;

    void OnEnable()
    {
        cam = Camera.main.transform;
        startPos = cam.position;
        dir = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
    }

    void Update()
    {
        if ((cam.position - startPos).magnitude < distance)
            cam.position += dir * speed * Time.deltaTime;
    }

    void OnDisable()
    {
        if (cam != null) cam.position = startPos;   // reset for the next level
    }
}
