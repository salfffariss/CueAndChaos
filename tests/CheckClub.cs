using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using static CueAndChaos.Tests.TestInput;

namespace CueAndChaos.Tests;

// End-to-end integration test for the complete indoor club:
// Main Menu, Lobby -> P1/P2/P3/PE doors, 3 floor surfaces, 5 [E] interactions,
// [Q] sabotage, AI rival turn, Ulang Level progress preservation, Hall of Fame 5s showcase & Main Lagi reset.
public partial class CheckClub : Node
{
    private ClubController _club = null!;

    private async Task Frames(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private static void Expect(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    private async Task Run()
    {
        await Frames(3);
        Expect(_club.Screen == ScreenMode.MainMenu, "Mulai di Menu Utama");

        // 1. Start Tournament -> Lobby facing South, P1 unlocked, P2/P3/PE locked.
        _club.StartTournament();
        await Frames(2);
        Expect(_club.Screen == ScreenMode.Playing && _club.Roaming &&
               _club.Tournament.Wins == 0 &&
               _club.Building.Doors[RoomId.P1].Unlocked &&
               !_club.Building.Doors[RoomId.P2].Unlocked &&
               !_club.Building.Doors[RoomId.P3].Unlocked &&
               !_club.Building.Doors[RoomId.PE].Unlocked, "Status awal lobi & pintu");
        Expect(_club.Building.SurfaceAt(_club.Player.GlobalPosition) == FloorSurface.Tile, "Lantai lobi = ubin");

        // 2. Test locked door P2 -> cannot open, stays locked.
        _club.Player.Teleport(new Vector3(-1.3f, 0.001f, 10.5f), Mathf.Pi / 2, 0f);
        await Frames(2);
        _club.TryInteractFocused();
        Expect(!_club.Building.Doors[RoomId.P2].IsOpen, "Pintu P2 terkunci tidak boleh terbuka");

        // 3. Open P1 door with [E], step into P1 -> floor surface becomes Parquet!
        _club.Player.Teleport(new Vector3(-1.3f, 0.001f, -0.5f), Mathf.Pi / 2, 0f);
        await Frames(2);
        Expect(_club.FocusPrompt.Contains("P1"), $"Prompt P1 tidak muncul: {_club.FocusPrompt}");
        _club.TryInteractFocused();
        Expect(_club.Building.Doors[RoomId.P1].IsOpen, "P1 harus terbuka dengan [E]");
        await Frames(25);

        // Step inside P1 Kafe Klasik.
        var p1 = _club.Building.DuelRooms[RoomId.P1];
        _club.Player.Teleport(p1.TableOrigin + new Vector3(3.4f, 0.001f, -3.5f), 0f, -0.15f);
        await Frames(2);
        Expect(_club.Building.SurfaceAt(_club.Player.GlobalPosition) == FloorSurface.Parquet, "Lantai P1 = parket");

        // 4. Test Light Switch [E] twice -> energy & prompt toggle both ways!
        float energyBright = p1.TableSpot.LightEnergy;
        _club.Player.Teleport(p1.TableOrigin + new Vector3(3.4f, 0.001f, -3.4f), 0f, -0.18f);
        await Frames(2);
        Expect(_club.FocusPrompt.Contains("Redupkan"), $"Prompt saklar 1: {_club.FocusPrompt}");
        _club.TryInteractFocused();
        await Frames(2);
        float energyDim = p1.TableSpot.LightEnergy;
        Expect(p1.LightSwitch.IsDimmed && energyDim < energyBright && _club.FocusPrompt.Contains("Terangkan"),
            "Saklar pertama tidak meredupkan lampu");
        _club.TryInteractFocused();
        await Frames(2);
        Expect(!p1.LightSwitch.IsDimmed && Mathf.IsEqualApprox(p1.TableSpot.LightEnergy, energyBright),
            "Saklar kedua tidak menerangkan lampu kembali");

        // 5. Test Dispenser [E] + Slot Penuh + [Q] Sabotage queueing!
        _club.Player.Teleport(p1.TableOrigin + new Vector3(-3.0f, 0.001f, -3.25f), Mathf.Pi / 2, -0.35f);
        await Frames(2);
        Expect(_club.FocusPrompt.Contains("Ambil skill"), $"Prompt dispenser: {_club.FocusPrompt}");
        _club.TryInteractFocused();
        await Frames(1);
        Expect(p1.Sabotage.Held(Side.Player) is SabotageSkill.ChalkFog or SabotageSkill.SquareCue &&
               !p1.Dispensers[0].IsReady, "Dispenser P1 harus memberi Kapur Buram atau Bola Kotak");
        // Check second dispenser reports Slot penuh.
        _club.Player.Teleport(p1.TableOrigin + new Vector3(3.0f, 0.001f, 3.25f), -Mathf.Pi / 2, -0.35f);
        await Frames(2);
        Expect(_club.FocusPrompt == "Slot penuh", $"Prompt slot penuh: {_club.FocusPrompt}");
        // Queue with [Q]!
        Expect(_club.TryUseSabotage() && p1.Sabotage.QueuedOn(Side.Rival) != SabotageSkill.None &&
               p1.Sabotage.Held(Side.Player) == SabotageSkill.None, "Tombol Q harus mengantrekan sabotase ke lawan");

        // 6. Test Pause [Esc] & Resume -> freezes clock/physics and never fires a shot.
        _club.EnterTable(p1, false, false);
        await Frames(2);
        Tap(Key.Escape);
        Expect(_club.Paused, "Jeda aktif");
        _club.ResumeGame();
        Expect(!_club.Paused && p1.Table.Shots == 0, "Lanjutkan tanpa pukulan liar");

        // 7. Trigger a deliberate miss in P1 to verify Rival AI takes its turn with queued sabotage & restores cleanly!
        var p1White = p1.Table.White;
        var p1One = p1.Table.Balls.First(b => b.Id == 1);
        p1White.Position = new Vector2(-.55f, .15f);
        p1One.Position = new Vector2(-.10f, .15f);
        // Legal miss: hit ball 1 to rail without pocketing -> turn passes to Rival AI!
        Expect(p1.Table.Strike(Vector2.Right, .45f), "Pukulan menuju giliran AI");
        _club.LeaveTable(); // Walk freely while AI plays!
        for (int i = 0; i < 650 && (p1.Table.Moving || p1.Rules.ActiveSide == Side.Rival); i++)
            await Frames(1);
        Expect(p1.Table.Shots >= 2, "Rival AI harus mengeksekusi pukulan pada gilirannya");
        Expect(!p1.Table.SquareWhite && !p1.Table.HeavyWhite, "Efek sabotase harus pulih sesudah pukulan AI");

        // 8. Win P1 via legal combination 1 -> 9 -> unlocks P2, keeps P3 locked!
        p1.ResetDuel();
        _club.EnterTable(p1, true, false);
        var corner = TablePhysics.Pockets[2];
        var axis = new Vector2(1, -.45f).Normalized();
        var nine = p1.Table.Balls.First(b => b.Id == 9);
        var one = p1.Table.Balls.First(b => b.Id == 1);
        nine.Position = corner - axis * .17f;
        one.Position = nine.Position - axis * (TablePhysics.Diameter + .045f);
        p1.Table.White.Position = one.Position - axis * .26f;
        p1.Table.Strike(axis, .58f);
        for (int i = 0; i < 600 && p1.Table.Moving; i++) await Frames(1);
        Expect(p1.Rules.Winner == Side.Player && _club.Tournament.Wins == 1 &&
               _club.Building.Doors[RoomId.P2].Unlocked && !_club.Building.Doors[RoomId.P3].Unlocked,
            "Menang P1 harus membuka P2 dan menjaga P3 terkunci");

        // 9. Lose P2 & RestartActiveLevel -> progress MUST stay 1/3, P2 unlocked, P3 locked!
        var p2 = _club.Building.DuelRooms[RoomId.P2];
        _club.LeaveTable();
        _club.EnterTable(p2, false, false);
        Expect(Mathf.IsEqualApprox(p2.ClockLimit, 25f) && p2.AllowHeavySkill && p2.AiUsesSkills, "Konfigurasi P2");
        p2.Rules.EvaluateTimeout();
        p2.Rules.EvaluateShot(new TablePhysics.Shot { Target = 1, FirstContact = 1, RailAfterContact = true });
        p2.Rules.EvaluateTimeout();
        p2.Rules.EvaluateShot(new TablePhysics.Shot { Target = 1, FirstContact = 1, RailAfterContact = true });
        var thirdFoul = p2.Rules.EvaluateTimeout();
        Expect(thirdFoul.Winner == Side.Rival, "Simulasi kalah P2");
        _club.RestartActiveLevel();
        Expect(_club.Tournament.Wins == 1 && _club.Building.Doors[RoomId.P2].Unlocked &&
               !_club.Building.Doors[RoomId.P3].Unlocked && p2.Rules.Phase == TurnPhase.Ready,
            "Ulang Level P2 harus mempertahankan progres 1/3");

        // 10. Win P2 & P3 -> unlocks PE Hall of Fame (Carpet surface) & Trophy claim!
        var p3 = _club.Building.DuelRooms[RoomId.P3];
        Expect(Mathf.IsEqualApprox(p3.ClockLimit, 15f) && Mathf.IsEqualApprox(p3.DispenserCooldown, 10f),
            "Konfigurasi P3 VIP: 15 detik & dispenser 10 detik");
        Expect(_club.Building.SurfaceAt(p3.TableOrigin) == FloorSurface.Carpet, "Lantai P3 = karpet");
        _club.Tournament.RecordWin(RoomId.P2);
        _club.Tournament.RecordWin(RoomId.P3);
        _club.Building.SyncProgress(_club.Tournament);
        Expect(_club.Tournament.Wins == 3 && _club.Building.Doors[RoomId.PE].Unlocked, "3/3 membuka PE");

        // Walk to Hall of Fame & claim Trophy (A-05)!
        _club.LeaveTable();
        _club.Player.Teleport(new Vector3(6.3f, 0.001f, 10.5f), -Mathf.Pi / 2, -0.15f);
        await Frames(2);
        Expect(_club.Building.SurfaceAt(_club.Player.GlobalPosition) == FloorSurface.Carpet, "Lantai PE = karpet");
        Expect(_club.FocusPrompt.Contains("Klaim Piala"), $"Prompt piala: {_club.FocusPrompt}");
        _club.TryInteractFocused();
        Expect(_club.Screen == ScreenMode.TrophyShowcase && _club.Tournament.TrophyClaimed, "Sorotan piala 5 detik");

        // Advance showcase 5.1s -> transitions to VictoryScreen -> PlayAgain resets to 0/3 in Lobby!
        for (int i = 0; i < 310 && _club.Screen == ScreenMode.TrophyShowcase; i++) await Frames(1);
        Expect(_club.Screen == ScreenMode.VictoryScreen, "Layar akhir Juara Cue & Chaos");
        _club.PlayAgainFromVictory();
        Expect(_club.Screen == ScreenMode.Playing && _club.Tournament.Wins == 0 &&
               !_club.Tournament.TrophyClaimed && !_club.Building.Doors[RoomId.P2].Unlocked &&
               _club.Player.GlobalPosition.DistanceTo(ClubBuilding.LobbySpawn) < .05f,
            "Main Lagi harus mereset progres ke 0/3 di lobi");

        GD.Print("CNC | Klub Penuh OK | Menu, Lobi, P1-P3 & PE, 3 lantai, 5 interaksi, AI, sabotase, 5 dtk piala, Main Lagi");
    }

    public override async void _Ready()
    {
        _club = GetNode<ClubController>("ClubMain");
        try { await Run(); GetTree().Quit(0); }
        catch (Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(1); }
    }
}
