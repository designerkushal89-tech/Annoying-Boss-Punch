using UnityEngine;

// Put on the root of every character prefab (Boss, GreenGuy, YellowGuy).
public class RagdollEnemy : MonoBehaviour, IHittable
{
    public Animator animator;
    public Rigidbody pelvis;
    [Tooltip("1 = normal. 2 = first hit only staggers (Level 14).")]
    public int hitsToKO = 1;
    [Tooltip("Optional item in hand that flies away on first hit (cup/phone).")]
    public Rigidbody heldItem;
    public float invulnerableTime = 0.5f;

    public bool IsKO { get; private set; }

    Rigidbody[] bodies;
    int hits;
    float spawnTime;
    bool hasStaggerTrigger;

    void Awake()
    {
        bodies = GetComponentsInChildren<Rigidbody>();
        foreach (Rigidbody rb in bodies)
        {
            if (rb == heldItem) continue;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }
        if (heldItem != null) heldItem.isKinematic = true;
        if (animator != null)
        {
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.name == "Stagger" && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    hasStaggerTrigger = true;
                    break;
                }
            }
        }
        spawnTime = Time.time;
    }

    public void OnHit(RaycastHit hit, Vector3 impulse)
    {
        if (IsKO || Time.time - spawnTime < invulnerableTime) return;
        hits++;

        if (hits < hitsToKO)
        {
            if (heldItem != null)
            {
                // Keep the item inside the level so it is cleaned up when the level unloads.
                Transform itemParent = LevelManager.I != null && LevelManager.I.CurrentLevel != null
                    ? LevelManager.I.CurrentLevel.transform : null;
                heldItem.transform.SetParent(itemParent, true);
                heldItem.isKinematic = false;
                heldItem.AddForce(impulse * 0.3f, ForceMode.Impulse);
                heldItem = null;
            }
            if (hasStaggerTrigger) animator.SetTrigger("Stagger");
            return;
        }

        Knockout(hit.rigidbody, impulse, hit.point);
    }

    public void Knockout(Rigidbody bone, Vector3 impulse, Vector3 point)
    {
        if (IsKO) return;
        IsKO = true;

        // Leave vehicles / pipes / moving parents so the body flies freely.
        Transform levelRoot = LevelManager.I != null && LevelManager.I.CurrentLevel != null
            ? LevelManager.I.CurrentLevel.transform : null;
        transform.SetParent(levelRoot, true);

        if (animator != null) animator.enabled = false;
        foreach (Rigidbody rb in bodies)
            if (rb != null && rb != heldItem) rb.isKinematic = false;

        if (bone != null) bone.AddForceAtPosition(impulse, point, ForceMode.Impulse);
        if (pelvis != null) pelvis.AddForce(impulse * 0.5f, ForceMode.Impulse);

        GameEvents.RaiseKO(this);
    }
}
