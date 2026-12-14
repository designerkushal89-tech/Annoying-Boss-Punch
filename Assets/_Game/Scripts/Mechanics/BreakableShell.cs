using UnityEngine;

// Level 12 ice block. Layer: Interactable. First hit shatters it (no KO); the character inside becomes hittable.
public class BreakableShell : MonoBehaviour, IHittable
{
    public GameObject shardsPrefab;   // pre-broken pieces, each with Rigidbody (layer Props)
    public float explosionForce = 3f;

    public void OnHit(RaycastHit hit, Vector3 impulse)
    {
        if (shardsPrefab != null)
        {
            GameObject shards = Instantiate(shardsPrefab, transform.position, transform.rotation, transform.parent);
            foreach (Rigidbody rb in shards.GetComponentsInChildren<Rigidbody>())
                rb.AddExplosionForce(explosionForce, hit.point, 2f, 0.2f, ForceMode.Impulse);
        }
        gameObject.SetActive(false);
    }
}
