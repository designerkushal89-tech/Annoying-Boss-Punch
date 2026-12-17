using UnityEngine;

// Put on the boss prefab next to RagdollEnemy. Starts the Animator on a random idle state
// (Idle, Yell, Phone...) at a random point, so bosses standing side by side never move in sync.
public class BossIdleVariety : MonoBehaviour
{
    public Animator animator;
    [Tooltip("Animator state names to pick from. Missing states are skipped.")]
    public string[] idleStates = { "Idle", "Yell", "Phone" };
    public Vector2 speedRange = new Vector2(0.9f, 1.1f);

    void Start()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        int start = Random.Range(0, idleStates.Length);
        for (int i = 0; i < idleStates.Length; i++)
        {
            string state = idleStates[(start + i) % idleStates.Length];
            if (!animator.HasState(0, Animator.StringToHash(state))) continue;
            animator.Play(state, 0, Random.value);
            break;
        }
        animator.speed = Random.Range(speedRange.x, speedRange.y);
    }
}
