using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

// Put on _Managers. Tap -> arm stretches to the tap point -> hits whatever IHittable is there.
public class PunchController : MonoBehaviour
{
    [Header("References")]
    public Camera cam;
    public Transform armPivot;   // child of camera
    public Transform arm;        // cylinder, length along +Z, pivot at base
    public Transform glove;      // child of armPivot
    public GameObject hitVfx;    // star burst prefab
    public LayerMask hitMask;    // Enemy + Interactable + Obstacle

    [Header("Feel")]
    public float force = 220f;
    public float upBias = 0.5f;
    public float outTime = 0.08f;
    public float backTime = 0.15f;
    public float maxReach = 40f;

    public static bool InputLocked;   // set by UI (popups, level complete)

    public float armBackExtend = 3f;   // arm is lengthened backwards so its base stays off-screen
    float restLength;
    Vector2 armBaseXY;
    Vector3 armBasePos;
    Vector3 gloveBaseScale;
    Quaternion restRotation;   // rest pose of the arm (set in the scene), restored after every punch
    bool busy;
    int enemyLayer;

    void Start()
    {
        if (cam == null) cam = Camera.main;
        restLength = arm.localScale.z;
        armBaseXY = new Vector2(arm.localScale.x, arm.localScale.y);
        armBasePos = arm.localPosition;
        gloveBaseScale = glove.localScale;
        SetLength(restLength);
        restRotation = armPivot.localRotation;
        enemyLayer = LayerMask.NameToLayer("Enemy");
    }

    void Update()
    {
        if (busy) return;
        Vector2 pointerPosition;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            pointerPosition = Touchscreen.current.primaryTouch.position.ReadValue();
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            pointerPosition = Mouse.current.position.ReadValue();
        else return;
        if (InputLocked)
        {
            PrototypeHUD.HandleLockedTap(pointerPosition);
            return;
        }
        if (IsPointerOverUI()) return;

        bool validPosition = !float.IsNaN(pointerPosition.x) && !float.IsInfinity(pointerPosition.x) &&
                             !float.IsNaN(pointerPosition.y) && !float.IsInfinity(pointerPosition.y) &&
                             pointerPosition.x >= 0f && pointerPosition.x <= Screen.width &&
                             pointerPosition.y >= 0f && pointerPosition.y <= Screen.height;
        Ray ray = validPosition
            ? cam.ScreenPointToRay(pointerPosition)
            : cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        bool didHit = Physics.Raycast(ray, out RaycastHit hit, maxReach, hitMask, QueryTriggerInteraction.Ignore);
        Vector3 target = didHit ? hit.point : ray.GetPoint(8f);
        StartCoroutine(Punch(target, didHit, hit, ray.direction));
    }

    static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    IEnumerator Punch(Vector3 target, bool didHit, RaycastHit hit, Vector3 dir)
    {
        busy = true;
        GameEvents.RaisePunchThrown();
        armPivot.LookAt(target);
        float length = Vector3.Distance(armPivot.position, target);
        yield return Stretch(restLength, length, outTime);

        if (didHit)
        {
            IHittable h = hit.collider.GetComponentInParent<IHittable>();
            if (h != null) h.OnHit(hit, (dir + Vector3.up * upBias).normalized * force);
            GameEvents.RaisePunchLanded(hit.point, hit.collider.gameObject.layer == enemyLayer);
            if (hitVfx != null && hit.collider.gameObject.layer == enemyLayer)
                Instantiate(hitVfx, hit.point, Quaternion.identity);
        }

        yield return Stretch(length, restLength, backTime);
        armPivot.localRotation = restRotation;
        busy = false;
    }

    IEnumerator Stretch(float from, float to, float time)
    {
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            SetLength(Mathf.Lerp(from, to, t / time));
            yield return null;
        }
        SetLength(to);
    }

    void SetLength(float length)
    {
        // The arm base is pushed back past the screen edge so the arm never looks cut off from the body.
        Vector3 s = arm.localScale;
        s.z = length + armBackExtend;
        // keep the arm thicker with distance so it stays readable when stretched far
        float far = Mathf.Clamp01((length - restLength) / 20f);
        float thick = Mathf.Lerp(1f, 2.2f, far);
        s.x = armBaseXY.x * thick;
        s.y = armBaseXY.y * thick;
        arm.localScale = s;
        arm.localPosition = armBasePos + new Vector3(0f, 0f, -armBackExtend);
        glove.localScale = gloveBaseScale * thick;
        glove.localPosition = new Vector3(0f, 0f, length);
    }
}
