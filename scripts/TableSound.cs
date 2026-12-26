using Godot;
using System;

namespace CueAndChaos;

// Short, non-musical impact transients. No samples or external audio assets.
public sealed class TableSound
{
    private readonly AudioStreamPlayer[] _players = new AudioStreamPlayer[8];
    private readonly AudioStreamWav[] _sounds = new AudioStreamWav[4];
    private readonly ulong[] _last = new ulong[4];
    private int _next;
    private int _foot;
    private readonly AudioStreamWav[] _steps = { Tread(91), Tread(106) };

    public TableSound(Node parent)
    {
        for (int i = 0; i < _players.Length; i++)
        {
            _players[i] = new AudioStreamPlayer { Name = $"Impact{i}" };
            parent.AddChild(_players[i]);
        }
        _sounds[0] = Click(860, 0.016, .48, 0);
        _sounds[1] = Click(1730, 0.011, .42, 0);
        _sounds[2] = Click(285, 0.028, .12, 0);
        _sounds[3] = Click(194, 0.045, .34, .066);
    }

    private static AudioStreamWav Click(double frequency, double decay, double noise, double echo)
    {
        const int hz = 24000;
        int samples = (int)(hz * (decay * 7 + echo));
        var bytes = new byte[samples * 2];
        var rng = new Random((int)frequency);
        double Pulse(double t) => Math.Exp(-t / decay) * (
            .51 * Math.Sin(frequency * t * Math.Tau) +
            .23 * Math.Sin(frequency * 2.62 * t * Math.Tau) +
            noise * (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 210));
        for (int i = 0; i < samples; i++)
        {
            double t = (double)i / hz;
            double value = Pulse(t);
            if (echo > 0 && t > echo) value += .62 * Pulse(t - echo);
            short v = (short)(Math.Clamp(value, -1, 1) * 28000);
            bytes[i*2] = (byte)v;
            bytes[i*2+1] = (byte)(v >> 8);
        }
        return new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = hz };
    }

    // A short damped tap with a filtered noise attack for the wood floor.
    private static AudioStreamWav Tread(int hz)
    {
        const int rate = 24000;
        var bytes = new byte[rate / 5 * 2];
        var random = new Random(hz);
        double noise = 0;
        for (int i = 0; i < bytes.Length / 2; i++)
        {
            double t = i / (double)rate;
            noise += .17 * (random.NextDouble() * 2 - 1 - noise);
            double thud = .62 * Math.Sin(Math.Tau * hz * t) * Math.Exp(-32 * t);
            double scuff = 1.3 * noise * Math.Exp(-23 * t);
            double wave = Math.Clamp((thud + scuff) * Math.Min(1, t / .004), -1, 1);
            short v = (short)(wave * short.MaxValue);
            bytes[i*2] = (byte)v;
            bytes[i*2+1] = (byte)(v >> 8);
        }
        return new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate };
    }

    public void Step(bool running)
    {
        var player = _players[_next++ % _players.Length];
        player.Stream = _steps[_foot++ % 2];
        player.VolumeDb = running ? -17 : -21;
        player.PitchScale = running ? 1.07f : 1f;
        player.Play();
    }

    public void Stop()
    {
        foreach (var player in _players) player.Stop();
    }

    public void Play(TablePhysics.Sound type, float speed)
    {
        int index = (int)type;
        ulong now = Time.GetTicksMsec();
        if (now - _last[index] < 27) return;
        _last[index] = now;
        var player = _players[_next++ % _players.Length];
        player.Stream = _sounds[index];
        player.VolumeDb = Mathf.Lerp(-24, -7, Mathf.Clamp(speed / 3.4f, 0, 1));
        player.PitchScale = .94f + .035f * Math.Min(5, speed);
        player.Play();
    }
}
