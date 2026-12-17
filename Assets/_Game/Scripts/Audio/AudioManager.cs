using UnityEngine;

// Put on _Managers with one AudioSource. Plays swing, hit, KO, level-complete and UI-click sounds.
// Clips left empty are synthesized by ProceduralSfx. The "sound" setting mutes everything;
// "meme" controls the optional random clip on each KO.
[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    public static AudioManager I;

    public AudioClip punchClip;      // knockout
    public AudioClip[] memeClips;
    public AudioClip swingClip;
    public AudioClip hitClip;
    public AudioClip completeClip;
    public AudioClip clickClip;
    [Range(0f, 1f)] public float volume = 0.9f;

    AudioSource source;

    void Awake()
    {
        if (I != null && I != this)
        {
            enabled = false;
            return;
        }
        I = this;
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        if (punchClip == null) punchClip = ProceduralSfx.KO();
        if (swingClip == null) swingClip = ProceduralSfx.Swing();
        if (hitClip == null) hitClip = ProceduralSfx.Hit();
        if (completeClip == null) completeClip = ProceduralSfx.Complete();
        if (clickClip == null) clickClip = ProceduralSfx.Click();

        GameEvents.EnemyKnockedOut += OnKO;
        GameEvents.PunchThrown += OnSwing;
        GameEvents.PunchLanded += OnLanded;
        GameEvents.LevelCompleted += OnComplete;
    }

    void OnDestroy()
    {
        GameEvents.EnemyKnockedOut -= OnKO;
        GameEvents.PunchThrown -= OnSwing;
        GameEvents.PunchLanded -= OnLanded;
        GameEvents.LevelCompleted -= OnComplete;
        if (I == this) I = null;
    }

    public void PlayClick() => Play(clickClip, 0.6f, false);

    void OnSwing() => Play(swingClip, 0.5f, true);
    void OnLanded(Vector3 point, bool hitEnemy) => Play(hitClip, hitEnemy ? 0.9f : 0.5f, true);
    void OnComplete(int level) => Play(completeClip, 0.8f, false);

    void OnKO(RagdollEnemy e)
    {
        Play(punchClip, 1f, true);
        if (SaveService.GetToggle("meme") && memeClips != null && memeClips.Length > 0)
            Play(memeClips[Random.Range(0, memeClips.Length)], 1f, false);
    }

    void Play(AudioClip clip, float clipVolume, bool varyPitch)
    {
        if (clip == null || source == null || !SaveService.GetToggle("sound")) return;
        source.pitch = varyPitch ? Random.Range(0.92f, 1.08f) : 1f;
        source.PlayOneShot(clip, clipVolume * volume);
    }
}
