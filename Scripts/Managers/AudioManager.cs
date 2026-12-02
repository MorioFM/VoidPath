using System;
using Godot;

namespace VoidPath.Managers;

/// <summary>
/// Менеджер звука с пулом AudioStreamPlayer и процедурными sci-fi плейсхолдерами.
/// Поддерживает замену звуков через [Export] и ограничение частоты для стабильного FPS.
/// </summary>
public partial class AudioManager : Node
{
    [Export] public AudioStream? LaserStream { get; set; }
    [Export] public AudioStream? HitStream { get; set; }
    [Export] public AudioStream? ExplosionStream { get; set; }
    [Export] public AudioStream? PickupStream { get; set; }
    [Export] public AudioStream? LevelUpStream { get; set; }
    [Export] public AudioStream? HurtStream { get; set; }
    [Export] public AudioStream? AlertStream { get; set; }

    private const int PlayerPoolSize = 12;
    private const int SampleRate = 22050;

    private readonly AudioStreamPlayer[] _players = new AudioStreamPlayer[PlayerPoolSize];
    private int _nextPlayerIndex;

    private float _elapsed;
    private float _nextLaserTime;
    private float _nextHitTime;
    private float _nextExplosionTime;
    private float _nextPickupTime;

    public bool IsMuted { get; private set; }
    public float MasterVolume { get; private set; } = 0.85f;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;

        for (int i = 0; i < PlayerPoolSize; i++)
        {
            AudioStreamPlayer p = new();
            AddChild(p);
            _players[i] = p;
        }

        // Генерируем компактные WAV-сэмплы один раз при старте, если не назначены свои ассеты
        LaserStream ??= BuildToneSweep(0.065f, 780f, 340f, 0.22f, square: false);
        HitStream ??= BuildToneSweep(0.045f, 260f, 120f, 0.22f, square: true);
        ExplosionStream ??= BuildNoiseBurst(0.16f, 0.32f);
        PickupStream ??= BuildToneSweep(0.075f, 660f, 1180f, 0.20f, square: false);
        LevelUpStream ??= BuildArpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.065f, 0.26f);
        HurtStream ??= BuildToneSweep(0.16f, 190f, 85f, 0.34f, square: true);
        AlertStream ??= BuildArpeggio(new[] { 440f, 620f, 440f, 620f }, 0.08f, 0.26f);
    }

    public override void _Process(double delta)
    {
        _elapsed += (float)delta;
        if (_elapsed > 100000f)
        {
            _elapsed = 0f;
            _nextLaserTime = 0f;
            _nextHitTime = 0f;
            _nextExplosionTime = 0f;
            _nextPickupTime = 0f;
        }
    }

    public void Configure(bool muted, float volume)
    {
        IsMuted = muted;
        MasterVolume = Mathf.Clamp(volume, 0f, 1f);
    }

    public void PlayLaser()
    {
        if (_elapsed < _nextLaserTime) return;
        _nextLaserTime = _elapsed + 0.07f;
        PlayOneShot(LaserStream, -8f, 0.08f);
    }

    public void PlayHit()
    {
        if (_elapsed < _nextHitTime) return;
        _nextHitTime = _elapsed + 0.05f;
        PlayOneShot(HitStream, -10f, 0.12f);
    }

    public void PlayExplosion()
    {
        if (_elapsed < _nextExplosionTime) return;
        _nextExplosionTime = _elapsed + 0.07f;
        PlayOneShot(ExplosionStream, -5f, 0.14f);
    }

    public void PlayPickup()
    {
        if (_elapsed < _nextPickupTime) return;
        _nextPickupTime = _elapsed + 0.045f;
        PlayOneShot(PickupStream, -9f, 0.10f);
    }

    public void PlayLevelUp() => PlayOneShot(LevelUpStream, -3f, 0f);
    public void PlayHurt() => PlayOneShot(HurtStream, -3f, 0.05f);
    public void PlayAlert() => PlayOneShot(AlertStream, -3f, 0f);

    private void PlayOneShot(AudioStream? stream, float baseDb, float pitchVariance)
    {
        if (IsMuted || stream == null || MasterVolume <= 0.01f)
        {
            return;
        }

        AudioStreamPlayer player = _players[_nextPlayerIndex];
        _nextPlayerIndex = (_nextPlayerIndex + 1) % PlayerPoolSize;

        player.Stream = stream;
        player.VolumeDb = baseDb + Mathf.LinearToDb(MasterVolume);
        player.PitchScale = pitchVariance > 0f
            ? (float)GD.RandRange(1.0 - pitchVariance, 1.0 + pitchVariance)
            : 1f;
        player.Play();
    }

    private static AudioStreamWav BuildToneSweep(float duration, float startHz, float endHz, float amplitude, bool square)
    {
        int samples = Mathf.Max(1, (int)(SampleRate * duration));
        byte[] pcm = new byte[samples * 2];
        double phase = 0.0;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = (1f - t) * (1f - t);
            float freq = Mathf.Lerp(startHz, endHz, t);
            phase += freq / SampleRate;
            double s = square ? (Math.Sin(phase * Math.PI * 2.0) >= 0 ? 1.0 : -1.0) : Math.Sin(phase * Math.PI * 2.0);
            short val = (short)Math.Clamp(s * amplitude * env * 32767.0, -32767.0, 32767.0);
            pcm[i * 2] = (byte)(val & 0xFF);
            pcm[i * 2 + 1] = (byte)((val >> 8) & 0xFF);
        }

        return CreateWav(pcm);
    }

    private static AudioStreamWav BuildNoiseBurst(float duration, float amplitude)
    {
        int samples = Mathf.Max(1, (int)(SampleRate * duration));
        byte[] pcm = new byte[samples * 2];
        uint rng = 0x12345678u;
        float lp = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = (1f - t) * (1f - t);
            rng = rng * 1664525u + 1013904223u;
            float white = ((rng >> 16) / 32768f) - 1f;
            lp = lp * 0.7f + white * 0.3f;
            short val = (short)Math.Clamp(lp * amplitude * env * 32767f, -32767f, 32767f);
            pcm[i * 2] = (byte)(val & 0xFF);
            pcm[i * 2 + 1] = (byte)((val >> 8) & 0xFF);
        }

        return CreateWav(pcm);
    }

    private static AudioStreamWav BuildArpeggio(float[] notesHz, float noteDuration, float amplitude)
    {
        int noteSamples = Mathf.Max(1, (int)(SampleRate * noteDuration));
        int totalSamples = noteSamples * notesHz.Length;
        byte[] pcm = new byte[totalSamples * 2];
        double phase = 0.0;

        for (int n = 0; n < notesHz.Length; n++)
        {
            float freq = notesHz[n];
            for (int i = 0; i < noteSamples; i++)
            {
                float t = (float)i / noteSamples;
                float env = 1f - t * 0.65f;
                phase += freq / SampleRate;
                double s = Math.Sin(phase * Math.PI * 2.0);
                int idx = (n * noteSamples + i) * 2;
                short val = (short)Math.Clamp(s * amplitude * env * 32767.0, -32767.0, 32767.0);
                pcm[idx] = (byte)(val & 0xFF);
                pcm[idx + 1] = (byte)((val >> 8) & 0xFF);
            }
        }

        return CreateWav(pcm);
    }

    private static AudioStreamWav CreateWav(byte[] pcm)
    {
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = SampleRate,
            Stereo = false,
            Data = pcm
        };
    }
}

