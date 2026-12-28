using System;
using System.Collections.Generic;

namespace CueAndChaos;

public enum Side { Player, Rival }
public enum RulesFormat { Tutorial, NineBall }
public enum ShotKind { Normal, Break, PushOut }
public enum TurnPhase { Lag, Ready, ChooseAfterIllegalBreak, ChooseAfterPushOut, Finished }
public enum FoulReason { None, Scratch, OffTable, Timeout, WrongFirstContact, NoRailAfterContact, BreakTooFewRails }
public enum DecisionAction { AcceptTable, PassBack }

public sealed record RuleVerdict(
    Side Shooter,
    ShotKind Kind,
    int Target,
    int FirstContact,
    bool IsFoul,
    FoulReason Foul,
    bool IllegalThreePointBreak,
    bool SpotNine,
    bool BallInHand,
    bool ContinueTurn,
    bool PushOutAvailable,
    bool WonByCombination,
    bool WonByBreak,
    bool LostByThreeFouls,
    Side? Winner,
    Side NextSide,
    TurnPhase NextPhase,
    bool IncomingFoulWarning,
    string Summary);

// Pure WPA 9-ball + 4-ball tutorial referee driven by TablePhysics.Shot.
public sealed class NineBallRules
{
    private readonly int[] _fouls = new int[2];
    private readonly string[] _names = { "Pihak 1", "Pihak 2" };
    private Side _returnSide;

    public RulesFormat Format { get; private set; } = RulesFormat.Tutorial;
    public TurnPhase Phase { get; private set; } = TurnPhase.Ready;
    public Side ActiveSide { get; private set; } = Side.Player;
    public Side? LagWinner { get; private set; }
    public Side? Winner { get; private set; }
    public ShotKind CurrentShotKind { get; private set; } = ShotKind.Normal;
    public bool PushOutAvailable { get; private set; }
    public bool BallInHand { get; private set; }
    public bool FoulWarning { get; private set; }
    public RuleVerdict? LastVerdict { get; private set; }

    public static Side Opponent(Side side) => side == Side.Player ? Side.Rival : Side.Player;
    public int ConsecutiveFouls(Side side) => _fouls[(int)side];
    public string NameOf(Side side) => _names[(int)side];

    public void SetSideNames(string playerName, string rivalName)
    {
        _names[0] = string.IsNullOrWhiteSpace(playerName) ? "Pihak 1" : playerName;
        _names[1] = string.IsNullOrWhiteSpace(rivalName) ? "Pihak 2" : rivalName;
    }

    public void StartTutorial(Side starter = Side.Player)
    {
        ResetCommon(RulesFormat.Tutorial, starter);
        Phase = TurnPhase.Ready;
        CurrentShotKind = ShotKind.Normal;
    }

    public void StartNineBall(Side breaker = Side.Player, bool startWithLag = false)
    {
        ResetCommon(RulesFormat.NineBall, breaker);
        Phase = startWithLag ? TurnPhase.Lag : TurnPhase.Ready;
        CurrentShotKind = ShotKind.Break;
    }

    private void ResetCommon(RulesFormat format, Side starter)
    {
        Format = format;
        ActiveSide = starter;
        LagWinner = null;
        Winner = null;
        PushOutAvailable = false;
        BallInHand = false;
        FoulWarning = false;
        LastVerdict = null;
        _returnSide = starter;
        _fouls[0] = 0;
        _fouls[1] = 0;
    }

    public void ResolveLag(Side lagWinner)
    {
        if (Phase != TurnPhase.Lag)
            throw new InvalidOperationException("Lag tidak sedang berlangsung.");
        LagWinner = lagWinner;
        ActiveSide = lagWinner;
    }

    public void ChooseBreaker(Side breaker)
    {
        if (Phase != TurnPhase.Lag)
            throw new InvalidOperationException("Pemilihan pemecah hanya berlaku saat lag.");
        ActiveSide = breaker;
        Phase = TurnPhase.Ready;
        CurrentShotKind = ShotKind.Break;
        PushOutAvailable = false;
        BallInHand = false;
        FoulWarning = false;
    }

    public bool DeclarePushOut()
    {
        if (Format != RulesFormat.NineBall || Phase != TurnPhase.Ready || !PushOutAvailable)
            return false;
        CurrentShotKind = ShotKind.PushOut;
        PushOutAvailable = false;
        return true;
    }

    public void ClearBallInHand() => BallInHand = false;

    public RuleVerdict EvaluateTimeout()
    {
        if (Phase != TurnPhase.Ready)
            throw new InvalidOperationException("Waktu habis hanya dapat dinilai saat giliran aktif.");
        return ApplyFoul(ActiveSide, CurrentShotKind, 0, 0, FoulReason.Timeout, spotNine: false);
    }

    public RuleVerdict EvaluateShot(TablePhysics.Shot shot, IReadOnlyCollection<int>? offTable = null)
    {
        if (Phase != TurnPhase.Ready)
            throw new InvalidOperationException($"Wasit tidak siap menilai pukulan pada fase {Phase}.");
        if (shot == null) throw new ArgumentNullException(nameof(shot));

        Side shooter = ActiveSide;
        Side other = Opponent(shooter);
        ShotKind kind = CurrentShotKind;

        int objectPotted = 0;
        bool ninePotted = false;
        foreach (int id in shot.Potted)
        {
            if (id <= 0) continue;
            objectPotted++;
            if (id == 9) ninePotted = true;
        }

        bool anyOffTable = shot.OffTable.Count > 0;
        bool nineOffTable = shot.OffTable.Contains(9);
        if (offTable != null)
        {
            foreach (int id in offTable)
            {
                anyOffTable = true;
                if (id == 9) nineOffTable = true;
            }
        }

        int objectRails = 0;
        foreach (int id in shot.RailContacts)
            if (id > 0) objectRails++;

        FoulReason foul = DetectFoul(shot, kind, objectPotted, objectRails, anyOffTable);
        if (foul != FoulReason.None)
            return ApplyFoul(shooter, kind, shot.Target, shot.FirstContact, foul, ninePotted || nineOffTable);

        // Legal shot breaks any consecutive foul streak for the shooter.
        _fouls[(int)shooter] = 0;

        if (kind == ShotKind.Break)
            return ResolveLegalBreak(shooter, other, shot, objectPotted, ninePotted);

        if (kind == ShotKind.PushOut)
            return ResolveLegalPushOut(shooter, other, shot, ninePotted);

        return ResolveLegalNormal(shooter, other, shot, objectPotted, ninePotted);
    }

    public string ResolveIllegalBreakChoice(DecisionAction action)
    {
        if (Phase != TurnPhase.ChooseAfterIllegalBreak)
            throw new InvalidOperationException("Tidak ada pilihan pasca-break yang aktif.");

        Side chooser = ActiveSide;
        Side breaker = _returnSide;
        if (action == DecisionAction.AcceptTable)
        {
            ActiveSide = chooser;
            PushOutAvailable = false;
        }
        else
        {
            ActiveSide = breaker;
            PushOutAvailable = true;
        }

        Phase = TurnPhase.Ready;
        CurrentShotKind = ShotKind.Normal;
        BallInHand = false;
        FoulWarning = _fouls[(int)ActiveSide] == 2;
        return action == DecisionAction.AcceptTable
            ? $"{NameOf(chooser)} menerima meja (tanpa push out)."
            : $"Meja dikembalikan ke {NameOf(breaker)} (boleh push out).";
    }

    public string ResolvePushOutChoice(DecisionAction action)
    {
        if (Phase != TurnPhase.ChooseAfterPushOut)
            throw new InvalidOperationException("Tidak ada pilihan push out yang aktif.");

        Side chooser = ActiveSide;
        Side pusher = _returnSide;
        ActiveSide = action == DecisionAction.AcceptTable ? chooser : pusher;
        Phase = TurnPhase.Ready;
        CurrentShotKind = ShotKind.Normal;
        PushOutAvailable = false;
        BallInHand = false;
        FoulWarning = _fouls[(int)ActiveSide] == 2;
        return action == DecisionAction.AcceptTable
            ? $"{NameOf(chooser)} mengambil giliran."
            : $"Giliran dikembalikan ke {NameOf(pusher)}.";
    }

    private static FoulReason DetectFoul(
        TablePhysics.Shot shot, ShotKind kind, int objectPotted, int objectRails, bool anyOffTable)
    {
        if (shot.Scratch) return FoulReason.Scratch;
        if (anyOffTable) return FoulReason.OffTable;
        if (kind == ShotKind.PushOut) return FoulReason.None;
        if (shot.FirstContact != shot.Target) return FoulReason.WrongFirstContact;
        if (kind == ShotKind.Break)
            return objectPotted == 0 && objectRails < 4 ? FoulReason.BreakTooFewRails : FoulReason.None;
        return objectPotted == 0 && !shot.RailAfterContact ? FoulReason.NoRailAfterContact : FoulReason.None;
    }

    private RuleVerdict ApplyFoul(
        Side shooter, ShotKind kind, int target, int firstContact, FoulReason foul, bool spotNine)
    {
        Side other = Opponent(shooter);
        _fouls[(int)shooter]++;
        PushOutAvailable = false;
        CurrentShotKind = ShotKind.Normal;

        bool threeFouls = _fouls[(int)shooter] >= 3;
        string cause = FormatFoulCause(foul, target, firstContact);
        string spotNote = spotNine ? " Bola 9 dipasang lagi." : "";

        if (threeFouls)
        {
            Winner = other;
            ActiveSide = other;
            Phase = TurnPhase.Finished;
            BallInHand = false;
            FoulWarning = false;
            string summary = $"{cause} Tiga foul beruntun! {NameOf(other)} menang.{spotNote}";
            LastVerdict = new RuleVerdict(
                shooter, kind, target, firstContact, true, foul, false, spotNine,
                false, false, false, false, false, true, other, other, TurnPhase.Finished, false, summary);
            return LastVerdict;
        }

        ActiveSide = other;
        Phase = TurnPhase.Ready;
        BallInHand = true;
        FoulWarning = _fouls[(int)other] == 2;
        string warningNote = FoulWarning ? $" Peringatan: {NameOf(other)} punya 2 foul!" : "";
        string message = $"{cause}{spotNote} Bola bebas untuk {NameOf(other)}.{warningNote}";
        LastVerdict = new RuleVerdict(
            shooter, kind, target, firstContact, true, foul, false, spotNine,
            true, false, false, false, false, false, null, other, TurnPhase.Ready, FoulWarning, message);
        return LastVerdict;
    }

    private RuleVerdict ResolveLegalBreak(
        Side shooter, Side other, TablePhysics.Shot shot, int objectPotted, bool ninePotted)
    {
        var qualified = new HashSet<int>();
        foreach (int id in shot.Potted) if (id > 0) qualified.Add(id);
        foreach (int id in shot.CrossedHeadString) if (id > 0) qualified.Add(id);

        if (qualified.Count < 3)
        {
            bool spotNine = ninePotted;
            _returnSide = shooter;
            ActiveSide = other;
            Phase = TurnPhase.ChooseAfterIllegalBreak;
            CurrentShotKind = ShotKind.Normal;
            PushOutAvailable = false;
            BallInHand = false;
            FoulWarning = false;
            string spotNote = spotNine ? " Bola 9 dipasang lagi." : "";
            string summary = $"Break gagal syarat 3 bola ({qualified.Count}/3).{spotNote} {NameOf(other)} memilih meja.";
            LastVerdict = new RuleVerdict(
                shooter, ShotKind.Break, shot.Target, shot.FirstContact, false, FoulReason.None,
                true, spotNine, false, false, false, false, false, false, null, other,
                TurnPhase.ChooseAfterIllegalBreak, false, summary);
            return LastVerdict;
        }

        if (ninePotted)
        {
            Winner = shooter;
            ActiveSide = shooter;
            Phase = TurnPhase.Finished;
            CurrentShotKind = ShotKind.Normal;
            PushOutAvailable = false;
            BallInHand = false;
            FoulWarning = false;
            string summary = $"Break sah! Bola 9 masuk. {NameOf(shooter)} menang!";
            LastVerdict = new RuleVerdict(
                shooter, ShotKind.Break, shot.Target, shot.FirstContact, false, FoulReason.None,
                false, false, false, false, false, false, true, false, shooter, shooter,
                TurnPhase.Finished, false, summary);
            return LastVerdict;
        }

        bool continues = objectPotted > 0;
        Side next = continues ? shooter : other;
        ActiveSide = next;
        Phase = TurnPhase.Ready;
        CurrentShotKind = ShotKind.Normal;
        PushOutAvailable = true;
        BallInHand = false;
        FoulWarning = _fouls[(int)next] == 2;
        string turnSummary = continues
            ? $"Break sah. {NameOf(shooter)} lanjut (boleh push out)."
            : $"Break sah tanpa bola masuk. Giliran {NameOf(other)} (boleh push out).";
        LastVerdict = new RuleVerdict(
            shooter, ShotKind.Break, shot.Target, shot.FirstContact, false, FoulReason.None,
            false, false, false, continues, true, false, false, false, null, next,
            TurnPhase.Ready, FoulWarning, turnSummary);
        return LastVerdict;
    }

    private RuleVerdict ResolveLegalPushOut(Side shooter, Side other, TablePhysics.Shot shot, bool ninePotted)
    {
        bool spotNine = ninePotted;
        _returnSide = shooter;
        ActiveSide = other;
        Phase = TurnPhase.ChooseAfterPushOut;
        CurrentShotKind = ShotKind.Normal;
        PushOutAvailable = false;
        BallInHand = false;
        FoulWarning = false;
        string spotNote = spotNine ? " Bola 9 dipasang lagi." : "";
        string summary = $"Push out sah.{spotNote} {NameOf(other)} memilih ambil giliran atau kembalikan.";
        LastVerdict = new RuleVerdict(
            shooter, ShotKind.PushOut, shot.Target, shot.FirstContact, false, FoulReason.None,
            false, spotNine, false, false, false, false, false, false, null, other,
            TurnPhase.ChooseAfterPushOut, false, summary);
        return LastVerdict;
    }

    private RuleVerdict ResolveLegalNormal(
        Side shooter, Side other, TablePhysics.Shot shot, int objectPotted, bool ninePotted)
    {
        PushOutAvailable = false;
        CurrentShotKind = ShotKind.Normal;

        if (ninePotted)
        {
            bool combo = shot.Target != 9;
            Winner = shooter;
            ActiveSide = shooter;
            Phase = TurnPhase.Finished;
            BallInHand = false;
            FoulWarning = false;
            string summary = combo
                ? $"Kombinasi sah! {NameOf(shooter)} menang!"
                : $"Bola 9 masuk sah! {NameOf(shooter)} menang!";
            LastVerdict = new RuleVerdict(
                shooter, ShotKind.Normal, shot.Target, shot.FirstContact, false, FoulReason.None,
                false, false, false, false, false, combo, false, false, shooter, shooter,
                TurnPhase.Finished, false, summary);
            return LastVerdict;
        }

        if (objectPotted > 0)
        {
            ActiveSide = shooter;
            Phase = TurnPhase.Ready;
            BallInHand = false;
            FoulWarning = false;
            string summary = $"Bola masuk sah. {NameOf(shooter)} lanjut memukul.";
            LastVerdict = new RuleVerdict(
                shooter, ShotKind.Normal, shot.Target, shot.FirstContact, false, FoulReason.None,
                false, false, false, true, false, false, false, false, null, shooter,
                TurnPhase.Ready, false, summary);
            return LastVerdict;
        }

        ActiveSide = other;
        Phase = TurnPhase.Ready;
        BallInHand = false;
        FoulWarning = _fouls[(int)other] == 2;
        string warningNote = FoulWarning ? $" Peringatan: {NameOf(other)} punya 2 foul!" : "";
        string missSummary = $"Pukulan sah tanpa bola masuk. Giliran {NameOf(other)}.{warningNote}";
        LastVerdict = new RuleVerdict(
            shooter, ShotKind.Normal, shot.Target, shot.FirstContact, false, FoulReason.None,
            false, false, false, false, false, false, false, false, null, other,
            TurnPhase.Ready, FoulWarning, missSummary);
        return LastVerdict;
    }

    private static string FormatFoulCause(FoulReason foul, int target, int firstContact) => foul switch
    {
        FoulReason.Scratch => "Foul: Bola putih masuk.",
        FoulReason.OffTable => "Foul: Bola keluar meja.",
        FoulReason.Timeout => "Foul: Waktu pukulan habis.",
        FoulReason.WrongFirstContact => firstContact == 0
            ? $"Foul: Tidak menyentuh target {target}."
            : $"Foul: Kena {firstContact} dulu. Target {target}.",
        FoulReason.NoRailAfterContact => "Foul: Tidak ada bantalan setelah kontak.",
        FoulReason.BreakTooFewRails => "Foul: Break kering kurang dari 4 bola ke bantalan.",
        _ => "Foul."
    };
}
