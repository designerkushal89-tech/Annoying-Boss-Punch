using System.Collections;
using UnityEngine;

// Put on _Managers. Game feel for punches: camera shake, spark burst at the hit point,
// a short hit-stop on knockouts, and phone vibration (setting "vibration").
public class HitFeedback : MonoBehaviour
{
    public Material sparkMaterial;
    public float shakeOnHit = 0.06f;
    public float shakeOnKO = 0.16f;
    public float shakeTime = 0.2f;
    public float hitStopSeconds = 0.06f;

    Camera cam;
    Vector3 appliedOffset;
    float shakeStart = -1f;
    float shakeAmount;
    ParticleSystem sparks;
    bool hitStopping;

    void Awake()
    {
        GameEvents.PunchLanded += OnLanded;
        GameEvents.EnemyKnockedOut += OnKO;
        BuildSparks();
    }

    void OnDestroy()
    {
        GameEvents.PunchLanded -= OnLanded;
        GameEvents.EnemyKnockedOut -= OnKO;
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        cam.transform.position -= appliedOffset;
        appliedOffset = Vector3.zero;
        float elapsed = Time.unscaledTime - shakeStart;
        if (shakeStart >= 0f && elapsed < shakeTime && Time.timeScale > 0f)
        {
            float strength = shakeAmount * (1f - elapsed / shakeTime);
            appliedOffset = Random.insideUnitSphere * strength;
            cam.transform.position += appliedOffset;
        }
    }

    void OnLanded(Vector3 point, bool hitEnemy)
    {
        Shake(hitEnemy ? shakeOnHit : shakeOnHit * 0.5f);
        if (sparks != null)
        {
            sparks.transform.position = point;
            sparks.Emit(hitEnemy ? 22 : 8);
        }
    }

    void OnKO(RagdollEnemy enemy)
    {
        Shake(shakeOnKO);
        if (!hitStopping && Time.timeScale > 0f) StartCoroutine(HitStop());
#if UNITY_ANDROID || UNITY_IOS
        if (SaveService.GetToggle("vibration")) Handheld.Vibrate();
#endif
    }

    void Shake(float amount)
    {
        bool stillShaking = Time.unscaledTime - shakeStart < shakeTime;
        shakeAmount = stillShaking ? Mathf.Max(shakeAmount, amount) : amount;
        shakeStart = Time.unscaledTime;
    }

    IEnumerator HitStop()
    {
        hitStopping = true;
        float previous = Time.timeScale;
        float slowed = previous * 0.05f;
        Time.timeScale = slowed;
        yield return new WaitForSecondsRealtime(hitStopSeconds);
        // Leave the time scale alone if something else (e.g. pause) changed it meanwhile.
        if (Mathf.Approximately(Time.timeScale, slowed)) Time.timeScale = previous;
        hitStopping = false;
    }

    void BuildSparks()
    {
        GameObject go = new GameObject("HitSparks");
        go.transform.SetParent(transform, false);
        sparks = go.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = sparks.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.5f), new Color(1f, 0.55f, 0.1f));
        main.gravityModifier = 1.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;

        ParticleSystem.EmissionModule emission = sparks.emission;
        emission.rateOverTime = 0f;

        ParticleSystem.ShapeModule shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;

        ParticleSystem.SizeOverLifetimeModule size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer psRenderer = go.GetComponent<ParticleSystemRenderer>();
        if (sparkMaterial != null) psRenderer.sharedMaterial = sparkMaterial;
        else Debug.LogWarning("HitFeedback has no spark material; sparks will use the default material.", this);
    }
}
