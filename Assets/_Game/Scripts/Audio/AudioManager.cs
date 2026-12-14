using UnityEngine;

// Put on _Managers with one AudioSource. Plays punch + random meme clip on every KO.
[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    public AudioClip punchClip;
    public AudioClip[] memeClips;

    AudioSource source;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        GameEvents.EnemyKnockedOut += OnKO;
    }

    void OnDestroy() => GameEvents.EnemyKnockedOut -= OnKO;

    void OnKO(RagdollEnemy e)
    {
        if (SaveService.GetToggle("sound") && punchClip != null) source.PlayOneShot(punchClip);
        if (SaveService.GetToggle("meme") && memeClips != null && memeClips.Length > 0)
            source.PlayOneShot(memeClips[Random.Range(0, memeClips.Length)]);
    }
}
