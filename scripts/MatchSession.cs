using Godot;
using System;
using System.Collections.Generic;

namespace CueAndChaos;

public sealed class TurnClock
{
    private int _lastWarningSecond = -1;

    public float Limit { get; private set; }
    public float Remaining { get; private set; }
    public bool Enabled => Limit > 0;
    public bool Running { get; private set; }
    public bool InWarning => Enabled && Remaining > 0 && Remaining <= 5f;
    public int WholeSeconds => Mathf.CeilToInt(Mathf.Max(0, Remaining));
    public event Action<int>? WarningTick;

    public void Configure(float limitSeconds)
    {
        Limit = Math.Max(0, limitSeconds);
        Remaining = Limit;
        Running = false;
        _lastWarningSecond = -1;
    }

    public void ResetTurn(bool startRunning = true)
    {
        Remaining = Limit;
        Running = Enabled && startRunning;
        _lastWarningSecond = -1;
    }

    public void SetRunning(bool running)
    {
        Running = Enabled && running && Remaining > 0;
    }

    public bool Advance(float dt)
    {
        if (!Running || !Enabled || dt <= 0) return false;
        Remaining = Math.Max(0, Remaining - dt);
        if (Remaining <= 0)
        {
            Running = false;
            return true;
        }
        int whole = WholeSeconds;
        if (whole is >= 1 and <= 5 && whole != _lastWarningSecond)
        {
            _lastWarningSecond = whole;
            WarningTick?.Invoke(whole);
        }
        return false;
    }
}

public enum RoomId { P1, P2, P3, PE }

// Kept separate from single-rack rules so restarting a duel never wipes unique room wins.
public sealed class TournamentProgress
{
    private readonly HashSet<RoomId> _cleared = new();

    public int Wins => _cleared.Count;
    public bool TrophyClaimed { get; private set; }
    public bool IsCleared(RoomId room) => _cleared.Contains(room);

    public bool IsUnlocked(RoomId room) => room switch
    {
        RoomId.P1 => true,
        RoomId.P2 => _cleared.Contains(RoomId.P1),
        RoomId.P3 => _cleared.Contains(RoomId.P2),
        RoomId.PE => _cleared.Contains(RoomId.P1) && _cleared.Contains(RoomId.P2) && _cleared.Contains(RoomId.P3),
        _ => false
    };

    public bool RecordWin(RoomId room) =>
        room is RoomId.P1 or RoomId.P2 or RoomId.P3 && _cleared.Add(room);

    public bool ClaimTrophy()
    {
        if (!IsUnlocked(RoomId.PE) || TrophyClaimed) return false;
        TrophyClaimed = true;
        return true;
    }

    public void ResetAll()
    {
        _cleared.Clear();
        TrophyClaimed = false;
    }
}

public enum SessionMode { Practice, DuelTutorial, DuelNineBall }

public sealed class MatchSession
{
    public const float DefaultNineBallClock = 25f;

    public SessionMode Mode { get; private set; } = SessionMode.Practice;
    public bool IsPractice => Mode == SessionMode.Practice;
    public bool IsDuel => !IsPractice;
    public NineBallRules Rules { get; } = new();
    public TurnClock Clock { get; } = new();
    public TournamentProgress Tournament { get; } = new();

    public void StartPractice()
    {
        Mode = SessionMode.Practice;
        Clock.Configure(0);
    }

    public void StartDuel(
        RulesFormat format,
        float clockSeconds = DefaultNineBallClock,
        Side starter = Side.Player,
        bool startWithLag = false,
        bool versusAi = false)
    {
        Mode = format == RulesFormat.Tutorial ? SessionMode.DuelTutorial : SessionMode.DuelNineBall;
        Rules.SetSideNames(versusAi ? "Kamu" : "Pihak 1", versusAi ? "Rival" : "Pihak 2");
        if (format == RulesFormat.Tutorial)
        {
            Rules.StartTutorial(starter);
            Clock.Configure(0);
        }
        else
        {
            Rules.StartNineBall(starter, startWithLag);
            Clock.Configure(clockSeconds);
            Clock.ResetTurn(!startWithLag);
        }
    }
}
