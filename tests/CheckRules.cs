using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CueAndChaos.Tests;

public partial class CheckRules : Node
{
    private static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    private static TablePhysics.Shot MakeShot(
        int target,
        int firstContact,
        int[]? potted = null,
        int[]? rails = null,
        int[]? crossed = null,
        bool railAfter = false,
        int[]? offTable = null)
    {
        var shot = new TablePhysics.Shot
        {
            Target = target,
            FirstContact = firstContact,
            RailAfterContact = railAfter
        };
        if (potted != null) shot.Potted.AddRange(potted);
        if (rails != null) foreach (int id in rails) shot.RailContacts.Add(id);
        if (crossed != null) foreach (int id in crossed) shot.CrossedHeadString.Add(id);
        if (offTable != null) shot.OffTable.AddRange(offTable);
        return shot;
    }

    private static void CheckRefereeForSide(Side shooter)
    {
        Side other = NineBallRules.Opponent(shooter);
        var rules = new NineBallRules();

        // 1. Tutorial: hit 1 first, pot 9 legally while 2 and 3 remain -> immediate win.
        rules.StartTutorial(shooter);
        var v = rules.EvaluateShot(MakeShot(1, 1, potted: new[] { 9 }));
        Check(!v.IsFoul && v.WonByCombination && v.Winner == shooter && rules.Phase == TurnPhase.Finished,
            $"Kombinasi tutorial gagal untuk {shooter}");

        // 2. Scratch + 9 potted -> foul, spot 9, ball-in-hand, no win.
        rules.StartTutorial(shooter);
        v = rules.EvaluateShot(MakeShot(1, 1, potted: new[] { 9, 0 }));
        Check(v.IsFoul && v.Foul == FoulReason.Scratch && v.SpotNine && v.BallInHand &&
              v.Winner == null && rules.ActiveSide == other && rules.Phase == TurnPhase.Ready,
            $"Scratch + 9 gagal untuk {shooter}");

        // 3. Hit 9 first while 1 is still on table -> foul, spot 9, no win.
        rules.StartTutorial(shooter);
        v = rules.EvaluateShot(MakeShot(1, 9, potted: new[] { 9 }));
        Check(v.IsFoul && v.Foul == FoulReason.WrongFirstContact && v.SpotNine && v.BallInHand &&
              v.Winner == null && rules.ActiveSide == other,
            $"Kena 9 dulu gagal untuk {shooter}");

        // 4. Ball 9 leaves table -> foul, spot 9, ball-in-hand.
        rules.StartTutorial(shooter);
        v = rules.EvaluateShot(MakeShot(1, 1, offTable: new[] { 9 }));
        Check(v.IsFoul && v.Foul == FoulReason.OffTable && v.SpotNine && v.BallInHand &&
              v.Winner == null && rules.ActiveSide == other,
            $"Bola 9 keluar meja gagal untuk {shooter}");

        // 5. Hit target 2 first, only 5 potted legally -> continue turn.
        rules.StartTutorial(shooter);
        v = rules.EvaluateShot(MakeShot(2, 2, potted: new[] { 5 }));
        Check(!v.IsFoul && v.ContinueTurn && !v.BallInHand && rules.ActiveSide == shooter && v.Winner == null,
            $"Pukulan lanjut 2->5 gagal untuk {shooter}");

        // 6. Legal miss with rail after contact -> turn switches, no ball-in-hand.
        rules.StartTutorial(shooter);
        v = rules.EvaluateShot(MakeShot(1, 1, rails: new[] { 1 }, railAfter: true));
        Check(!v.IsFoul && !v.ContinueTurn && !v.BallInHand && rules.ActiveSide == other,
            $"Meleset sah dengan bantalan gagal untuk {shooter}");

        // 7. Rail touched only before contact, no ball potted or rail after contact -> foul.
        rules.StartTutorial(shooter);
        v = rules.EvaluateShot(MakeShot(1, 1, rails: new[] { 0 }, railAfter: false));
        Check(v.IsFoul && v.Foul == FoulReason.NoRailAfterContact && v.BallInHand && rules.ActiveSide == other,
            $"Bantalan hanya sebelum kontak gagal untuk {shooter}");

        // 8. Dry break with only 3 object balls touching rail (cue ball does not count!) -> foul.
        rules.StartNineBall(shooter);
        v = rules.EvaluateShot(MakeShot(1, 1, rails: new[] { 0, 2, 3, 4 }, railAfter: true));
        Check(v.IsFoul && v.Foul == FoulReason.BreakTooFewRails && v.BallInHand &&
              !v.PushOutAvailable && rules.ActiveSide == other,
            $"Break kering 3 objek gagal untuk {shooter}");

        // 9. Dry break with 4 object balls hitting rail and 3 crossing head string -> legal break + push out.
        rules.StartNineBall(shooter);
        v = rules.EvaluateShot(MakeShot(1, 1, rails: new[] { 2, 3, 4, 5 }, crossed: new[] { 2, 3, 4 }, railAfter: true));
        Check(!v.IsFoul && !v.IllegalThreePointBreak && !v.ContinueTurn && v.PushOutAvailable &&
              rules.ActiveSide == other && rules.PushOutAvailable,
            $"Break kering sah gagal untuk {shooter}");

        // 10a. Break without foul, only 9 potted + 1 ball crosses head string -> 3-point fail, spot 9, opponent accepts (no push out).
        rules.StartNineBall(shooter);
        v = rules.EvaluateShot(MakeShot(1, 1, potted: new[] { 9 }, crossed: new[] { 2, 9 }, railAfter: true));
        Check(!v.IsFoul && v.IllegalThreePointBreak && v.SpotNine && v.Winner == null &&
              rules.Phase == TurnPhase.ChooseAfterIllegalBreak && rules.ActiveSide == other,
            $"Break gagal 3 bola gagal untuk {shooter}");
        rules.ResolveIllegalBreakChoice(DecisionAction.AcceptTable);
        Check(rules.Phase == TurnPhase.Ready && rules.ActiveSide == other && !rules.PushOutAvailable,
            $"Terima meja pasca-break gagal untuk {shooter}");

        // 10b. Same illegal 3-point break, opponent passes back -> breaker gets push out option.
        rules.StartNineBall(shooter);
        v = rules.EvaluateShot(MakeShot(1, 1, potted: new[] { 9 }, crossed: new[] { 2 }, railAfter: true));
        Check(rules.Phase == TurnPhase.ChooseAfterIllegalBreak && rules.ActiveSide == other,
            $"Break gagal 3 bola cabang B gagal untuk {shooter}");
        rules.ResolveIllegalBreakChoice(DecisionAction.PassBack);
        Check(rules.Phase == TurnPhase.Ready && rules.ActiveSide == shooter && rules.PushOutAvailable,
            $"Kembalikan meja ke pemecah gagal untuk {shooter}");

        // 11. Legal break potting 9 + 2 other balls crossing head string -> immediate win!
        rules.StartNineBall(shooter);
        v = rules.EvaluateShot(MakeShot(1, 1, potted: new[] { 9 }, crossed: new[] { 2, 3 }, railAfter: true));
        Check(!v.IsFoul && v.WonByBreak && v.Winner == shooter && rules.Phase == TurnPhase.Finished,
            $"Menang lewat break 9 gagal untuk {shooter}");

        // 12. Legal push out potting 9 (and hitting nothing else / no rail) -> spot 9, opponent chooses turn.
        rules.StartNineBall(shooter);
        v = rules.EvaluateShot(MakeShot(1, 1, potted: new[] { 2 }, crossed: new[] { 3, 4 }, railAfter: true));
        Check(!v.IsFoul && v.ContinueTurn && rules.ActiveSide == shooter && rules.PushOutAvailable,
            $"Break sah lanjut gagal untuk {shooter}");
        Check(rules.DeclarePushOut() && rules.CurrentShotKind == ShotKind.PushOut && !rules.PushOutAvailable,
            $"Deklarasi push out gagal untuk {shooter}");
        v = rules.EvaluateShot(MakeShot(1, 9, potted: new[] { 9 }, railAfter: false));
        Check(!v.IsFoul && v.SpotNine && v.Winner == null &&
              rules.Phase == TurnPhase.ChooseAfterPushOut && rules.ActiveSide == other,
            $"Push out memasukkan 9 gagal untuk {shooter}");
        rules.ResolvePushOutChoice(DecisionAction.PassBack);
        Check(rules.Phase == TurnPhase.Ready && rules.ActiveSide == shooter && !rules.PushOutAvailable,
            $"Push out dikembalikan gagal untuk {shooter}");

        // 13. Push out with scratch -> foul, ball-in-hand, no push-out choice.
        rules.StartNineBall(shooter);
        rules.EvaluateShot(MakeShot(1, 1, potted: new[] { 2 }, crossed: new[] { 3, 4 }, railAfter: true));
        Check(rules.DeclarePushOut(), $"Deklarasi push out 2 gagal untuk {shooter}");
        v = rules.EvaluateShot(MakeShot(1, 0, potted: new[] { 0, 9 }));
        Check(v.IsFoul && v.Foul == FoulReason.Scratch && v.SpotNine && v.BallInHand &&
              rules.Phase == TurnPhase.Ready && rules.ActiveSide == other,
            $"Push out scratch gagal untuk {shooter}");

        // 14. Two consecutive fouls -> warning on return -> legal shot resets streak!
        rules.StartTutorial(shooter);
        rules.EvaluateShot(MakeShot(1, 0)); // shooter foul 1
        rules.EvaluateShot(MakeShot(1, 1, rails: new[] { 1 }, railAfter: true)); // other legal miss
        rules.EvaluateShot(MakeShot(1, 0)); // shooter foul 2
        Check(rules.ConsecutiveFouls(shooter) == 2 && !rules.FoulWarning, "Hitungan 2 foul");
        v = rules.EvaluateShot(MakeShot(1, 1, rails: new[] { 1 }, railAfter: true)); // other legal miss -> returns to shooter with warning!
        Check(rules.ActiveSide == shooter && rules.FoulWarning && v.IncomingFoulWarning,
            $"Peringatan 2 foul tidak muncul untuk {shooter}");
        v = rules.EvaluateShot(MakeShot(1, 1, rails: new[] { 1 }, railAfter: true)); // shooter legal shot resets!
        Check(!v.IsFoul && rules.ConsecutiveFouls(shooter) == 0,
            $"Pukulan sah tidak mereset rentetan foul untuk {shooter}");

        // 15. Three consecutive fouls after warning -> shooter loses rack immediately!
        rules.StartTutorial(shooter);
        rules.EvaluateTimeout(); // shooter foul 1
        rules.EvaluateShot(MakeShot(1, 1, rails: new[] { 1 }, railAfter: true)); // other legal
        rules.EvaluateShot(MakeShot(1, 0)); // shooter foul 2
        rules.EvaluateShot(MakeShot(1, 1, rails: new[] { 1 }, railAfter: true)); // other legal -> warning
        Check(rules.FoulWarning && rules.ActiveSide == shooter, "Peringatan sebelum foul ke-3");
        v = rules.EvaluateShot(MakeShot(1, 3, rails: new[] { 3 }, railAfter: true)); // shooter foul 3
        Check(v.IsFoul && v.LostByThreeFouls && v.Winner == other && rules.Phase == TurnPhase.Finished,
            $"Foul ke-3 tidak mengakhiri rack untuk {shooter}");

        // 16. Lag resolution and breaker choice.
        rules.StartNineBall(shooter, startWithLag: true);
        Check(rules.Phase == TurnPhase.Lag, "Fase lag");
        rules.ResolveLag(shooter);
        Check(rules.LagWinner == shooter, "Pemenang lag");
        rules.ChooseBreaker(other);
        Check(rules.Phase == TurnPhase.Ready && rules.ActiveSide == other && rules.CurrentShotKind == ShotKind.Break,
            "Pemilihan pemecah dari lag");
    }

    private static void CheckTableSpotting()
    {
        var table = new TablePhysics();
        table.Reset(false);
        var nine = table.Balls.First(b => b.Id == 9);
        nine.InPlay = false;
        Check(table.SpotNine(), "Spot 9 saat foot spot kosong");
        Check(nine.InPlay && nine.Position.IsEqualApprox(new Vector2(TablePhysics.FootSpot, 0)),
            "Posisi foot spot 9");

        // Block the exact foot spot with ball 2 -> 9 must spot cleanly behind foot spot along +X.
        var two = table.Balls.First(b => b.Id == 2);
        two.Position = new Vector2(TablePhysics.FootSpot, 0);
        nine.InPlay = false;
        Check(table.SpotNine(), "Spot 9 saat foot spot terisi");
        Check(nine.InPlay && nine.Position.X > TablePhysics.FootSpot &&
              Mathf.IsEqualApprox(nine.Position.Y, 0) &&
              nine.Position.DistanceTo(two.Position) >= TablePhysics.Diameter,
            $"Spot 9 tumpang tindih: {nine.Position}");

        // LiftWhite must hide cue ball and allow PlaceWhite without scratch.
        Check(table.White.InPlay, "Putih awal di meja");
        table.LiftWhite();
        Check(!table.White.InPlay, "LiftWhite");
        Check(table.PlaceWhite(new Vector2(-.60f, .10f)) && table.White.InPlay, "PlaceWhite setelah LiftWhite");
        table.LiftWhite();
        Check(!table.PlaceWhite(new Vector2(0, 0), behindHeadString: true), "Batas garis kepala");
        Check(table.PlaceWhite(new Vector2(-.70f, 0), behindHeadString: true), "Di belakang garis kepala");
    }

    private static void CheckTournamentAndClock()
    {
        var progress = new TournamentProgress();
        Check(progress.Wins == 0 && progress.IsUnlocked(RoomId.P1) && !progress.IsUnlocked(RoomId.P2), "Awal turnamen");
        Check(progress.RecordWin(RoomId.P1) && progress.Wins == 1, "Menang P1 pertama");
        Check(!progress.RecordWin(RoomId.P1) && progress.Wins == 1, "Menang P1 berulang tidak menggandakan progres");
        Check(progress.IsUnlocked(RoomId.P2) && !progress.IsUnlocked(RoomId.P3), "P2 terbuka, P3 masih terkunci");
        Check(progress.RecordWin(RoomId.P2) && progress.IsUnlocked(RoomId.P3) && !progress.IsUnlocked(RoomId.PE), "P3 terbuka");
        Check(progress.RecordWin(RoomId.P3) && progress.Wins == 3 && progress.IsUnlocked(RoomId.PE), "PE terbuka");
        Check(progress.ClaimTrophy() && !progress.ClaimTrophy(), "Klaim piala satu kali");
        progress.ResetAll();
        Check(progress.Wins == 0 && !progress.IsUnlocked(RoomId.P2) && !progress.TrophyClaimed, "Reset turnamen 0/3");

        var clock = new TurnClock();
        int ticks = 0;
        clock.WarningTick += _ => ticks++;
        clock.Configure(6f);
        clock.ResetTurn(true);
        Check(!clock.Advance(1.5f) && ticks == 1, "Detak peringatan 5 detik");
        clock.SetRunning(false);
        float pausedAt = clock.Remaining;
        Check(!clock.Advance(2f) && Mathf.IsEqualApprox(clock.Remaining, pausedAt), "Jam berhenti saat tidak aktif");
        clock.SetRunning(true);
        Check(clock.Advance(5f) && clock.Remaining == 0 && !clock.Running, "Jam habis tepat waktu");
    }

    public override void _Ready()
    {
        try
        {
            CheckRefereeForSide(Side.Player);
            CheckRefereeForSide(Side.Rival);
            CheckTableSpotting();
            CheckTournamentAndClock();
            GD.Print("CNC | Aturan 9-ball OK | 2 pihak, tutorial, break, 3-bola, push out, 3-foul, spot 9, progres");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }
    }
}
