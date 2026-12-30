using Godot;
using System;
using System.IO;
using System.Threading.Tasks;

namespace CueAndChaos.Tests;

// Captures rendered screenshots of the full indoor club (Menu, Lobby, P1, P2, P3, PE Hall of Fame) for visual inspection.
public partial class CheckClubViews : Node
{
    private async Task Capture(string folder, string name)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        for (int i = 0; i < 4; i++)
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var img = GetViewport().GetTexture().GetImage();
        if (img.IsEmpty() || img.SavePng(Path.Combine(folder, name)) != Error.Ok)
            throw new IOException($"Gagal menyimpan {name}");
        GD.Print("CNC | ClubView | ", img.GetSize(), " | ", name);
    }

    public override async void _Ready()
    {
        try
        {
            var club = GetNode<ClubController>("ClubMain");
            string folder = OS.GetEnvironment("CNC_CLUB_PREVIEW_DIR");
            if (string.IsNullOrWhiteSpace(folder))
                folder = ProjectSettings.GlobalizePath("user://club-preview");
            Directory.CreateDirectory(folder);

            await Capture(folder, "club-menu.png");

            club.StartTournament();
            await Capture(folder, "club-lobby.png");

            // Open all doors for visual walkthrough inspection of all 4 rooms.
            club.Tournament.RecordWin(RoomId.P1);
            club.Tournament.RecordWin(RoomId.P2);
            club.Tournament.RecordWin(RoomId.P3);
            club.Building.SyncProgress(club.Tournament);
            foreach (var d in club.Building.Doors.Values) d.TryOpen();
            for (int i = 0; i < 35; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

            // Corridor view showing all doors & indicators.
            club.Player.Teleport(new Vector3(0f, 0.001f, -5.2f), Mathf.Pi, -0.04f);
            await Capture(folder, "club-corridor.png");

            // P1 Kafe Klasik interior (table A-01, lamp A-03, dispenser A-04, rival E-13, switch).
            var p1 = club.Building.DuelRooms[RoomId.P1];
            club.Player.Teleport(p1.TableOrigin + new Vector3(3.4f, 0.001f, 2.2f), 0.72f, -0.14f);
            await Capture(folder, "club-p1.png");

            // P2 Aula Turnamen interior.
            var p2 = club.Building.DuelRooms[RoomId.P2];
            club.Player.Teleport(p2.TableOrigin + new Vector3(3.4f, 0.001f, 2.2f), 0.72f, -0.14f);
            await Capture(folder, "club-p2.png");

            // P3 VIP Final interior.
            var p3 = club.Building.DuelRooms[RoomId.P3];
            club.Player.Teleport(p3.TableOrigin + new Vector3(-3.4f, 0.001f, 2.2f), -0.72f, -0.14f);
            await Capture(folder, "club-p3.png");

            // PE Hall of Fame with Championship Trophy (A-05).
            club.Player.Teleport(new Vector3(4.6f, 0.001f, 10.5f), -Mathf.Pi / 2, -0.08f);
            await Capture(folder, "club-pe.png");

            // Kapur Buram fog overlay while aiming in P1 (normal shot) to confirm sharp HUD text over fog!
            club.Player.Teleport(p1.TableOrigin + new Vector3(0.4f, 0.001f, 2.2f), 0f, -0.25f);
            p1.Sabotage.Give(Side.Rival, SabotageSkill.ChalkFog);
            p1.Sabotage.TryQueue(Side.Rival, out _);
            club.EnterTable(p1, false, true);
            club._Process(0.45);
            await Capture(folder, "club-fog.png");

            // Aiming at 9-ball diamond rack in P2 with Square Cue Ball active -> verify crisp ivory cube & non-overlapping numbers!
            club.LeaveTable();
            p2.ResetDuel(42);
            p2.Table.SetSquareWhite(true);
            club.Player.Teleport(p2.TableOrigin + new Vector3(-2.0f, 0.001f, 0.0f), -Mathf.Pi / 2, -0.25f);
            club.EnterTable(p2, false, true);
            club._Process(0.45);
            await Capture(folder, "club-square-rack.png");

            GD.Print("CNC | Visual Klub OK");
            GetTree().Quit(0);
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }
    }
}
