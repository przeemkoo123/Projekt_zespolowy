using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedural PCM audio synthesizer and static gain-layer mixer for Shadowblade.
/// Generates every combat SFX, UI click, milestone sting, and a looping gothic ambient drone bed
/// with 5 ms fade-in/out envelopes to eliminate audio clicks.
/// </summary>
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    private const int SampleRate = 22050;
    private const string MusicPrefKey = "Shadowblade_MusicVol";
    private const string SfxPrefKey = "Shadowblade_SFXVol";

    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource ambientSource;

    public float MusicVolume { get; private set; } = 0.7f;
    public float SFXVolume { get; private set; } = 0.85f;
    public bool IsPausedDucked { get; private set; }

    public AudioSource SfxSource => sfxSource;
    public AudioSource MusicSource => musicSource;
    public AudioSource AmbientSource => ambientSource;

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private float baseMusicGain = 0.24f;
    private float baseAmbientGain = 0.16f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        MusicVolume = PlayerPrefs.GetFloat(MusicPrefKey, 0.7f);
        SFXVolume = PlayerPrefs.GetFloat(SfxPrefKey, 0.85f);

        EnsureSources();
        SynthesizeAllClips();
        StartBeds();
        ApplyVolumes();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void EnsureSources()
    {
        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;

        if (ambientSource == null) ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.playOnAwake = false;
        ambientSource.loop = true;
        ambientSource.spatialBlend = 0f;
    }

    public void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicPrefKey, MusicVolume);
        ApplyVolumes();
    }

    public void SetSFXVolume(float value)
    {
        SFXVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxPrefKey, SFXVolume);
        ApplyVolumes();
    }

    public void SetPaused(bool paused)
    {
        IsPausedDucked = paused;
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        float duck = IsPausedDucked ? 0.5f : 1f;
        if (musicSource != null) musicSource.volume = baseMusicGain * MusicVolume * duck;
        if (ambientSource != null) ambientSource.volume = baseAmbientGain * MusicVolume * duck;
        if (sfxSource != null) sfxSource.volume = SFXVolume;
    }

    public void PlaySound(string soundName)
    {
        if (string.IsNullOrEmpty(soundName) || sfxSource == null) return;
        if (!clips.TryGetValue(soundName, out AudioClip clip) || clip == null) return;

        bool varyPitch = soundName == "slash" || soundName == "enemy_hit" || soundName == "item_pickup" || soundName == "dodge";
        sfxSource.pitch = varyPitch ? Random.Range(0.92f, 1.08f) : 1f;
        sfxSource.PlayOneShot(clip, SFXVolume);
    }

    private void StartBeds()
    {
        if (ambientSource != null && clips.TryGetValue("ambient_bed", out AudioClip amb))
        {
            ambientSource.clip = amb;
            ambientSource.Play();
        }
        if (musicSource != null && clips.TryGetValue("music_drone", out AudioClip mus))
        {
            musicSource.clip = mus;
            musicSource.Play();
        }
    }

    private void SynthesizeAllClips()
    {
        clips["slash"] = BuildFilteredNoiseSweep(0.14f, 650f, 180f, 0.45f, "sfx_slash");
        clips["enemy_hit"] = BuildToneSweep(0.11f, 240f, 95f, 0.50f, true, "sfx_enemy_hit");
        clips["crit_hit"] = BuildTriadOrChord(new[] { 440f, 660f, 880f }, 0.08f, 0.45f, false, "sfx_crit_hit");
        clips["heavy_hit"] = BuildToneSweep(0.24f, 145f, 48f, 0.65f, true, "sfx_heavy_hit");
        clips["player_hurt"] = BuildToneSweep(0.18f, 190f, 80f, 0.55f, true, "sfx_player_hurt");
        clips["dodge"] = BuildFilteredNoiseSweep(0.13f, 420f, 950f, 0.35f, "sfx_dodge");
        clips["item_pickup"] = BuildToneSweep(0.10f, 880f, 1320f, 0.42f, false, "sfx_pickup");
        clips["chest_open"] = BuildTriadOrChord(new[] { 392f, 494f, 587f, 784f }, 0.09f, 0.42f, false, "sfx_chest");
        clips["checkpoint"] = BuildTriadOrChord(new[] { 293.66f, 369.99f, 440f, 587.33f }, 0.14f, 0.40f, false, "sfx_checkpoint");
        clips["level_up"] = BuildTriadOrChord(new[] { 523.25f, 659.25f, 783.99f }, 0.13f, 0.48f, false, "sfx_levelup");
        clips["boss_roar"] = BuildToneSweep(0.55f, 115f, 55f, 0.62f, true, "sfx_boss_roar");
        clips["boss_slam"] = BuildToneSweep(0.42f, 130f, 38f, 0.72f, true, "sfx_boss_slam");
        clips["victory"] = BuildTriadOrChord(new[] { 392f, 493.88f, 587.33f, 783.99f, 987.77f }, 0.15f, 0.48f, false, "sfx_victory");
        clips["game_over"] = BuildTriadOrChord(new[] { 329.63f, 293.66f, 246.94f, 196f }, 0.18f, 0.44f, false, "sfx_gameover");
        clips["ui_click"] = BuildFilteredNoiseSweep(0.03f, 900f, 450f, 0.30f, "sfx_ui_click");
        clips["ambient_bed"] = BuildBrownNoiseLoop(6.0f, 0.32f, "ambient_bed");
        clips["music_drone"] = BuildGothicDroneLoop(6.0f, 0.34f, "music_drone");
    }

    private AudioClip BuildToneSweep(float duration, float fStart, float fEnd, float gain, bool gritty, string clipName)
    {
        int samples = Mathf.Max(256, Mathf.RoundToInt(SampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float freq = Mathf.Lerp(fStart, fEnd, t);
            phase += 2f * Mathf.PI * freq / SampleRate;
            float wave = Mathf.Sin(phase);
            if (gritty) wave = Mathf.Clamp(wave * 1.6f + Mathf.Sin(phase * 2.1f) * 0.35f, -1f, 1f);
            float env = (1f - t) * FadeEnvelope(i, samples);
            data[i] = wave * env * gain;
        }
        return CreateClip(clipName, data);
    }

    private AudioClip BuildFilteredNoiseSweep(float duration, float cutoffStart, float cutoffEnd, float gain, string clipName)
    {
        int samples = Mathf.Max(256, Mathf.RoundToInt(SampleRate * duration));
        float[] data = new float[samples];
        float lp = 0f;
        uint rng = 2463534242u;
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            float white = ((rng & 0xFFFF) / 32768f) - 1f;
            float alpha = Mathf.Clamp01(Mathf.Lerp(cutoffStart, cutoffEnd, t) / (SampleRate * 0.5f));
            lp += alpha * (white - lp);
            float env = Mathf.Sin(t * Mathf.PI) * FadeEnvelope(i, samples);
            data[i] = lp * env * gain * 2.2f;
        }
        return CreateClip(clipName, data);
    }

    private AudioClip BuildTriadOrChord(float[] freqs, float noteDur, float gain, bool gritty, string clipName)
    {
        int noteSamples = Mathf.RoundToInt(SampleRate * noteDur);
        int stepSamples = Mathf.RoundToInt(noteSamples * 0.82f);
        int totalSamples = stepSamples * (freqs.Length - 1) + noteSamples + 256;
        float[] data = new float[totalSamples];

        for (int n = 0; n < freqs.Length; n++)
        {
            int offset = n * stepSamples;
            float phase = 0f;
            for (int i = 0; i < noteSamples && (offset + i) < totalSamples; i++)
            {
                float t = (float)i / noteSamples;
                phase += 2f * Mathf.PI * freqs[n] / SampleRate;
                float wave = Mathf.Sin(phase) + (gritty ? 0.25f * Mathf.Sign(Mathf.Sin(phase)) : 0.18f * Mathf.Sin(phase * 2f));
                float env = (1f - t * 0.65f) * FadeEnvelope(i, noteSamples);
                data[offset + i] += wave * env * gain * 0.65f;
            }
        }
        return CreateClip(clipName, data);
    }

    private AudioClip BuildBrownNoiseLoop(float duration, float gain, string clipName)
    {
        int samples = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[samples];
        float brown = 0f;
        uint rng = 135792468u;
        for (int i = 0; i < samples; i++)
        {
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            float white = ((rng & 0xFFFF) / 32768f) - 1f;
            brown = (brown + 0.025f * white) / 1.025f;
            float windSwell = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * i / samples);
            data[i] = Mathf.Clamp(brown * 3.5f, -1f, 1f) * windSwell * gain * FadeEnvelope(i, samples, 0.03f);
        }
        return CreateClip(clipName, data);
    }

    private AudioClip BuildGothicDroneLoop(float duration, float gain, string clipName)
    {
        int samples = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[samples];
        // D minor gothic root + fifth + eerie minor third pulse aligned to integer cycles over 6s
        float f1 = 73.5f;   // ~D2 (441 cycles in 6s)
        float f2 = 110.0f;  // A2 (660 cycles in 6s)
        float f3 = 174.5f;  // ~F3 (1047 cycles in 6s)
        for (int i = 0; i < samples; i++)
        {
            float tSec = (float)i / SampleRate;
            float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * i / samples);
            float s = Mathf.Sin(2f * Mathf.PI * f1 * tSec) * 0.50f
                    + Mathf.Sin(2f * Mathf.PI * f2 * tSec) * 0.30f
                    + Mathf.Sin(2f * Mathf.PI * f3 * tSec) * 0.16f * swell;
            data[i] = s * gain * FadeEnvelope(i, samples, 0.02f);
        }
        return CreateClip(clipName, data);
    }

    private static float FadeEnvelope(int index, int totalSamples, float edgeSeconds = 0.005f)
    {
        int edgeSamples = Mathf.Max(8, Mathf.RoundToInt(SampleRate * edgeSeconds));
        if (index < edgeSamples) return (float)index / edgeSamples;
        int fromEnd = totalSamples - 1 - index;
        if (fromEnd < edgeSamples) return Mathf.Max(0f, (float)fromEnd / edgeSamples);
        return 1f;
    }

    private static AudioClip CreateClip(string clipName, float[] samples)
    {
        AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
