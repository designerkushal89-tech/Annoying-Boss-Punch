using UnityEngine;

// Temporary one-body physics target for the Phase 0 grey-box scene.
// Replace this with RagdollEnemy after importing and configuring a humanoid FBX.
[RequireComponent(typeof(Rigidbody))]
public class PrototypeBossTarget : MonoBehaviour, IHittable
{
    public static int TotalKOs { get; private set; }
    public static int TargetCount { get; private set; }
    private Rigidbody body;
    private bool knockedOut;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        TargetCount++;
    }

    private void OnDestroy() { TargetCount = Mathf.Max(0, TargetCount - 1); }

    public void OnHit(RaycastHit hit, Vector3 impulse)
    {
        if (knockedOut) return;
        knockedOut = true;
        body.isKinematic = false;
        body.AddForceAtPosition(impulse, hit.point, ForceMode.Impulse);
        TotalKOs++;
        Debug.Log("Prototype boss hit. KO count: " + TotalKOs);
    }

    public static void ResetCounter()
    {
        TotalKOs = 0;
    }

    public static void ResetLevel()
    {
        TotalKOs = 0;
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }
}
