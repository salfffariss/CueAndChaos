using Godot;
using System;

namespace CueAndChaos;

// Full HUD & menus for ClubController: Main Menu, FPS prompts, [Q] sabotage slot, Kapur Buram fog
// (drawn beneath sharp HUD text), turn/clock/foul banner, pause menu, duel result, and Victory screen.
public partial class ClubHud : Control
{
    public ClubController Club { get; set; } = null!;

    private static readonly Color Ink = new("0a2323");
    private static readonly Color Panel = new("082223f5");
    private static readonly Color Ivory = new("fff8e7");
    private static readonly Color Pale = new("bcdbd1");
    private static readonly Color Gold = new("ffcc72");
    private static readonly Color Mint = new("5ef2b6");
    private static readonly Color Alert = new("ff7357");
    private static readonly Color Line = new("54706a");

    private Font _font = null!;
    private Font _bold = null!;
    private bool _dragging;

    private float W => Size.X;
    private float H => Size.Y;
    private AimSettings ActiveSetting => Club.Roaming ? Club.LookSensitivity : Club.Sensitivity;

    public override void _Ready()
    {
        _font = ThemeDB.FallbackFont;
        _bold = new FontVariation { BaseFont = _font, VariationEmbolden = .58f };
    }

    private float Width(string text, int size, bool bold = false) =>
        (bold ? _bold : _font).GetStringSize(text, HorizontalAlignment.Left, -1, size).X;

    private void Text(string s, float x, float y, int size, Color color, bool bold = false, bool center = false)
    {
        Font font = bold ? _bold : _font;
        float baseline = y + (font.GetAscent(size) - font.GetDescent(size)) * .5f;
        float start = center ? x - Width(s, size, bold) * .5f : x;
        DrawString(font, new Vector2(Mathf.Round(start), Mathf.Round(baseline)), s,
            HorizontalAlignment.Left, -1, size, color);
    }

    private void Plate(float x, float y, float w, float h, Color color, float cut = 6)
    {
        Vector2[] shape = {
            new(x+cut,y), new(x+w-cut,y), new(x+w,y+cut), new(x+w,y+h-cut),
            new(x+w-cut,y+h), new(x+cut,y+h), new(x,y+h-cut), new(x,y+cut)
        };
        DrawColoredPolygon(shape, color);
    }

    private void Button(Rect2 rect, string label, bool primary)
    {
        Plate(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y,
            primary ? Gold : new Color("153d3b"), 7);
        Text(label, rect.GetCenter().X, rect.GetCenter().Y, 16, primary ? Ink : Ivory, true, true);
    }

    private void BallIcon(int id, Vector2 p, float radius)
    {
        DrawCircle(p, radius + 1, Ivory, true, -1, true);
        DrawCircle(p, radius, TableView.Pigments[id], true, -1, true);
        if (id == 9)
        {
            DrawArc(p, radius * .82f, .85f, 2.29f, 16, Ivory, radius * .35f, true);
            DrawArc(p, radius * .82f, 4f, 5.43f, 16, Ivory, radius * .35f, true);
        }
        DrawCircle(p, radius * .63f, Ivory, true, -1, true);
        Text(id.ToString(), p.X, p.Y, (int)(radius * 1.12f), Ink, true, true);
    }

    // ---------- Interactive Rectangles ----------
    private Rect2 MenuStartBtn => new(W / 2 - 170, H / 2 - 12, 340, 48);
    private Rect2 MenuPracticeBtn => new(W / 2 - 170, H / 2 + 50, 340, 44);
    private Rect2 MenuQuitBtn => new(W / 2 - 170, H / 2 + 108, 340, 42);

    private Rect2 SliderRect => new(W / 2 - 232, H / 2 - 26, 464, 32);
    private Rect2 PauseResumeBtn => new(W / 2 - 232, H / 2 + 78, 148, 42);
    private Rect2 PauseRestartBtn => new(W / 2 - 74, H / 2 + 78, 148, 42);
    private Rect2 PauseMenuBtn => new(W / 2 + 84, H / 2 + 78, 148, 42);

    private Rect2 AcceptBtn => new(W / 2 - 224, H / 2 + 24, 212, 46);
    private Rect2 PassBtn => new(W / 2 + 12, H / 2 + 24, 212, 46);

    private Rect2 ResultPrimaryBtn => new(W / 2 - 150, H / 2 + 34, 300, 46);
    private Rect2 VictoryReplayBtn => new(W / 2 - 155, H / 2 + 54, 310, 48);

    // ---------- Click & Input Handlers ----------
    internal bool HandleMenuClick(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click) return false;
        if (MenuStartBtn.HasPoint(click.Position)) { Club.StartTournament(); return true; }
        if (MenuPracticeBtn.HasPoint(click.Position)) { Club.OpenSandboxPractice(); return true; }
        if (MenuQuitBtn.HasPoint(click.Position)) { GetTree().Quit(); return true; }
        return false;
    }

    internal bool HandleVictoryClick(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click) return false;
        if (VictoryReplayBtn.HasPoint(click.Position)) { Club.PlayAgainFromVictory(); return true; }
        return false;
    }

    internal bool HandleChoiceClick(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click) return false;
        if (AcceptBtn.HasPoint(click.Position)) { Club.ResolvePlayerChoice(DecisionAction.AcceptTable); return true; }
        if (PassBtn.HasPoint(click.Position)) { Club.ResolvePlayerChoice(DecisionAction.PassBack); return true; }
        return false;
    }

    internal bool HandleResultClick(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click) return false;
        if (!ResultPrimaryBtn.HasPoint(click.Position)) return false;
        if (Club.TableRoom?.Rules.Winner == Side.Player) Club.LeaveTable();
        else Club.RestartActiveLevel();
        return true;
    }

    internal void EndAdjustment()
    {
        _dragging = false;
        ActiveSetting.Save();
    }

    internal bool HandlePauseInput(InputEvent input)
    {
        if (input.IsActionPressed("reset_rack")) { Club.RestartActiveLevel(); return true; }
        if (input.IsActionPressed("quit_practice")) { GetTree().Quit(); return true; }
        var setting = ActiveSetting;
        if (input.IsActionPressed("move_left")) { setting.Adjust(setting.Percent - AimSettings.Step); return true; }
        if (input.IsActionPressed("move_right")) { setting.Adjust(setting.Percent + AimSettings.Step); return true; }
        if (input is InputEventKey { Keycode: Key.Home, Pressed: true }) { setting.Adjust(AimSettings.Default); return true; }

        if (input is InputEventMouse mouse)
        {
            if (mouse is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
            {
                if (!click.Pressed) { EndAdjustment(); return true; }
                if (PauseResumeBtn.HasPoint(click.Position)) { Club.ResumeGame(); return true; }
                if (PauseRestartBtn.HasPoint(click.Position)) { Club.RestartActiveLevel(); return true; }
                if (PauseMenuBtn.HasPoint(click.Position)) { Club.ShowMainMenu(); return true; }
                _dragging = SliderRect.Grow(8).HasPoint(click.Position);
                if (!_dragging) return false;
            }
            if (!_dragging) return false;
            float ratio = (mouse.Position.X - SliderRect.Position.X) / SliderRect.Size.X;
            setting.Adjust(Mathf.Lerp(AimSettings.Min, AimSettings.Max, ratio));
            return true;
        }
        return false;
    }

    // ---------- Drawing ----------
    public override void _Draw()
    {
        if (Club.Screen == ScreenMode.MainMenu) { DrawMainMenu(); return; }
        if (Club.Screen == ScreenMode.TrophyShowcase) { DrawShowcaseBanner(); return; }
        if (Club.Screen == ScreenMode.VictoryScreen) { DrawVictoryScreen(); return; }

        var room = Club.TableRoom ?? Club.ActiveRoom;

        // 1. Table overlays & Kapur Buram fog (drawn UNDER HUD bars so numbers & instructions remain sharp!).
        if (Club.TableRoom != null)
        {
            if (Club.Aiming) DrawGuide(Club.TableRoom);
            DrawBallNumbers(Club.TableRoom);
            if (Club.TableRoom.Sabotage.IsFogVisibleFor(Side.Player))
                DrawChalkFog(Club.TableRoom.Sabotage.FogRemaining);
        }

        // 2. Crisp HUD Header, Turn Banner, Sabotage Slot, and Feedback.
        DrawHeader(room);
        if (room != null && room.MatchStarted) DrawTurnBanner(room);
        if (room != null) DrawSabotageSlot(room);

        if (Club.Paused)
        {
            DrawPausePanel();
            return;
        }

        if (Club.Roaming)
        {
            DrawWalkOverlay();
            if (Club.Feedback.Length > 0) DrawMessage(Club.Feedback);
            return;
        }

        if (Club.TableRoom != null)
        {
            if (Club.State == ClubController.TableState.Finished)
            {
                DrawResultPanel(Club.TableRoom);
                return;
            }
            if (Club.AwaitingPlayerChoice)
            {
                DrawChoicePanel(Club.TableRoom);
                return;
            }
            if (Club.Aiming)
            {
                DrawCharge();
                if (Club.State is ClubController.TableState.Charging or ClubController.TableState.Stroke)
                    Controls(("KLIK KIRI", "Lepas pukul"), ("KANAN", "Batal"), ("F", "Tinggalkan meja"));
                else
                    Controls((Club.Top ? "MOUSE" : "MOUSE ↔", "Arah"), ("KLIK KIRI", "Tahan & lepas"),
                        ("KANAN", "Batal"), ("TAB", Club.Top ? "Dari stik" : "Dari atas"), ("F", "Tinggalkan meja"));
            }
            else if (Club.State == ClubController.TableState.Place)
            {
                Controls(("MOUSE", "Geser putih"), ("KLIK KIRI", "Pasang saat hijau"), ("F", "Tinggalkan meja"));
            }
            else if (Club.CanDeclarePushOut)
            {
                Controls(("E", "Bidik"), ("P", "Push out"), ("Q", "Sabotase"), ("TAB", Club.Top ? "Perspektif" : "Dari atas"), ("F", "Tinggalkan meja"));
            }
            else
            {
                Controls(("E", "Bidik"), ("Q", "Sabotase"), ("TAB", Club.Top ? "Perspektif" : "Dari atas"), ("F", "Tinggalkan meja"), ("ESC", "Jeda"));
            }
        }

        if (Club.Feedback.Length > 0) DrawMessage(Club.Feedback);
    }

    private void DrawMainMenu()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("06191ab4"));
        float cx = W / 2, cy = H / 2;
        Plate(cx - 260, cy - 178, 520, 360, Panel, 14);
        DrawRect(new Rect2(cx - 230, cy - 150, 460, 3), Gold);
        Text("CUE & CHAOS", cx, cy - 110, 40, Ivory, true, true);
        Text("3D Indoor Billiard Sabotage  ·  Tim CNC", cx, cy - 64, 16, Gold, false, true);
        Text("Menangi 3 duel indoor melawan AI, lalu klaim Piala Juara di Hall of Fame.", cx, cy - 36, 13, Pale, false, true);
        Button(MenuStartBtn, "MULAI TURNAMEN (ENTER)", primary: true);
        Button(MenuPracticeBtn, "Latihan Bebas & Duel Uji (Kafe Klasik)", primary: false);
        Button(MenuQuitBtn, "Keluar", primary: false);
    }

    private void DrawShowcaseBanner()
    {
        Plate(W / 2 - 240, H - 96, 480, 62, Panel, 10);
        Text("PIALA JUARA CUE & CHAOS", W / 2, H - 74, 20, Gold, true, true);
        Text("Menyelesaikan seluruh tantangan indoor (3/3 ruang)...", W / 2, H - 48, 14, Ivory, false, true);
    }

    private void DrawVictoryScreen()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("051718c6"));
        float cx = W / 2, cy = H / 2;
        Plate(cx - 255, cy - 148, 510, 290, Panel, 14);
        Text("JUARA CUE & CHAOS", cx, cy - 94, 34, Gold, true, true);
        Text("3 / 3 RUANG DIMENANGI", cx, cy - 48, 20, Mint, true, true);
        Text("Kafe Klasik · Aula Turnamen · VIP Final · Hall of Fame", cx, cy - 14, 14, Ivory, false, true);
        Text("Tekan Main Lagi untuk kembali ke lobi dengan progres 0/3.", cx, cy + 16, 14, Pale, false, true);
        Button(VictoryReplayBtn, "MAIN LAGI (ENTER)", primary: true);
    }

    private void DrawChalkFog(float remaining)
    {
        float alpha = Mathf.Clamp(remaining / 1.2f, 0.25f, 0.72f);
        // Mist concentrated over the central playfield while leaving top & bottom HUD completely sharp!
        DrawRect(new Rect2(0, 82, W, H - 150), new Color(0.76f, 0.88f, 0.85f, alpha * 0.62f));
        float t = Time.GetTicksMsec() / 1000f;
        for (int i = 0; i < 6; i++)
        {
            float px = W * (0.18f + 0.14f * i) + Mathf.Sin(t * 0.7f + i) * 38f;
            float py = H * (0.36f + (i % 2) * 0.22f) + Mathf.Cos(t * 0.6f + i * 1.4f) * 24f;
            DrawCircle(new Vector2(px, py), 155f + (i % 3) * 35f, new Color(0.84f, 0.94f, 0.91f, alpha * 0.34f));
        }
        Plate(W / 2 - 150, 86, 300, 32, Panel, 5);
        Text($"KAPUR BURAM AKTIF  ·  {remaining:0.0} dtk", W / 2, 102, 14, Gold, true, true);
    }

    private void DrawHeader(BilliardRoom? room)
    {
        const float y = 18;
        Plate(22, y, 248, 57, Panel);
        DrawRect(new Rect2(22, y + 9, 3, 39), Gold);
        string loc = Club.TableRoom != null ? $"{Club.TableRoom.Code} · {Club.TableRoom.Name.ToUpperInvariant()}"
            : Club.Building.IsInHallOfFame(Club.Player.GlobalPosition) ? "PE · HALL OF FAME"
            : room != null && Club.Building.RoomAt(Club.Player.GlobalPosition) == room ? $"{room.Code} · {room.Name.ToUpperInvariant()}"
            : "LOBI & LORONG";
        Text(loc, 38, y + 18, 16, Ivory, true);
        Text($"Progres: {Club.Tournament.Wins}/3 ruang", 38, y + 39, 13, Mint, true);

        if (Club.TableRoom == null) return;
        var table = Club.TableRoom.Table;
        float w = 280;
        float x = W - w - 22;
        Plate(x, y, w, 57, Panel);
        Text("TARGET", x + 15, y + 28, 13, Pale, true);
        if (table.Target > 0) BallIcon(table.Target, new Vector2(x + 92, y + 28), 16);
        else Text("–", x + 92, y + 28, 18, Ivory, true, true);
        DrawLine(new(x + 124, y + 11), new(x + 124, y + 46), Line);
        Text("SISA", x + 162, y + 14, 11, Pale, true, true);
        Text(table.Remaining.ToString(), x + 162, y + 35, 19, Ivory, true, true);
        DrawLine(new(x + 200, y + 11), new(x + 200, y + 46), Line);
        Text("PUKULAN", x + 240, y + 14, 11, Pale, true, true);
        Text(table.Shots.ToString("00"), x + 240, y + 35, 19, Ivory, true, true);
    }

    private void DrawTurnBanner(BilliardRoom room)
    {
        var rules = room.Rules;
        var clock = room.Clock;
        const float y = 18;
        float w = clock.Enabled ? 390 : 306;
        float x = (W - w) * .5f - 8;
        Plate(x, y, w, 57, Panel);
        string turn = rules.Phase == TurnPhase.Finished
            ? (rules.Winner == Side.Player ? "KAMU MENANG!" : "RIVAL MENANG")
            : rules.ActiveSide == Side.Player ? "GILIRANMU" : "GILIRAN RIVAL (AI)";
        string sub = rules.Phase == TurnPhase.Finished ? $"Selesai di {room.Name}"
            : room.Sabotage.ActiveEffect != SabotageSkill.None && room.Sabotage.ActiveTarget == rules.ActiveSide
                ? $"EFEK: {SabotageSystem.Label(room.Sabotage.ActiveEffect).ToUpperInvariant()}"
            : rules.CurrentShotKind == ShotKind.PushOut ? "PUSH OUT AKTIF"
            : rules.FoulWarning ? "PERINGATAN: 2 FOUL!"
            : $"Sentuh bola {room.Table.Target} dulu · Foul {rules.ConsecutiveFouls(Side.Player)}/3";
        Color subColor = rules.FoulWarning ? Alert : room.Sabotage.ActiveEffect != SabotageSkill.None ? Gold : Pale;
        Text(turn, x + 16, y + 18, 15, rules.ActiveSide == Side.Player ? Mint : Gold, true);
        Text(sub, x + 16, y + 39, 13, subColor, rules.FoulWarning);
        if (!clock.Enabled) return;
        float cx = x + w - 80;
        DrawLine(new(cx, y + 11), new(cx, y + 46), Line);
        bool blink = clock.InWarning && (Time.GetTicksMsec() / 240 % 2 == 0);
        Text("WAKTU", cx + 40, y + 14, 11, Pale, true, true);
        Text($"{clock.WholeSeconds} dtk", cx + 40, y + 36, 18, clock.InWarning ? (blink ? Ivory : Alert) : Gold, true, true);
    }

    private void DrawSabotageSlot(BilliardRoom room)
    {
        var held = room.Sabotage.Held(Side.Player);
        var queued = room.Sabotage.QueuedOn(Side.Rival);
        if (held == SabotageSkill.None && queued == SabotageSkill.None) return;
        string text = held != SabotageSkill.None
            ? $"[Q] {SabotageSystem.Label(held)} siap"
            : $"Sabotase antre: {SabotageSystem.Label(queued)}";
        float w = Width(text, 14, true) + 32;
        Plate(22, 84, w, 34, Panel, 5);
        Text(text, 38, 101, 14, held != SabotageSkill.None ? Mint : Gold, true);
    }

    private void DrawWalkOverlay()
    {
        var centre = Size * .5f;
        DrawCircle(centre, 3.7f, Ink, true, -1, true);
        DrawCircle(centre, 2.35f, Club.CanFocusInteract ? Gold : Ivory, true, -1, true);
        if (Club.CanFocusInteract && Club.FocusPrompt.Length > 0)
        {
            DrawArc(centre, 8, 0, Mathf.Tau, 36, Gold, 1.4f, true);
            float pw = Width(Club.FocusPrompt, 16, true) + 38;
            Plate(W / 2 - pw / 2, H - 134, pw, 38, Panel, 6);
            Text(Club.FocusPrompt, W / 2, H - 115, 16, Gold, true, true);
        }
        Controls(("WASD", "Jalan"), ("MOUSE", "Lihat"), ("SHIFT", "Lari"), ("E", "Interaksi"), ("Q", "Sabotase"), ("ESC", "Jeda"));
    }

    private void DrawGuide(BilliardRoom room)
    {
        var table = room.Table;
        var (end, hit) = table.Trace(Club.Direction);
        var cue = table.White.Position;
        bool freeContact = room.Rules.CurrentShotKind == ShotKind.PushOut;
        Color guide = !freeContact && hit != null && hit.Id != table.Target ? new Color("ffa384") : Ivory;
        Vector2 Screen(Vector2 pt) => Club.Camera.UnprojectPosition(room.WorldCentre(pt));
        float BallR(Vector2 pt)
        {
            var world = room.WorldCentre(pt);
            return Club.Camera.UnprojectPosition(world + Club.Camera.GlobalBasis.X * TablePhysics.Radius)
                .DistanceTo(Club.Camera.UnprojectPosition(world));
        }
        var cueScreen = Screen(cue);
        float minDist = BallR(cue) + 2;
        float len = end.DistanceTo(cue);
        for (float d = .044f; d < len - TablePhysics.Radius; d += .032f)
        {
            var pos = cue + Club.Direction * d;
            var p = Screen(pos);
            if (p.DistanceTo(cueScreen) > minDist)
                DrawCircle(p, Mathf.Clamp(BallR(pos) * .12f, 1.45f, 3), guide, true, -1, true);
        }
        float r = BallR(end);
        var ghost = Screen(end);
        if (hit == null)
        {
            DrawArc(ghost, r, 0, Mathf.Tau, 48, guide, 1.65f, true);
            return;
        }
        var hitPos = Screen(hit.Position);
        float hitRadius = BallR(hit.Position);
        Vector2 previous = ghost + Vector2.Right * r;
        for (int i = 1; i <= 48; i++)
        {
            Vector2 next = ghost + Vector2.FromAngle(i * Mathf.Tau / 48) * r;
            if (next.DistanceTo(hitPos) >= hitRadius && previous.DistanceTo(hitPos) >= hitRadius)
                DrawLine(previous, next, guide, 1.65f, true);
            previous = next;
        }
        var dir = (hit.Position - end).Normalized();
        var tip = hit.Position + dir * .157f;
        if (Mathf.Abs(tip.X) < 1.11f && Mathf.Abs(tip.Y) < .56f)
        {
            var finish = Screen(tip);
            if (finish.DistanceTo(hitPos) > hitRadius + 3)
                DrawLine(hitPos + hitPos.DirectionTo(finish) * (hitRadius + 2), finish, Gold, 2, true);
        }
    }

    private void DrawBallNumbers(BilliardRoom room)
    {
        var table = room.Table;
        var cam = Club.Camera;
        Vector2 Screen(Vector2 pt) => cam.UnprojectPosition(room.WorldCentre(pt));
        float BallR(Vector2 pt)
        {
            var w = room.WorldCentre(pt);
            return cam.UnprojectPosition(w + cam.GlobalBasis.X * TablePhysics.Radius).DistanceTo(cam.UnprojectPosition(w));
        }
        foreach (var b in table.Balls)
        {
            if (!b.InPlay || b.Id == 0 || b.Velocity.Length() > .25f) continue;
            var world = room.WorldCentre(b.Position);
            if (cam.IsPositionBehind(world)) continue;
            var p = Screen(b.Position);
            float r = BallR(b.Position);
            if (r < 5 || p.X < 0 || p.X >= W || p.Y < 0 || p.Y >= H) continue;
            // Hide back-row numbers occluded by closer balls in low camera angles (matches TableHud).
            bool hidden = false;
            foreach (var near in table.Balls)
            {
                if (near == b || !near.InPlay) continue;
                var nearWorld = room.WorldCentre(near.Position);
                if (cam.IsPositionBehind(nearWorld)) continue;
                if (cam.GlobalPosition.DistanceSquaredTo(nearWorld) >= cam.GlobalPosition.DistanceSquaredTo(world)) continue;
                if (Screen(near.Position).DistanceTo(p) < BallR(near.Position) + r * .42f)
                { hidden = true; break; }
            }
            if (hidden) continue;
            int fontSize = Mathf.Clamp(Mathf.RoundToInt(r * 1.06f), 8, 22);
            DrawCircle(p, Math.Min(15f, Math.Max(r * .56f, fontSize * .58f)), Ivory, true, -1, true);
            Text(b.Id.ToString(), p.X, p.Y, fontSize, Ink, true, true);
        }
    }

    private void DrawCharge()
    {
        float x = W - 100, y = H / 2 - 125;
        Plate(x, y, 78, 250, Panel);
        Text("DAYA", x + 39, y + 21, 13, Pale, true, true);
        for (int i = 0; i < 22; i++)
        {
            bool filled = i < Club.Power * 22;
            DrawRect(new Rect2(x + 21, y + 201 - i * 7.8f, 36, 5.4f),
                filled ? Gold.Lerp(new Color("fc854a"), i / 24f) : new Color("30514e"));
        }
        Text($"{Club.Power * 100:0}%", x + 39, y + 227, 16, Ivory, true, true);
    }

    private void DrawChoicePanel(BilliardRoom room)
    {
        bool illegalBreak = room.Rules.Phase == TurnPhase.ChooseAfterIllegalBreak;
        float cx = W / 2, cy = H / 2;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("0416178c"));
        Plate(cx - 256, cy - 102, 512, 198, Panel, 12);
        Text(illegalBreak ? "Syarat 3 bola break gagal" : "Push out sah dilakukan", cx, cy - 64, 20, Gold, true, true);
        Text(illegalBreak
            ? "Terima meja tanpa push out, atau kembalikan ke pemecah (boleh push out)."
            : "Ambil giliran dari posisi ini, atau kembalikan giliran ke lawan.", cx, cy - 26, 14, Ivory, false, true);
        Button(AcceptBtn, illegalBreak ? "ENTER · Terima meja" : "ENTER · Ambil giliran", true);
        Button(PassBtn, "BACKSPACE · Kembalikan", false);
    }

    private void DrawResultPanel(BilliardRoom room)
    {
        bool won = room.Rules.Winner == Side.Player;
        float cx = W / 2, cy = H / 2;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("04161796"));
        Plate(cx - 245, cy - 115, 490, 224, Panel, 12);
        Text(won ? $"MENANG DI {room.Name.ToUpperInvariant()}!" : $"KALAH DI {room.Name.ToUpperInvariant()}",
            cx, cy - 72, 24, won ? Mint : Alert, true, true);
        Text(room.LastStatus, cx, cy - 30, 14, Ivory, false, true);
        Text(won ? $"Progres turnamen: {Club.Tournament.Wins}/3 · Pintu berikutnya telah terbuka!"
            : "Ulang Level hanya mereset duel aktif tanpa menghapus kemenangan sebelumnya.",
            cx, cy + 2, 13, Pale, false, true);
        Button(ResultPrimaryBtn, won ? "LANJUT JELAJAH (F)" : "ULANG LEVEL (R)", true);
    }

    private void DrawPausePanel()
    {
        float cx = W / 2, cy = H / 2;
        var slider = SliderRect;
        float left = slider.Position.X, right = slider.End.X, y = slider.GetCenter().Y;
        float Point(int n) => left + slider.Size.X * Mathf.InverseLerp(AimSettings.Min, AimSettings.Max, n);
        var setting = ActiveSetting;
        float handle = Point(setting.Percent);

        DrawRect(new Rect2(Vector2.Zero, Size), new Color("041617b4"));
        Plate(cx - 266, cy - 165, 532, 315, Panel, 12);
        Text("Permainan Dijeda", left, cy - 122, 26, Ivory, true);
        DrawLine(new(left, cy - 90), new(right, cy - 90), Line);
        Text(Club.Roaming ? "Sensitivitas kamera" : "Sensitivitas bidikan", left, cy - 64, 18, Ivory, true);
        string pct = $"{setting.Percent}%";
        Text(pct, right - Width(pct, 22, true), cy - 60, 22, Gold, true);
        DrawRect(new(left, y - 3, slider.Size.X, 6), Line);
        DrawRect(new(left, y - 3, handle - left, 6), Gold);
        DrawLine(new(Point(100), y - 8), new(Point(100), y + 8), Ivory, 2);
        DrawCircle(new(handle, y), _dragging ? 13 : 11, Gold, true, -1, true);
        DrawCircle(new(handle, y), 5, Ink, true, -1, true);
        Text("25%", left, y + 24, 13, Pale);
        Text("100%", Point(100), y + 24, 13, Pale, false, true);
        Text("200%", right - Width("200%", 13), y + 24, 13, Pale);
        Text("← → / geser slider  ·  Home = 100%  ·  Q = Keluar", cx, cy + 50, 14, Pale, false, true);

        Button(PauseResumeBtn, "Lanjutkan (Esc)", true);
        Button(PauseRestartBtn, "Ulang Level (R)", false);
        Button(PauseMenuBtn, "Menu Utama", false);
    }

    private void DrawMessage(string label)
    {
        int size = 15;
        while (size > 11 && Width(label, size, true) + 40 > W - 32) size--;
        float w = Width(label, size, true) + 40;
        float y = H - 86;
        Plate((W - w) / 2, y - 19, w, 38, Panel);
        Text(label, W / 2, y, size, Gold, true, true);
    }

    private void Controls(params (string key, string label)[] items)
    {
        float y = H - 35;
        float width = 12;
        foreach (var (key, label) in items)
            width += Width(key, 12, true) + Width(label, 14) + 38;
        float x = (W - width) * .5f;
        Plate(x, y - 20, width, 40, Panel);
        x += 14;
        foreach (var (key, label) in items)
        {
            float kw = Width(key, 12, true) + 14;
            Plate(x, y - 11, kw, 22, Gold, 3);
            Text(key, x + kw / 2, y, 12, Ink, true, true);
            Text(label, x + kw + 7, y, 14, Ivory);
            x += kw + Width(label, 14) + 24;
        }
    }
}
