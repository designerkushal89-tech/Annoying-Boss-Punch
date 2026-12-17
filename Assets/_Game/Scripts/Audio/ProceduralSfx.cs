using UnityEngine;

// Sound effects synthesized at startup, so the game has audio without any imported clips.
// Replace any of them by assigning a real AudioClip on AudioManager.
public static class ProceduralSfx
{
    const int Rate = 44100;

    // Short airy whoosh for a punch swing.
    public static AudioClip Swing()
    {
        return Make("sfx_swing", 0.14f, (t, i, s) =>
        {
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.14f));
            s.lowpass += (Noise(i) - s.lowpass) * Mathf.Lerp(0.05f, 0.35f, t / 0.14f);
            return s.lowpass * env * 0.55f;
        });
    }

    // Punchy thump with a falling pitch and a noise smack on top.
    public static AudioClip Hit()
    {
        return Make("sfx_hit", 0.18f, (t, i, s) =>
        {
            s.phase += 2f * Mathf.PI * Mathf.Lerp(120f, 55f, t / 0.18f) / Rate;
            float body = Mathf.Sin(s.phase) * Mathf.Exp(-t * 22f);
            float smack = Noise(i) * Mathf.Exp(-t * 70f) * 0.6f;
            return (body + smack) * 0.9f;
        });
    }

    // Bigger knockout boom with a short crunch.
    public static AudioClip KO()
    {
        return Make("sfx_ko", 0.42f, (t, i, s) =>
        {
            s.phase += 2f * Mathf.PI * Mathf.Lerp(95f, 32f, Mathf.Sqrt(t / 0.42f)) / Rate;
            float body = Mathf.Sin(s.phase) * Mathf.Exp(-t * 9f);
            s.lowpass += (Noise(i) - s.lowpass) * 0.3f;
            float crunch = s.lowpass * Mathf.Exp(-t * 30f) * 0.9f;
            return Mathf.Clamp((body + crunch) * 1.1f, -1f, 1f);
        });
    }

    // Soft UI tick.
    public static AudioClip Click()
    {
        return Make("sfx_click", 0.05f, (t, i, s) => Mathf.Sin(2f * Mathf.PI * 1250f * t) * Mathf.Exp(-t * 90f) * 0.5f);
    }

    // Rising four-note fanfare for Level Complete.
    public static AudioClip Complete()
    {
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        const float step = 0.11f;
        return Make("sfx_complete", step * notes.Length + 0.3f, (t, i, s) =>
        {
            int n = Mathf.Min(notes.Length - 1, (int)(t / step));
            float local = t - n * step;
            float decay = n == notes.Length - 1 ? 5f : 14f;
            float f = notes[n];
            float tone = Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 3f * t);
            return tone * Mathf.Exp(-local * decay) * 0.35f;
        });
    }

    class State { public float phase; public float lowpass; }

    delegate float Sample(float t, int index, State state);

    static AudioClip Make(string name, float seconds, Sample sample)
    {
        int count = Mathf.CeilToInt(seconds * Rate);
        float[] data = new float[count];
        State state = new State();
        for (int i = 0; i < count; i++)
        {
            float fadeOut = Mathf.Clamp01((count - i) / (Rate * 0.01f));
            data[i] = sample(i / (float)Rate, i, state) * fadeOut;
        }
        AudioClip clip = AudioClip.Create(name, count, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Deterministic white noise in [-1, 1].
    static float Noise(int i)
    {
        uint x = (uint)i * 747796405u + 2891336453u;
        x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u;
        x = (x >> 22) ^ x;
        return x / (float)uint.MaxValue * 2f - 1f;
    }
}
