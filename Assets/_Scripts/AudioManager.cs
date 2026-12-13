using UnityEngine;

/// <summary>
/// Procedural cyberpunk sound-effect synthesizer.
/// Generates crisp retro-futuristic AudioClips at startup so no external
/// audio files are required.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private AudioSource sfxSource;
    private AudioSource pitchSfxSource;
    private AudioSource musicSource;

    private AudioClip bgmClip;
    private AudioClip throwClip;
    private AudioClip embedClip;
    private AudioClip deflectClip;
    private AudioClip coinClip;
    private AudioClip shatterClip;
    private AudioClip buttonClip;
    private AudioClip overdriveClip;
    private AudioClip missionClip;

    private const int SAMPLE_RATE = 44100;
    private const string PREF_SFX     = "SoundEnabled";
    private const string PREF_MUSIC   = "MusicEnabled";
    private const string PREF_VIBRATE = "VibrateEnabled";

    public static bool IsSfxEnabled()     => PlayerPrefs.GetInt(PREF_SFX,     1) == 1;
    public static bool IsMusicEnabled()   => PlayerPrefs.GetInt(PREF_MUSIC,   1) == 1;
    public static bool IsSoundEnabled()   => IsSfxEnabled();
    public static bool IsVibrateEnabled() => PlayerPrefs.GetInt(PREF_VIBRATE, 1) == 1;

    public static void SetSfxEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(PREF_SFX, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetMusicEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(PREF_MUSIC, enabled ? 1 : 0);
        PlayerPrefs.Save();
        if (Instance != null) Instance.ApplyMusicMuteState();
    }

    public static void SetSoundEnabled(bool enabled)
    {
        SetSfxEnabled(enabled);
        SetMusicEnabled(enabled);
    }

    public static void SetVibrateEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(PREF_VIBRATE, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void TriggerVibrate()
    {
        if (!IsVibrateEnabled()) return;
#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();

        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        pitchSfxSource = gameObject.AddComponent<AudioSource>();
        pitchSfxSource.playOnAwake = false;
        pitchSfxSource.spatialBlend = 0f;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0.28f;

        GenerateAllClips();
        StartBackgroundMusic();
    }

    private void StartBackgroundMusic()
    {
        if (musicSource == null || bgmClip == null) return;
        musicSource.clip = bgmClip;
        ApplyMusicMuteState();
        if (!musicSource.isPlaying)
            musicSource.Play();
    }

    private void ApplyMusicMuteState()
    {
        if (musicSource == null) return;
        musicSource.mute = !IsMusicEnabled();
    }

    private void GenerateAllClips()
    {
        bgmClip       = CreateSynthwaveBGM("BGM_CyberPulse", 8.0f);
        throwClip     = CreateSweepClip("SFX_Throw",     0.11f, 780f,  260f, 0.35f, false);
        embedClip     = CreateImpactClip("SFX_Embed",    0.14f, 220f,   75f, 0.50f);
        deflectClip   = CreateDeflectClip("SFX_Deflect", 0.28f);
        coinClip      = CreateCoinClip("SFX_Coin",       0.20f);
        shatterClip   = CreateShatterClip("SFX_Shatter", 0.55f);
        buttonClip    = CreateSweepClip("SFX_Button",    0.07f, 620f,  980f, 0.25f, false);
        overdriveClip = CreateSweepClip("SFX_Overdrive", 0.34f, 320f, 1280f, 0.42f, false);
        missionClip   = CreateCoinClip("SFX_Mission",    0.26f);
    }

    // ── Public Play Helpers ──────────────────────────────────────────────────

    public void PlayThrow()     { if (IsSfxEnabled() && throwClip     != null) sfxSource.PlayOneShot(throwClip,     0.85f); }
    public void PlayDeflect()   { if (IsSfxEnabled() && deflectClip   != null) sfxSource.PlayOneShot(deflectClip,   0.90f); }
    public void PlayCoin()      { if (IsSfxEnabled() && coinClip      != null) sfxSource.PlayOneShot(coinClip,      0.85f); }
    public void PlayShatter()   { if (IsSfxEnabled() && shatterClip   != null) sfxSource.PlayOneShot(shatterClip,   1.00f); }
    public void PlayButton()    { if (IsSfxEnabled() && buttonClip    != null) sfxSource.PlayOneShot(buttonClip,    0.70f); }
    public void PlayOverdrive() { if (IsSfxEnabled() && overdriveClip != null) sfxSource.PlayOneShot(overdriveClip, 0.90f); }
    public void PlayMission()   { if (IsSfxEnabled() && missionClip   != null) sfxSource.PlayOneShot(missionClip,   0.95f); }

    public void PlayEmbed(float pitch = 1f)
    {
        if (!IsSfxEnabled() || embedClip == null) return;
        if (pitchSfxSource != null)
        {
            pitchSfxSource.pitch = Mathf.Clamp(pitch, 0.85f, 1.50f);
            pitchSfxSource.PlayOneShot(embedClip, 0.95f);
        }
        else
        {
            sfxSource.PlayOneShot(embedClip, 0.95f);
        }
    }

    // ── Procedural Synthesis ─────────────────────────────────────────────────

    private AudioClip CreateSweepClip(string name, float duration, float startFreq, float endFreq, float volume, bool square)
    {
        int samples = Mathf.CeilToInt(SAMPLE_RATE * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += freq / SAMPLE_RATE;
            float wave = square ? (Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 1f : -1f)
                                : Mathf.Sin(phase * Mathf.PI * 2f);
            float env = (1f - t) * (1f - t);
            data[i] = wave * env * volume;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, SAMPLE_RATE, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateImpactClip(string name, float duration, float startFreq, float endFreq, float volume)
    {
        int samples = Mathf.CeilToInt(SAMPLE_RATE * duration);
        float[] data = new float[samples];
        float phase = 0f;
        System.Random rng = new System.Random(42);

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float freq = Mathf.Lerp(startFreq, endFreq, Mathf.Sqrt(t));
            phase += freq / SAMPLE_RATE;

            float thump = Mathf.Sin(phase * Mathf.PI * 2f);
            float click = t < 0.12f ? ((float)rng.NextDouble() * 2f - 1f) * (1f - t / 0.12f) * 0.6f : 0f;
            float env = Mathf.Exp(-t * 14f);
            data[i] = Mathf.Clamp((thump + click) * env * volume, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, SAMPLE_RATE, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateDeflectClip(string name, float duration)
    {
        int samples = Mathf.CeilToInt(SAMPLE_RATE * duration);
        float[] data = new float[samples];
        float p1 = 0f, p2 = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float f1 = Mathf.Lerp(1450f, 520f, t);
            float f2 = Mathf.Lerp(2180f, 790f, t);
            p1 += f1 / SAMPLE_RATE;
            p2 += f2 / SAMPLE_RATE;

            float metallic = (Mathf.Sin(p1 * Mathf.PI * 2f) + 0.6f * Mathf.Sin(p2 * Mathf.PI * 2f)) * 0.5f;
            float env = Mathf.Exp(-t * 8f);
            data[i] = metallic * env * 0.55f;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, SAMPLE_RATE, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateCoinClip(string name, float duration)
    {
        int samples = Mathf.CeilToInt(SAMPLE_RATE * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float freq = t < 0.35f ? 987.77f : 1318.51f; // B5 -> E6
            phase += freq / SAMPLE_RATE;
            float env = t < 0.35f ? 1f : Mathf.Exp(-(t - 0.35f) * 9f);
            data[i] = Mathf.Sin(phase * Mathf.PI * 2f) * env * 0.42f;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, SAMPLE_RATE, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateShatterClip(string name, float duration)
    {
        int samples = Mathf.CeilToInt(SAMPLE_RATE * duration);
        float[] data = new float[samples];
        float phase = 0f;
        System.Random rng = new System.Random(1337);

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float boomFreq = Mathf.Lerp(160f, 38f, t);
            phase += boomFreq / SAMPLE_RATE;

            float boom = Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Exp(-t * 5.5f);
            float noise = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 7f) * 0.7f;
            data[i] = Mathf.Clamp((boom + noise) * 0.65f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, SAMPLE_RATE, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateSynthwaveBGM(string name, float duration)
    {
        // Seamless 4-bar cyberpunk synthwave loop at 120 BPM (0.5s/beat, 2.0s/bar -> 8.0s total)
        int samples = Mathf.CeilToInt(SAMPLE_RATE * duration);
        float[] data = new float[samples];

        // 4-bar chord roots (Am -> F -> C -> G): A1, F1, C2, G1
        float[] bassFreqs = { 55.00f, 43.65f, 65.41f, 49.00f };
        // Arpeggio notes per chord (16th-note cyberpunk shimmer)
        float[][] arpNotes =
        {
            new float[] { 220.00f, 261.63f, 329.63f, 440.00f }, // Am
            new float[] { 174.61f, 220.00f, 261.63f, 349.23f }, // F
            new float[] { 261.63f, 329.63f, 392.00f, 523.25f }, // C
            new float[] { 196.00f, 246.94f, 293.66f, 392.00f }  // G
        };

        float bassPhase = 0f;
        float padPhase1 = 0f;
        float padPhase2 = 0f;
        float arpPhase = 0f;
        System.Random rng = new System.Random(2077);

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / SAMPLE_RATE;
            int bar = Mathf.Clamp((int)(t / 2.0f), 0, 3);
            float barLocal = t - bar * 2.0f;

            // Driving 8th-note synthwave bassline
            float eighthPos = Mathf.Repeat(t * 4.0f, 1.0f); // 4 eighths per sec at 120 BPM
            float bassEnv = Mathf.Exp(-eighthPos * 3.8f);
            float fBass = bassFreqs[bar];
            bassPhase += fBass / SAMPLE_RATE;
            float sawBass = (2f * Mathf.Repeat(bassPhase, 1f) - 1f) * 0.55f + Mathf.Sin(bassPhase * Mathf.PI * 2f) * 0.45f;
            float bass = sawBass * bassEnv * 0.34f;

            // Warm atmospheric pad (root * 2 + fifth)
            padPhase1 += (fBass * 2f) / SAMPLE_RATE;
            padPhase2 += (fBass * 3f) / SAMPLE_RATE;
            float padEnv = Mathf.Sin(Mathf.Clamp01(barLocal / 2.0f) * Mathf.PI) * 0.65f + 0.35f;
            float pad = (Mathf.Sin(padPhase1 * Mathf.PI * 2f) + 0.5f * Mathf.Sin(padPhase2 * Mathf.PI * 2f)) * 0.10f * padEnv;

            // 16th-note neon arpeggio
            int step16 = (int)(t * 8.0f);
            float stepPos = Mathf.Repeat(t * 8.0f, 1.0f);
            float fArp = arpNotes[bar][step16 % 4];
            arpPhase += fArp / SAMPLE_RATE;
            float arpEnv = Mathf.Exp(-stepPos * 5.2f);
            float arp = Mathf.Sin(arpPhase * Mathf.PI * 2f) * arpEnv * 0.14f;

            // Subtle kick pulse on every quarter beat (2 Hz)
            float beatPos = Mathf.Repeat(t * 2.0f, 1.0f);
            float kick = beatPos < 0.14f
                ? Mathf.Sin(Mathf.Lerp(130f, 42f, beatPos / 0.14f) * beatPos * Mathf.PI * 2f) * Mathf.Exp(-beatPos * 24f) * 0.24f
                : 0f;

            // Light off-beat hi-hat tick
            float hatPos = Mathf.Repeat(t * 2.0f + 0.5f, 1.0f);
            float hat = hatPos < 0.04f ? ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-hatPos * 75f) * 0.06f : 0f;

            // Gentle loop-boundary crossfade (15ms) to ensure zero click at wrap
            float edgeFade = 1f;
            if (t < 0.015f) edgeFade = t / 0.015f;
            else if (duration - t < 0.015f) edgeFade = (duration - t) / 0.015f;

            data[i] = Mathf.Clamp((bass + pad + arp + kick + hat) * edgeFade, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, SAMPLE_RATE, false);
        clip.SetData(data, 0);
        return clip;
    }
}
