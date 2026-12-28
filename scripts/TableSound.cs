using Godot;
using System;

namespace CueAndChaos;

public enum FloorSurface { Parquet, Tile, Carpet }

// Routes sound through the 4 buses (Master, Ambient, SFX, UI) using Kenney CC0 OGG assets (E-01..E-12)
// with procedural warm cafe ambience and fallback transients.
public sealed class TableSound
{
    private readonly AudioStreamPlayer[] _sfxPlayers = new AudioStreamPlayer[8];
    private readonly AudioStreamPlayer[] _uiPlayers = new AudioStreamPlayer[4];
    private readonly AudioStreamPlayer _ambientPlayer;
    private readonly AudioStream[] _impacts = new AudioStream[4];
    private readonly AudioStream[] _woodSteps = new AudioStream[2];
    private readonly AudioStream[] _tileSteps = new AudioStream[2];
    private readonly AudioStream[] _carpetSteps = new AudioStream[2];
    private readonly AudioStream _doorOpen;
    private readonly AudioStream _skillCoin;
    private readonly AudioStream _uiClick;
    private readonly AudioStream _uiSwitch;
    private readonly AudioStreamWav _foulTone;
    private readonly AudioStreamWav _winChime;
    private readonly ulong[] _lastImpact = new ulong[4];
    private int _nextSfx;
    private int _nextUi;
    private int _foot;

    public FloorSurface Surface { get; set; } = FloorSurface.Parquet;

    public TableSound(Node parent, bool enableAmbience = false)
    {
        for (int i = 0; i < _sfxPlayers.Length; i++)
        {
            _sfxPlayers[i] = new AudioStreamPlayer { Name = $"Sfx{i}", Bus = BusOrMaster("SFX") };
            parent.AddChild(_sfxPlayers[i]);
        }
        for (int i = 0; i < _uiPlayers.Length; i++)
        {
            _uiPlayers[i] = new AudioStreamPlayer { Name = $"Ui{i}", Bus = BusOrMaster("UI") };
            parent.AddChild(_uiPlayers[i]);
        }
        _ambientPlayer = new AudioStreamPlayer
        {
            Name = "CafeAmbience",
            Bus = BusOrMaster("Ambient"),
            VolumeDb = -22f
        };
        parent.AddChild(_ambientPlayer);

        // E-01..E-06: footsteps for 3 indoor surfaces (parquet, tile, carpet).
        _woodSteps[0] = LoadOrFallback("res://assets/audio/footsteps/footstep_wood_000.ogg", () => Tread(91));
        _woodSteps[1] = LoadOrFallback("res://assets/audio/footsteps/footstep_wood_001.ogg", () => Tread(106));
        _tileSteps[0] = LoadOrFallback("res://assets/audio/footsteps/footstep_concrete_000.ogg", () => Tread(148));
        _tileSteps[1] = LoadOrFallback("res://assets/audio/footsteps/footstep_concrete_001.ogg", () => Tread(164));
        _carpetSteps[0] = LoadOrFallback("res://assets/audio/footsteps/footstep_grass_000.ogg", () => Tread(68));
        _carpetSteps[1] = LoadOrFallback("res://assets/audio/footsteps/footstep_grass_001.ogg", () => Tread(76));

        // E-07..E-08: cue/cushion and ball/pocket impacts.
        var woodImpact = LoadOrFallback("res://assets/audio/sfx/impactWood_medium_000.ogg", () => Click(860, 0.016, .48, 0));
        var ballImpact = LoadOrFallback("res://assets/audio/sfx/impactGeneric_light_000.ogg", () => Click(1730, 0.011, .42, 0));
        _impacts[(int)TablePhysics.Sound.Cue] = woodImpact;
        _impacts[(int)TablePhysics.Sound.Contact] = ballImpact;
        _impacts[(int)TablePhysics.Sound.Cushion] = woodImpact;
        _impacts[(int)TablePhysics.Sound.Drop] = ballImpact;

        // E-09..E-12: door, skill/trophy, UI click/tick, light switch/foul.
        _doorOpen = LoadOrFallback("res://assets/audio/sfx/doorOpen_1.ogg", () => Click(220, 0.06, .35, .04));
        _skillCoin = LoadOrFallback("res://assets/audio/sfx/handleCoins.ogg", () => Tone(880, 0.14, .7));
        _uiClick = LoadOrFallback("res://assets/audio/ui/click1.ogg", () => Tone(1120, 0.055, .72));
        _uiSwitch = LoadOrFallback("res://assets/audio/ui/switch3.ogg", () => Tone(620, 0.07, .65));

        _foulTone = Sequence(new[] { (440.0, 0.11), (311.13, 0.17) });
        _winChime = Sequence(new[] { (523.25, 0.09), (659.25, 0.09), (783.99, 0.22) });

        if (enableAmbience)
        {
            _ambientPlayer.Stream = CafeRoomTone();
            _ambientPlayer.Play();
        }
    }

    private static string BusOrMaster(string name) =>
        AudioServer.GetBusIndex(name) >= 0 ? name : "Master";

    private static AudioStream LoadOrFallback(string path, Func<AudioStream> fallback)
    {
        if (ResourceLoader.Exists(path))
        {
            var stream = GD.Load<AudioStream>(path);
            if (stream != null) return stream;
        }
        return fallback();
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
            bytes[i * 2] = (byte)v;
            bytes[i * 2 + 1] = (byte)(v >> 8);
        }
        return new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = hz };
    }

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
            bytes[i * 2] = (byte)v;
            bytes[i * 2 + 1] = (byte)(v >> 8);
        }
        return new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate };
    }

    private static AudioStreamWav Tone(double hz, double duration, double gain)
    {
        const int rate = 24000;
        int samples = (int)(rate * duration);
        var bytes = new byte[samples * 2];
        for (int i = 0; i < samples; i++)
        {
            double t = i / (double)rate;
            double env = Math.Min(1, t / .005) * Math.Exp(-t / (duration * .45));
            double wave = Math.Clamp(gain * env * Math.Sin(Math.Tau * hz * t), -1, 1);
            short v = (short)(wave * 26000);
            bytes[i * 2] = (byte)v;
            bytes[i * 2 + 1] = (byte)(v >> 8);
        }
        return new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate };
    }

    private static AudioStreamWav Sequence((double Hz, double Duration)[] notes)
    {
        const int rate = 24000;
        int total = 0;
        foreach (var (_, d) in notes) total += (int)(rate * d);
        var bytes = new byte[total * 2];
        int offset = 0;
        foreach (var (hz, duration) in notes)
        {
            int count = (int)(rate * duration);
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)rate;
                double env = Math.Min(1, t / .008) * Math.Min(1, (duration - t) / .02);
                double wave = (.65 * Math.Sin(Math.Tau * hz * t) + .22 * Math.Sin(Math.Tau * hz * 2 * t)) * env;
                short v = (short)(Math.Clamp(wave, -1, 1) * 24000);
                int idx = (offset + i) * 2;
                bytes[idx] = (byte)v;
                bytes[idx + 1] = (byte)(v >> 8);
            }
            offset += count;
        }
        return new AudioStreamWav { Data = bytes, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate };
    }

    // Soft seamless looping indoor cafe ambience (low-passed warm noise + subtle room hum).
    private static AudioStreamWav CafeRoomTone()
    {
        const int rate = 16000;
        const int seconds = 4;
        int samples = rate * seconds;
        var raw = new double[samples];
        var rng = new Random(42071);
        double low = 0, mid = 0;
        for (int i = 0; i < samples; i++)
        {
            double white = rng.NextDouble() * 2 - 1;
            low += 0.015 * (white - low);
            mid += 0.045 * (white - mid);
            double t = i / (double)rate;
            double hum = 0.04 * Math.Sin(Math.Tau * 60 * t) + 0.025 * Math.Sin(Math.Tau * 120 * t);
            double breath = 0.72 + 0.28 * Math.Sin(Math.Tau * t / seconds);
            raw[i] = Math.Clamp((low * 0.9 + (mid - low) * 0.35) * breath + hum, -1, 1);
        }
        // Crossfade loop endpoints smoothly.
        int fade = rate / 4;
        for (int i = 0; i < fade; i++)
        {
            double w = i / (double)fade;
            raw[i] = raw[i] * w + raw[samples - fade + i] * (1 - w);
        }
        var bytes = new byte[samples * 2];
        for (int i = 0; i < samples; i++)
        {
            short v = (short)(raw[i] * 12000);
            bytes[i * 2] = (byte)v;
            bytes[i * 2 + 1] = (byte)(v >> 8);
        }
        return new AudioStreamWav
        {
            Data = bytes,
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = rate,
            LoopMode = AudioStreamWav.LoopModeEnum.Forward,
            LoopBegin = 0,
            LoopEnd = samples
        };
    }

    private AudioStreamPlayer NextSfx() => _sfxPlayers[_nextSfx++ % _sfxPlayers.Length];
    private AudioStreamPlayer NextUi() => _uiPlayers[_nextUi++ % _uiPlayers.Length];

    public void Step(bool running)
    {
        int idx = _foot++ % 2;
        var player = NextSfx();
        switch (Surface)
        {
            case FloorSurface.Tile:
                player.Stream = _tileSteps[idx];
                player.VolumeDb = running ? -14f : -18f;
                player.PitchScale = running ? 1.09f : 1.02f;
                break;
            case FloorSurface.Carpet:
                player.Stream = _carpetSteps[idx];
                player.VolumeDb = running ? -21f : -25f;
                player.PitchScale = running ? 0.86f : 0.80f;
                break;
            default:
                player.Stream = _woodSteps[idx];
                player.VolumeDb = running ? -15f : -19f;
                player.PitchScale = running ? 1.06f : 0.98f;
                break;
        }
        player.Play();
    }

    public void Play(TablePhysics.Sound type, float speed)
    {
        int index = (int)type;
        ulong now = Time.GetTicksMsec();
        if (now - _lastImpact[index] < 27) return;
        _lastImpact[index] = now;
        var player = NextSfx();
        player.Stream = _impacts[index];
        player.VolumeDb = type switch
        {
            TablePhysics.Sound.Cushion => Mathf.Lerp(-26f, -12f, Mathf.Clamp(speed / 3.4f, 0, 1)),
            TablePhysics.Sound.Drop => -10f,
            _ => Mathf.Lerp(-22f, -6f, Mathf.Clamp(speed / 3.4f, 0, 1))
        };
        player.PitchScale = type switch
        {
            TablePhysics.Sound.Cushion => 0.78f + 0.03f * Math.Min(4, speed),
            TablePhysics.Sound.Drop => 0.72f,
            TablePhysics.Sound.Contact => 1.18f + 0.035f * Math.Min(5, speed),
            _ => 0.95f + 0.03f * Math.Min(5, speed)
        };
        player.Play();
    }

    public void Door()
    {
        var p = NextSfx();
        p.Stream = _doorOpen;
        p.VolumeDb = -9f;
        p.PitchScale = 0.96f;
        p.Play();
    }

    public void Switch()
    {
        var p = NextSfx();
        p.Stream = _uiSwitch;
        p.VolumeDb = -10f;
        p.PitchScale = 1.04f;
        p.Play();
    }

    public void SkillPickup()
    {
        var p = NextSfx();
        p.Stream = _skillCoin;
        p.VolumeDb = -10f;
        p.PitchScale = 1.05f;
        p.Play();
    }

    public void SkillActivate()
    {
        var p = NextSfx();
        p.Stream = _skillCoin;
        p.VolumeDb = -8f;
        p.PitchScale = 1.24f;
        p.Play();
    }

    public void UiClick()
    {
        var p = NextUi();
        p.Stream = _uiClick;
        p.VolumeDb = -10f;
        p.PitchScale = 1f;
        p.Play();
    }

    public void Tick(int secondsLeft)
    {
        var p = NextUi();
        p.Stream = _uiClick;
        p.VolumeDb = secondsLeft <= 1 ? -7f : -11f;
        p.PitchScale = secondsLeft <= 1 ? 1.32f : 1.14f;
        p.Play();
    }

    public void Foul()
    {
        var p = NextUi();
        p.Stream = _foulTone;
        p.VolumeDb = -10f;
        p.PitchScale = 1f;
        p.Play();
    }

    public void Win()
    {
        var p = NextUi();
        p.Stream = _winChime;
        p.VolumeDb = -9f;
        p.PitchScale = 1f;
        p.Play();
    }

    public void TrophyFanfare()
    {
        SkillActivate();
        Win();
    }

    public void Stop()
    {
        foreach (var player in _sfxPlayers) player.Stop();
        foreach (var player in _uiPlayers) player.Stop();
        _ambientPlayer.Stop();
    }
}
