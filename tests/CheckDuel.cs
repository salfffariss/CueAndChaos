using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using State = CueAndChaos.Main.PlayState;
using static CueAndChaos.Tests.TestInput;

namespace CueAndChaos.Tests;

public partial class CheckDuel : Node
{
    private Main _game = null!;
    private TablePhysics Table => _game.Table;
    private NineBallRules Rules => _game.Session.Rules;

    private async Task Frames(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private Vector2 Move(Vector2 tablePoint)
    {
        Vector2 point = GetViewport().GetFinalTransform() * _game.Camera.UnprojectPosition(TableView.Centre(tablePoint));
        Send(new InputEventMouseMotion { Position = point, GlobalPosition = point });
        return point;
    }

    private void Expect(bool valid, string reason)
    {
        if (!valid)
            throw new InvalidOperationException(
                $"{reason} | mode={_game.Session.Mode}, state={_game.State}, phase={Rules.Phase}, side={Rules.ActiveSide}, clock={_game.Session.Clock.Remaining:F2}");
    }

    private async Task Finish()
    {
        for (int i = 0; i < 900 && _game.State is State.Rolling or State.Stroke; i++) await Frames(1);
        Expect(!Table.Moving && _game.State != State.Stroke, "Pukulan duel belum selesai");
    }

    private async Task ShootAim(Vector2 targetPoint, int chargeFrames)
    {
        Tap(Key.E);
        await Frames(1);
        Expect(_game.State == State.Aim, "Masuk bidik duel");
        var cursor = Move(targetPoint);
        Click(true, cursor);
        await Frames(chargeFrames);
        Click(false, cursor);
        await Finish();
    }

    private async Task Run()
    {
        await Frames(3);
        Expect(_game.Roaming && _game.Session.IsPractice, "Awal praktik");

        // Enter table and start 2-party Tutorial Duel (Key 3).
        Tap(Key.Tab);
        Tap(Key.Key3);
        Expect(_game.Session.Mode == SessionMode.DuelTutorial && !_game.Session.Clock.Enabled &&
               Rules.ActiveSide == Side.Player && Table.Remaining == 4, "Mulai duel tutorial");

        // F3/F4 must stay disabled in duel mode.
        Tap(Key.F3);
        Tap(Key.F4);
        Expect(!_game.ShowStats && _game.State == State.Ready && Table.Shots == 0, "F3/F4 khusus latihan");

        // 1. Combination win: 1 -> 9 into top-right corner while 2 & 3 stay on table.
        var corner = TablePhysics.Pockets[2];
        var axis = new Vector2(1, -.45f).Normalized();
        var nine = Table.Balls.First(b => b.Id == 9);
        var one = Table.Balls.First(b => b.Id == 1);
        var two = Table.Balls.First(b => b.Id == 2);
        var three = Table.Balls.First(b => b.Id == 3);
        nine.Position = corner - axis * .17f;
        one.Position = nine.Position - axis * (TablePhysics.Diameter + .045f);
        Table.White.Position = one.Position - axis * .26f;
        two.Position = new Vector2(-.45f, .30f);
        three.Position = new Vector2(.10f, .32f);
        await ShootAim(one.Position, 34);
        Expect(Rules.Winner == Side.Player && _game.State == State.Cleared &&
               Rules.LastVerdict!.WonByCombination && two.InPlay && three.InPlay,
            "Menang kombinasi 1->9 saat 2 & 3 tersisa");

        // 2. Restart duel with R -> stays in DuelTutorial, clears rack state cleanly.
        Tap(Key.R);
        Expect(_game.Session.Mode == SessionMode.DuelTutorial && _game.State == State.Ready &&
               Rules.Phase == TurnPhase.Ready && Rules.ActiveSide == Side.Player && Table.Remaining == 4,
            "Ulang duel dengan R");

        // 3. Wrong first contact foul (hit 2 when target is 1) -> Rival gets ball-in-hand & white lifted.
        two = Table.Balls.First(b => b.Id == 2);
        await ShootAim(two.Position, 26);
        Expect(Rules.LastVerdict!.IsFoul && Rules.LastVerdict.Foul == FoulReason.WrongFirstContact &&
               Rules.ActiveSide == Side.Rival && Rules.ConsecutiveFouls(Side.Player) == 1 &&
               _game.State == State.Place && !Table.White.InPlay,
            "Foul kontak salah -> ball-in-hand Pihak 2");

        // Place white ball for Rival without triggering a shot.
        int shotsBeforePlace = Table.Shots;
        Click(true, Move(new Vector2(-.55f, .15f)));
        Click(false);
        Expect(_game.State == State.Ready && Table.White.InPlay && Table.Shots == shotsBeforePlace &&
               !Rules.BallInHand && Rules.ActiveSide == Side.Rival,
            "Pasang putih tanpa memukul");

        // 4. Scratch + 9 potted by Rival -> foul, 9 spotted back on table, turn back to Player with ball-in-hand.
        nine = Table.Balls.First(b => b.Id == 9);
        one = Table.Balls.First(b => b.Id == 1);
        one.Position = new Vector2(-.25f, -.30f);
        var pocket = TablePhysics.Pockets[5];
        var scratchAxis = new Vector2(1, .50f).Normalized();
        nine.Position = pocket - scratchAxis * .14f;
        Table.White.Position = nine.Position - scratchAxis * .18f;
        await ShootAim(nine.Position, 36);
        Expect(Rules.LastVerdict!.IsFoul && Rules.LastVerdict.SpotNine &&
               nine.InPlay && Rules.Winner == null && Rules.ActiveSide == Side.Player &&
               _game.State == State.Place && !Table.White.InPlay,
            "Foul + 9 masuk memasang ulang bola 9");

        // 5. Switch to 2-party 9-ball duel (Key 4) -> verify 25s shot clock, E/F continuity, Esc freeze, timeout!
        Tap(Key.Key4);
        Expect(_game.Session.Mode == SessionMode.DuelNineBall && Table.FullRack && Table.Remaining == 9 &&
               _game.Session.Clock.Enabled && Mathf.IsEqualApprox(_game.Session.Clock.Limit, 25f) &&
               Rules.CurrentShotKind == ShotKind.Break,
            "Mulai duel 9-ball dengan jam 25 detik");

        // Clock ticks during Ready/Aim, and exiting/re-entering aim (E) does NOT refill it.
        await Frames(30); // ~0.5s
        float afterWait = _game.Session.Clock.Remaining;
        Expect(afterWait < 24.7f && afterWait > 24.0f, "Jam berjalan saat giliran aktif");
        Tap(Key.E);
        await Frames(30);
        Tap(Key.E);
        float afterAimToggle = _game.Session.Clock.Remaining;
        Expect(afterAimToggle < afterWait - .35f, "Keluar-masuk E tidak mengisi ulang waktu");

        // Leaving table (F) and returning (E) keeps clock running without refilling.
        Tap(Key.F);
        Expect(_game.Roaming, "Keluar meja dengan F saat duel");
        await Frames(30);
        float afterRoam = _game.Session.Clock.Remaining;
        Expect(afterRoam < afterAimToggle - .35f, "Jam tetap berjalan saat F");
        Tap(Key.E);
        Expect(!_game.Roaming, "Kembali ke meja dengan E");
        Tap(Key.E); // back to Ready

        // Pause (Esc) freezes clock completely.
        Tap(Key.Escape);
        float atPause = _game.Session.Clock.Remaining;
        await Frames(30);
        Expect(_game.Paused && Mathf.IsEqualApprox(_game.Session.Clock.Remaining, atPause), "Jam berhenti saat jeda");
        Tap(Key.Escape);
        Expect(!_game.Paused, "Lanjut dari jeda");

        // Timeout while holding left click -> 1 foul, ball-in-hand, releasing click does NOT fire a late strike!
        _game.StartDuel(RulesFormat.NineBall, clockSeconds: .35f, starter: Side.Player, seed: 42);
        int shotsBeforeTimeout = Table.Shots;
        Tap(Key.E);
        Click(true);
        await Frames(10);
        Expect(_game.State == State.Charging && _game.Power > 0, "Sedang mengisi daya sebelum timeout");
        await Frames(20); // exceeds 0.35s
        Click(false); // late release AFTER timeout!
        await Frames(4);
        Expect(Rules.LastVerdict!.IsFoul && Rules.LastVerdict.Foul == FoulReason.Timeout &&
               Rules.ActiveSide == Side.Rival && _game.State == State.Place && _game.Power == 0 &&
               Table.Shots == shotsBeforeTimeout && !Table.Moving,
            "Timeout saat tahan klik: 1 foul, tidak ada impuls terlambat");

        // 6. Real break -> Push Out declaration (P) -> Choice panel (Enter / Backspace).
        _game.StartDuel(RulesFormat.NineBall, clockSeconds: 25f, starter: Side.Player, seed: 42);
        await ShootAim(Table.Balls[1].Position, 75);
        if (_game.AwaitingChoice)
        {
            Expect(Rules.Phase == TurnPhase.ChooseAfterIllegalBreak, "Pilihan pasca-break 3 bola");
            // Pass back to breaker so breaker gets push-out option!
            Tap(Key.Backspace);
            Expect(!_game.AwaitingChoice && Rules.ActiveSide == Side.Player && Rules.PushOutAvailable,
                "Kembalikan pasca-break memberi push out");
        }
        Expect(Rules.Phase == TurnPhase.Ready && Rules.PushOutAvailable && _game.CanDeclarePushOut,
            "Push out tersedia setelah break sah");
        Side pusher = Rules.ActiveSide;
        Side chooser = NineBallRules.Opponent(pusher);
        Tap(Key.P);
        Expect(Rules.CurrentShotKind == ShotKind.PushOut && !Rules.PushOutAvailable, "Umumkan Push out dengan P");
        // Gentle push out away from balls (no contact, no rail) -> must be LEGAL!
        await ShootAim(Table.White.Position + new Vector2(0, .18f), 8);
        Expect(_game.AwaitingChoice && Rules.Phase == TurnPhase.ChooseAfterPushOut && Rules.ActiveSide == chooser,
            "Push out sah menampilkan pilihan lawan");
        Tap(Key.Enter);
        Expect(!_game.AwaitingChoice && Rules.Phase == TurnPhase.Ready && Rules.ActiveSide == chooser,
            "Enter mengambil giliran setelah push out");

        // 7. Return to Practice (Key 1) -> F3 works again.
        Tap(Key.Key1);
        Expect(_game.Session.IsPractice && Table.Remaining == 4, "Kembali ke latihan");
        Tap(Key.F3);
        Expect(_game.ShowStats, "F3 aktif kembali di latihan");
        GD.Print("CNC | Duel 2 pihak OK | Giliran, kombinasi 9, foul & spot 9, ball-in-hand, jam, timeout, push out");
    }

    public override async void _Ready()
    {
        _game = GetNode<Main>("Main");
        try { await Run(); GetTree().Quit(); }
        catch (Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(1); }
    }
}
