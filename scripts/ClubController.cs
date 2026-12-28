using Godot;
using System;

namespace CueAndChaos;

public enum ScreenMode { MainMenu, Playing, TrophyShowcase, VictoryScreen }

// Full Cue & Chaos indoor tournament controller:
// Main Menu -> North Lobby -> Central Corridor -> P1/P2/P3 duels vs AI + [Q] sabotage -> PE Hall of Fame trophy.
public partial class ClubController : Node3D
{
    public enum TableState { Ready, Aim, Charging, Stroke, Rolling, Place, Finished }

    public ScreenMode Screen { get; private set; } = ScreenMode.MainMenu;
    public TournamentProgress Tournament { get; } = new();
    public ClubBuilding Building { get; private set; } = null!;
    public Walker Player { get; private set; } = null!;
    public BilliardRoom? ActiveRoom { get; private set; }
    public BilliardRoom? TableRoom { get; private set; }
    public TableState State { get; private set; } = TableState.Ready;
    public bool Roaming => TableRoom == null;
    public bool Paused { get; private set; }
    public bool Top => !Roaming && _overhead.Current;
    public bool Aiming => !Roaming && State is TableState.Aim or TableState.Charging or TableState.Stroke;
    public Camera3D Camera => Screen is ScreenMode.MainMenu or ScreenMode.TrophyShowcase or ScreenMode.VictoryScreen
        ? _showcaseCam : Roaming ? Player.Eyes : Top ? _overhead : _perspective;

    public Vector2 Direction { get; private set; } = Vector2.Right;
    public float Power { get; private set; }
    public Vector2 Placement { get; private set; }
    public string Feedback { get; private set; } = "";
    public string FocusPrompt { get; private set; } = "";
    public bool CanFocusInteract { get; private set; }
    public float ShowcaseElapsed { get; private set; }
    public const float ShowcaseDuration = 5.0f;
    public const float ChargeDuration = 1.15f;
    private const float StrokeDuration = .105f;

    internal AimSettings Sensitivity { get; set; } = null!;
    internal AimSettings LookSensitivity { get; set; } = null!;

    public bool AwaitingPlayerChoice => TableRoom != null &&
        TableRoom.Rules.ActiveSide == Side.Player &&
        TableRoom.Rules.Phase is TurnPhase.ChooseAfterIllegalBreak or TurnPhase.ChooseAfterPushOut;
    public bool CanDeclarePushOut => TableRoom != null && !Paused && State == TableState.Ready &&
        TableRoom.Rules.ActiveSide == Side.Player && TableRoom.Rules.Phase == TurnPhase.Ready &&
        TableRoom.Rules.PushOutAvailable;

    private Camera3D _perspective = null!;
    private Camera3D _overhead = null!;
    private Camera3D _showcaseCam = null!;
    private ClubHud _hud = null!;
    private TableSound? _sound;

    private InteractKind? _focusKind;
    private object? _focusTarget;
    private Transform3D? _approach;
    private bool _wasTop;
    private float _strokeTime;
    private float _blend;
    private double _accumulator;

    // Rival AI turn runner state.
    private enum AiStep { Idle, DelayChoice, Moving, Aiming }
    private AiStep _aiStep = AiStep.Idle;
    private float _aiTimer;
    private AiShotPlan _aiPlan;
    private readonly Random _rng = new();
    private float _feedbackTimer;

    public override void _Ready()
    {
        Sensitivity = new AimSettings();
        LookSensitivity = new AimSettings(section: "look");
        Player = GetNode<Walker>("Walker");
        _perspective = GetNode<Camera3D>("Perspective");
        _overhead = GetNode<Camera3D>("Overhead");
        _showcaseCam = GetNode<Camera3D>("Showcase");

        Building = new ClubBuilding(this);
        Building.SyncProgress(Tournament);

        _hud = new ClubHud { Name = "ClubHud", Club = this, MouseFilter = Control.MouseFilterEnum.Ignore };
        GetNode<CanvasLayer>("UiLayer").AddChild(_hud);
        _hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        if (DisplayServer.GetName() != "headless" && AudioServer.GetDriverName() != "Dummy")
        {
            _sound = new TableSound(this, enableAmbience: true);
            Player.Footstep += _sound.Step;
            foreach (var room in Building.DuelRooms.Values)
            {
                room.Table.Impact += _sound.Play;
                room.Clock.WarningTick += _sound.Tick;
            }
        }

        Player.Teleport(ClubBuilding.LobbySpawn, ClubBuilding.LobbyYaw, -0.04f);
        ShowMainMenu();
        GD.Print("CNC | Main siap | C# | ", Engine.GetVersionInfo()["string"]);
    }

    public override void _ExitTree()
    {
        Sensitivity?.Save();
        LookSensitivity?.Save();
        if (_sound != null)
        {
            Player.Footstep -= _sound.Step;
            foreach (var room in Building.DuelRooms.Values)
            {
                room.Table.Impact -= _sound.Play;
                room.Clock.WarningTick -= _sound.Tick;
            }
            _sound.Stop();
        }
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public void ShowMainMenu()
    {
        LeaveTable(silent: true);
        Paused = false;
        Screen = ScreenMode.MainMenu;
        _showcaseCam.GlobalTransform = new Transform3D(Basis.Identity, new Vector3(0f, 2.35f, -12.6f))
            .LookingAt(new Vector3(0f, 1.45f, -4.0f));
        _showcaseCam.Fov = 58f;
        _showcaseCam.MakeCurrent();
        SetCursor();
    }

    public void StartTournament()
    {
        _sound?.UiClick();
        Paused = false;
        Screen = ScreenMode.Playing;
        LeaveTable(silent: true);
        Player.Teleport(ClubBuilding.LobbySpawn, ClubBuilding.LobbyYaw, -0.04f);
        Player.Eyes.MakeCurrent();
        ActiveRoom = null;
        ShowMessage("Masuk P1 · Kafe Klasik (kanan lorong) untuk memulai turnamen.", 5f);
        SetCursor();
    }

    public void PlayAgainFromVictory()
    {
        _sound?.UiClick();
        Tournament.ResetAll();
        Building.ResetDoorsForNewGame(Tournament);
        _aiStep = AiStep.Idle;
        TableRoom = null;
        ActiveRoom = null;
        State = TableState.Ready;
        Paused = false;
        Screen = ScreenMode.Playing;
        Player.Teleport(ClubBuilding.LobbySpawn, ClubBuilding.LobbyYaw, -0.04f);
        Player.Eyes.MakeCurrent();
        ShowMessage("Turnamen baru dimulai! Progres 0/3 · Masuk ke P1.", 4.5f);
        SetCursor();
    }

    public void OpenSandboxPractice()
    {
        _sound?.UiClick();
        GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
    }

    public void RestartActiveLevel()
    {
        var room = TableRoom ?? ActiveRoom;
        if (room == null) return;
        _sound?.UiClick();
        if (Paused) _hud.EndAdjustment();
        Paused = false;
        _aiStep = AiStep.Idle;
        room.ResetDuel();
        if (TableRoom == room)
        {
            State = TableState.Ready;
            Power = _strokeTime = 0;
            Direction = Vector2.Right;
            if (Top) SetTop(false);
        }
        ShowMessage($"Duel {room.Name} diulang. Progres turnamen tetap {Tournament.Wins}/3.", 4f);
        SetCursor();
    }

    public void ResumeGame()
    {
        if (!Paused) return;
        _sound?.UiClick();
        _hud.EndAdjustment();
        Paused = false;
        SetCursor();
    }

    private void TogglePause()
    {
        if (Screen != ScreenMode.Playing) return;
        if (!Paused && State == TableState.Charging)
        {
            State = TableState.Aim;
            Power = 0;
        }
        if (Paused) _hud.EndAdjustment();
        Paused = !Paused;
        SetCursor();
    }

    private void ShowMessage(string text, float duration = 4.2f)
    {
        Feedback = text;
        _feedbackTimer = duration;
    }

    private void SetCursor()
    {
        bool capture = Screen == ScreenMode.Playing && !Paused &&
            (Roaming || (!AwaitingPlayerChoice && State != TableState.Finished && Aiming && !Top));
        Input.MouseMode = capture ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
    }

    private void SetTop(bool enabled)
    {
        if (TableRoom == null) return;
        if (enabled)
        {
            _overhead.GlobalPosition = TableRoom.TableOrigin + new Vector3(0, 3.4f, 0);
            _overhead.Rotation = new Vector3(-Mathf.Pi / 2, 0, 0);
            _overhead.MakeCurrent();
        }
        else
        {
            _perspective.MakeCurrent();
        }
        TableRoom.PendantLamp.Visible = !enabled;
        SetCursor();
    }

    public void LeaveTable(bool silent = false)
    {
        if (TableRoom != null)
        {
            if (State is TableState.Aim or TableState.Charging)
            {
                State = TableState.Ready;
                Power = 0;
            }
            TableRoom.PendantLamp.Visible = true;
            TableRoom = null;
        }
        _approach = null;
        _blend = 0f;
        if (!silent && Screen == ScreenMode.Playing)
        {
            Player.Eyes.MakeCurrent();
            SetCursor();
        }
    }

    public void EnterTable(BilliardRoom room, bool top, bool aim)
    {
        Player.Stop();
        TableRoom = room;
        ActiveRoom = room;
        room.MatchStarted = true;
        _approach = null;
        _blend = 0f;

        if (room.Rules.Phase == TurnPhase.Finished)
        {
            State = TableState.Finished;
            SetTop(false);
            return;
        }

        if (room.Table.Moving)
        {
            State = TableState.Rolling;
            SetTop(top);
            return;
        }

        if (room.Rules.ActiveSide == Side.Player && room.Rules.Phase == TurnPhase.Ready)
        {
            ActivateQueuedSabotage(room, Side.Player);
            if (room.Rules.BallInHand || !room.Table.White.InPlay)
            {
                State = TableState.Place;
                _wasTop = top;
                SetTop(true);
                Placement = OnCloth(room, GetViewport().GetMousePosition());
                return;
            }
            State = TableState.Ready;
            SetTop(top);
            if (aim)
            {
                if (Player.GlobalPosition.DistanceTo(room.TableOrigin) < 5.5f)
                    _approach = Player.Eyes.GlobalTransform;
                BeginAim(room);
            }
            return;
        }

        State = TableState.Ready;
        SetTop(top);
    }

    private void BeginAim(BilliardRoom room)
    {
        if (room.Rules.ActiveSide != Side.Player || room.Rules.Phase != TurnPhase.Ready) return;
        int target = room.Table.Target;
        var ball = room.Table.Balls.Find(b => b.Id == target && b.InPlay);
        if (ball == null || !room.Table.White.InPlay) return;
        Direction = (ball.Position - room.Table.White.Position).Normalized();
        Power = 0;
        State = TableState.Aim;
        SetCursor();
    }

    private Vector2 OnCloth(BilliardRoom room, Vector2 mouse)
    {
        Vector3 from = Camera.ProjectRayOrigin(mouse);
        Vector3 ray = Camera.ProjectRayNormal(mouse);
        float targetY = room.TableOrigin.Y + TablePhysics.CentreY;
        float t = Math.Abs(ray.Y) < 1e-4f ? 1f : (targetY - from.Y) / ray.Y;
        return room.WorldToTable(from + ray * t);
    }

    public void ResolvePlayerChoice(DecisionAction action)
    {
        if (!AwaitingPlayerChoice || TableRoom == null) return;
        _sound?.UiClick();
        string text = TableRoom.Rules.Phase == TurnPhase.ChooseAfterIllegalBreak
            ? TableRoom.Rules.ResolveIllegalBreakChoice(action)
            : TableRoom.Rules.ResolvePushOutChoice(action);
        ShowMessage(text);
        TableRoom.LastStatus = text;
        TableRoom.Clock.ResetTurn(true);
        State = TableState.Ready;
        if (TableRoom.Rules.ActiveSide == Side.Player)
            ActivateQueuedSabotage(TableRoom, Side.Player);
        else
            StartAiTurn(TableRoom);
        SetCursor();
    }

    public bool TryInteractFocused()
    {
        UpdateFocus();
        if (_focusKind == null || _focusTarget == null) return false;
        switch (_focusKind.Value)
        {
            case InteractKind.Door:
            {
                var door = (DoorInteractable)_focusTarget;
                if (!door.Unlocked)
                {
                    _sound?.Switch();
                    ShowMessage("Pintu terkunci! Menangi ruang sebelumnya terlebih dahulu.");
                    return true;
                }
                if (door.TryOpen())
                {
                    _sound?.Door();
                    ShowMessage($"Pintu {door.Title} dibuka.");
                }
                return true;
            }
            case InteractKind.Dispenser:
            {
                var disp = (DispenserInteractable)_focusTarget;
                var room = Building.DuelRooms[disp.Room];
                if (!disp.IsReady)
                {
                    ShowMessage($"Dispenser sedang isi ulang ({Mathf.CeilToInt(disp.RemainingCooldown)} dtk).");
                    return true;
                }
                if (!room.Sabotage.CanPickup(Side.Player))
                {
                    ShowMessage($"Slot penuh ({SabotageSystem.Label(room.Sabotage.Held(Side.Player))}). Tekan [Q] untuk memakai.");
                    return true;
                }
                var picked = room.Sabotage.PickupRandom(Side.Player, room.AllowHeavySkill, _rng);
                disp.Consume();
                _sound?.SkillPickup();
                ShowMessage($"Skill didapat: {SabotageSystem.Label(picked)} · Tekan [Q] untuk mengganggu lawan!");
                return true;
            }
            case InteractKind.LightSwitch:
            {
                var sw = (SwitchInteractable)_focusTarget;
                sw.Toggle();
                _sound?.Switch();
                ShowMessage(sw.IsDimmed ? "Lampu meja diredupkan." : "Lampu meja diterangkan.");
                return true;
            }
            case InteractKind.Table:
            {
                var room = (BilliardRoom)_focusTarget;
                if (room.Rules.Phase != TurnPhase.Finished && room.MatchStarted && room.Rules.ActiveSide == Side.Rival)
                {
                    ShowMessage("Menunggu giliran lawan selesai. Kamu bisa ambil skill [E] atau tekan [Q].");
                    return true;
                }
                EnterTable(room, top: false, aim: true);
                return true;
            }
            case InteractKind.TrophyPodium:
            {
                if (!Tournament.IsUnlocked(RoomId.PE))
                {
                    _sound?.Switch();
                    ShowMessage($"Menangi 3 ruang dulu ({Tournament.Wins}/3).");
                    return true;
                }
                if (Tournament.ClaimTrophy())
                    BeginTrophyShowcase();
                return true;
            }
        }
        return false;
    }

    public bool TryUseSabotage()
    {
        var room = TableRoom ?? ActiveRoom;
        if (room == null || room.Rules.Phase == TurnPhase.Finished) return false;
        if (room.Sabotage.TryQueue(Side.Player, out string notice))
        {
            _sound?.SkillActivate();
            ShowMessage(notice, 4.5f);
            return true;
        }
        ShowMessage(notice, 3.0f);
        return false;
    }

    private void BeginTrophyShowcase()
    {
        LeaveTable(silent: true);
        Paused = false;
        Screen = ScreenMode.TrophyShowcase;
        ShowcaseElapsed = 0f;
        _showcaseCam.Fov = 46f;
        _showcaseCam.MakeCurrent();
        _sound?.TrophyFanfare();
        Building.SyncProgress(Tournament);
        SetCursor();
    }

    public override void _Notification(int what)
    {
        if (what != NotificationApplicationFocusOut || !IsNodeReady()) return;
        if (Screen != ScreenMode.Playing) return;
        if (Paused) _hud.EndAdjustment();
        else if (Roaming || State == TableState.Charging) TogglePause();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is InputEventKey { Echo: true }) return;

        if (Screen == ScreenMode.MainMenu)
        {
            if (input.IsActionPressed("choice_accept")) { StartTournament(); GetViewport().SetInputAsHandled(); }
            else if (_hud.HandleMenuClick(input)) GetViewport().SetInputAsHandled();
            return;
        }

        if (Screen == ScreenMode.TrophyShowcase) return;

        if (Screen == ScreenMode.VictoryScreen)
        {
            if (input.IsActionPressed("choice_accept")) { PlayAgainFromVictory(); GetViewport().SetInputAsHandled(); }
            else if (_hud.HandleVictoryClick(input)) GetViewport().SetInputAsHandled();
            return;
        }

        if (input.IsActionPressed("pause"))
        {
            TogglePause();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (Paused)
        {
            if (_hud.HandlePauseInput(input)) GetViewport().SetInputAsHandled();
            return;
        }

        if (input.IsActionPressed("use_skill"))
        {
            if (TryUseSabotage()) GetViewport().SetInputAsHandled();
            return;
        }

        if (Roaming)
        {
            HandleWalkInput(input);
            return;
        }

        HandleTableInput(input);
    }

    private void HandleWalkInput(InputEvent input)
    {
        if (input is InputEventMouseMotion turn)
        {
            Player.Look(turn.ScreenRelative, LookSensitivity.Scale);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!input.IsPressed()) return;
        if (input.IsActionPressed("interact"))
        {
            if (TryInteractFocused()) GetViewport().SetInputAsHandled();
        }
        else if (input.IsActionPressed("toggle_view") && _focusKind == InteractKind.Table && _focusTarget is BilliardRoom room)
        {
            EnterTable(room, top: true, aim: false);
            GetViewport().SetInputAsHandled();
        }
    }

    private void HandleTableInput(InputEvent input)
    {
        var room = TableRoom!;
        if (input.IsActionPressed("leave_table"))
        {
            LeaveTable();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (State == TableState.Finished)
        {
            if (input.IsActionPressed("reset_rack")) { RestartActiveLevel(); GetViewport().SetInputAsHandled(); }
            else if (_hud.HandleResultClick(input)) GetViewport().SetInputAsHandled();
            return;
        }

        if (AwaitingPlayerChoice)
        {
            if (input.IsActionPressed("choice_accept")) { ResolvePlayerChoice(DecisionAction.AcceptTable); GetViewport().SetInputAsHandled(); }
            else if (input.IsActionPressed("choice_pass")) { ResolvePlayerChoice(DecisionAction.PassBack); GetViewport().SetInputAsHandled(); }
            else if (_hud.HandleChoiceClick(input)) GetViewport().SetInputAsHandled();
            return;
        }

        if (input.IsActionPressed("toggle_view") &&
            State is not (TableState.Place or TableState.Charging or TableState.Stroke))
        {
            SetTop(!Top);
            GetViewport().SetInputAsHandled();
            return;
        }

        if (CanDeclarePushOut && input.IsActionPressed("declare_push_out"))
        {
            if (room.Rules.DeclarePushOut())
            {
                _sound?.UiClick();
                ShowMessage("Push out diumumkan! Pukulan ini bebas syarat kontak & bantalan.");
            }
            GetViewport().SetInputAsHandled();
            return;
        }

        if (State == TableState.Place && room.Rules.ActiveSide == Side.Player)
        {
            if (input is InputEventMouse mouse) Placement = OnCloth(room, mouse.Position);
            if (input.IsActionPressed("shoot") && room.Table.PlaceWhite(Placement))
            {
                State = TableState.Ready;
                SetTop(_wasTop);
                room.Rules.ClearBallInHand();
                ActivateQueuedSabotage(room, Side.Player);
                ShowMessage("Bola putih dipasang · Tekan [E] untuk membidik.");
                GetViewport().SetInputAsHandled();
            }
            return;
        }

        if (input.IsActionPressed("interact") && State == TableState.Ready && room.Rules.ActiveSide == Side.Player)
        {
            BeginAim(room);
            GetViewport().SetInputAsHandled();
            return;
        }

        if ((input.IsActionPressed("interact") || input.IsActionPressed("cancel_aim")) &&
            State is TableState.Aim or TableState.Charging)
        {
            State = TableState.Ready;
            Power = 0;
            SetCursor();
            GetViewport().SetInputAsHandled();
            return;
        }

        if (State == TableState.Aim && input is InputEventMouseMotion motion)
        {
            if (Top)
            {
                var offset = OnCloth(room, motion.Position) - room.Table.White.Position;
                if (offset.Length() > TablePhysics.Radius) Direction = offset.Normalized();
            }
            else
            {
                float gain = motion.ShiftPressed ? .00045f : .0025f;
                Direction = Direction.Rotated(motion.ScreenRelative.X * gain * Sensitivity.Scale).Normalized();
            }
            GetViewport().SetInputAsHandled();
            return;
        }

        if (input.IsActionPressed("shoot") && State == TableState.Aim)
        {
            State = TableState.Charging;
            Power = 0;
            GetViewport().SetInputAsHandled();
            return;
        }

        if (input.IsActionReleased("shoot") && State == TableState.Charging)
        {
            State = TableState.Stroke;
            _strokeTime = 0;
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (Screen == ScreenMode.TrophyShowcase)
        {
            Building.StepProps(dt, trophyShowcase: true);
            ShowcaseElapsed += dt;
            float t = Mathf.Clamp(ShowcaseElapsed / ShowcaseDuration, 0f, 1f);
            float angle = -Mathf.Pi * 0.65f + t * Mathf.Tau * 0.65f;
            float radius = Mathf.Lerp(2.35f, 1.45f, Mathf.SmoothStep(0f, 1f, t));
            var focus = Building.Trophy.FocusWorld;
            var camPos = focus + new Vector3(Mathf.Cos(angle) * radius, 0.55f + 0.15f * Mathf.Sin(t * Mathf.Pi), Mathf.Sin(angle) * radius);
            _showcaseCam.GlobalTransform = new Transform3D(Basis.Identity, camPos).LookingAt(focus);
            if (ShowcaseElapsed >= ShowcaseDuration)
            {
                Screen = ScreenMode.VictoryScreen;
                SetCursor();
            }
            return;
        }

        if (Screen != ScreenMode.Playing || Paused) return;

        Building.StepProps(dt, trophyShowcase: false);
        if (_feedbackTimer > 0f)
        {
            _feedbackTimer = Math.Max(0f, _feedbackTimer - dt);
            if (_feedbackTimer <= 0f) Feedback = "";
        }

        if (Roaming)
        {
            if (_sound != null) _sound.Surface = Building.SurfaceAt(Player.GlobalPosition);
            Player.Walk(dt);
            ActiveRoom = Building.RoomAt(Player.GlobalPosition) ?? ActiveRoom;
            UpdateFocus();
        }

        var room = TableRoom ?? ActiveRoom;
        if (room != null) StepRoomMatch(room, dt);
    }

    private void UpdateFocus()
    {
        _focusKind = null;
        _focusTarget = null;
        FocusPrompt = "";
        CanFocusInteract = false;

        var hit = Player.FocusObject(out float dist);
        if (hit == null || !Building.TryLookup(hit, out var kind, out var target)) return;

        float maxRange = kind == InteractKind.Table ? 3.0f : 2.5f;
        if (dist > maxRange) return;

        _focusKind = kind;
        _focusTarget = target;
        CanFocusInteract = true;

        FocusPrompt = kind switch
        {
            InteractKind.Door => ((DoorInteractable)target).PromptText(),
            InteractKind.Dispenser => ((DispenserInteractable)target).PromptText(
                Building.DuelRooms[((DispenserInteractable)target).Room].Sabotage.CanPickup(Side.Player)),
            InteractKind.LightSwitch => ((SwitchInteractable)target).PromptText(),
            InteractKind.TrophyPodium => ((TrophyInteractable)target).PromptText(
                Tournament.IsUnlocked(RoomId.PE), Tournament.TrophyClaimed),
            InteractKind.Table => FormatTablePrompt((BilliardRoom)target),
            _ => ""
        };
    }

    private static string FormatTablePrompt(BilliardRoom room)
    {
        if (room.Rules.Phase == TurnPhase.Finished)
            return room.PlayerWonRoom ? "[E] Lihat meja selesai" : "[E] Lihat hasil & ulang level";
        if (room.MatchStarted && room.Rules.ActiveSide == Side.Rival) return "Menunggu lawan";
        if (room.Rules.BallInHand || !room.Table.White.InPlay) return "[E] Pasang bola putih";
        return "[E] Ambil posisi tembak";
    }

    private void ActivateQueuedSabotage(BilliardRoom room, Side shooter)
    {
        if (room.Sabotage.ActivateForTurn(shooter, room.Rules.CurrentShotKind, room.Table, out string notice))
        {
            _sound?.SkillActivate();
            if (!string.IsNullOrEmpty(notice)) ShowMessage(notice, 4f);
        }
        else if (!string.IsNullOrEmpty(notice))
        {
            ShowMessage(notice, 3.2f);
        }
    }

    private void StartAiTurn(BilliardRoom room)
    {
        if (room.Rules.Phase == TurnPhase.Finished || room.Rules.ActiveSide != Side.Rival) return;

        if (room.Rules.Phase is TurnPhase.ChooseAfterIllegalBreak or TurnPhase.ChooseAfterPushOut)
        {
            _aiStep = AiStep.DelayChoice;
            _aiTimer = 0.85f;
            return;
        }

        ActivateQueuedSabotage(room, Side.Rival);

        // P2 and P3 AI may grab an available dispenser orb and queue sabotage against Player!
        if (room.AiUsesSkills && room.Sabotage.QueuedOn(Side.Player) == SabotageSkill.None &&
            _rng.NextDouble() < BilliardAi.SkillUseChance(room.Tier))
        {
            var readyDisp = room.Dispensers.Find(d => d.IsReady);
            if (readyDisp != null)
            {
                if (room.Sabotage.CanPickup(Side.Rival))
                {
                    room.Sabotage.PickupRandom(Side.Rival, room.AllowHeavySkill, _rng);
                    readyDisp.Consume();
                }
                if (room.Sabotage.TryQueue(Side.Rival, out _))
                {
                    _sound?.SkillActivate();
                    ShowMessage("Rival menyiapkan sabotase untuk pukulanmu berikutnya!", 4f);
                }
            }
        }

        bool fogOnRival = room.Sabotage.IsFogVisibleFor(Side.Rival);
        _aiPlan = BilliardAi.PlanShot(room.Table, room.Rules, room.Tier, fogOnRival, _rng);
        if (_aiPlan.PlaceWhite.HasValue)
        {
            if (room.Table.White.InPlay) room.Table.LiftWhite();
            room.Table.PlaceWhite(_aiPlan.PlaceWhite.Value);
            room.Rules.ClearBallInHand();
        }
        room.Rival.MoveToShot(room.Table.White.Position, _aiPlan.Direction);
        _aiStep = AiStep.Moving;
        _aiTimer = 1.9f;
    }

    private void StepRoomMatch(BilliardRoom room, float dt)
    {
        room.Rival.Step(dt);
        room.Sabotage.AdvanceFog(dt);

        if (!room.MatchStarted) return;

        // Player aiming & charging on active table.
        if (TableRoom == room && room.Rules.ActiveSide == Side.Player)
        {
            if (State == TableState.Aim)
            {
                float axis = Input.GetAxis("move_left", "move_right");
                float fine = Input.IsKeyPressed(Key.Shift) ? .14f : 1f;
                if (axis != 0) Direction = Direction.Rotated(axis * fine * Sensitivity.Scale * dt).Normalized();
            }
            if (State == TableState.Charging) Power = Mathf.Min(1f, Power + dt / ChargeDuration);
            if (State == TableState.Stroke)
            {
                _strokeTime += dt;
                if (_strokeTime >= StrokeDuration)
                {
                    float breakBoost = room.Rules.CurrentShotKind == ShotKind.Break ? 1.22f : 1f;
                    if (!room.Table.Strike(Direction, Power, breakBoost))
                    {
                        State = TableState.Ready;
                        SetCursor();
                    }
                    else
                    {
                        State = TableState.Rolling;
                        SetCursor();
                    }
                }
            }
        }

        // Shot clock runs during player control (including ball-in-hand & roaming), pauses on stroke/rolling/choices/end.
        bool playerClockActive = room.Clock.Enabled &&
            room.Rules.Phase == TurnPhase.Ready &&
            room.Rules.ActiveSide == Side.Player &&
            !room.Table.Moving &&
            State is not (TableState.Stroke or TableState.Rolling or TableState.Finished);
        room.Clock.SetRunning(playerClockActive);
        if (playerClockActive && room.Clock.Advance(dt))
        {
            HandleTimeout(room);
            return;
        }

        // Rival AI turn progression (works seamlessly whether player is watching or roaming the room!).
        if (room.Rules.ActiveSide == Side.Rival && !room.Table.Moving && room.Rules.Phase != TurnPhase.Finished)
        {
            if (_aiStep == AiStep.Idle) StartAiTurn(room);
            else if (_aiStep == AiStep.DelayChoice)
            {
                _aiTimer -= dt;
                if (_aiTimer <= 0f)
                {
                    var decision = BilliardAi.DecideTableOption(room.Table, room.Tier);
                    string msg = room.Rules.Phase == TurnPhase.ChooseAfterIllegalBreak
                        ? room.Rules.ResolveIllegalBreakChoice(decision)
                        : room.Rules.ResolvePushOutChoice(decision);
                    ShowMessage(msg, 4f);
                    room.LastStatus = msg;
                    _aiStep = AiStep.Idle;
                    if (room.Rules.ActiveSide == Side.Player) OnTurnReturnedToPlayer(room);
                    else StartAiTurn(room);
                }
            }
            else if (_aiStep == AiStep.Moving)
            {
                _aiTimer -= dt;
                if (room.Rival.AtDestination || _aiTimer <= 0f)
                {
                    _aiStep = AiStep.Aiming;
                    _aiTimer = 0.60f;
                }
            }
            else if (_aiStep == AiStep.Aiming)
            {
                _aiTimer -= dt;
                if (_aiTimer <= 0f)
                {
                    _aiStep = AiStep.Idle;
                    float breakBoost = room.Rules.CurrentShotKind == ShotKind.Break ? 1.22f : 1f;
                    if (room.Table.Strike(_aiPlan.Direction, _aiPlan.Power, breakBoost))
                    {
                        if (TableRoom == room) State = TableState.Rolling;
                    }
                }
            }
        }

        // Fixed 480 Hz table simulation.
        if (room.Table.Moving)
        {
            _accumulator += dt;
            const double tick = 1.0 / TablePhysics.StepsPerSecond;
            while (_accumulator + 1e-9 >= tick && room.Table.Moving)
            {
                room.Table.Step();
                _accumulator -= tick;
            }
            if (!room.Table.Moving) EndShot(room);
        }
    }

    private void HandleTimeout(BilliardRoom room)
    {
        if (TableRoom == room && State is TableState.Aim or TableState.Charging)
        {
            State = TableState.Ready;
            Power = 0;
        }
        room.Sabotage.ClearActive(room.Table);
        var verdict = room.Rules.EvaluateTimeout();
        ApplyVerdict(room, verdict);
    }

    private void EndShot(BilliardRoom room)
    {
        _accumulator = 0;
        Power = 0;
        room.Sabotage.ClearActive(room.Table);
        var verdict = room.Rules.EvaluateShot(room.Table.Last);
        ApplyVerdict(room, verdict);
    }

    private void ApplyVerdict(BilliardRoom room, RuleVerdict verdict)
    {
        room.LastStatus = verdict.Summary;
        ShowMessage(verdict.Summary, 4.8f);
        if (verdict.SpotNine) room.Table.SpotNine();
        if (verdict.IsFoul) _sound?.Foul();

        if (verdict.Winner.HasValue)
        {
            room.Clock.SetRunning(false);
            room.Rival.ReturnToIdle();
            _aiStep = AiStep.Idle;
            if (verdict.Winner.Value == Side.Player)
            {
                Tournament.RecordWin(room.Id);
                Building.SyncProgress(Tournament);
                _sound?.Win();
                ShowMessage($"{verdict.Summary} Progres turnamen: {Tournament.Wins}/3!", 6f);
            }
            else
            {
                _sound?.Foul();
            }
            if (TableRoom == room) State = TableState.Finished;
            SetCursor();
            return;
        }

        if (verdict.NextPhase is TurnPhase.ChooseAfterIllegalBreak or TurnPhase.ChooseAfterPushOut)
        {
            room.Clock.SetRunning(false);
            if (verdict.NextSide == Side.Player)
            {
                if (TableRoom == room) State = TableState.Ready;
                else if (Building.RoomAt(Player.GlobalPosition) == room) EnterTable(room, false, false);
            }
            else
            {
                if (TableRoom == room) State = TableState.Ready;
                StartAiTurn(room);
            }
            SetCursor();
            return;
        }

        if (verdict.BallInHand) room.Table.LiftWhite();

        if (verdict.NextSide == Side.Player)
        {
            room.Rival.ReturnToIdle();
            OnTurnReturnedToPlayer(room);
        }
        else
        {
            if (TableRoom == room) State = TableState.Ready;
            StartAiTurn(room);
        }
        SetCursor();
    }

    private void OnTurnReturnedToPlayer(BilliardRoom room)
    {
        room.Clock.ResetTurn(true);
        ActivateQueuedSabotage(room, Side.Player);

        if (TableRoom == room)
        {
            if (room.Rules.BallInHand || !room.Table.White.InPlay)
            {
                bool wasPlace = State == TableState.Place;
                State = TableState.Place;
                if (!wasPlace) _wasTop = Top;
                SetTop(true);
                Placement = OnCloth(room, GetViewport().GetMousePosition());
            }
            else
            {
                State = TableState.Ready;
            }
            return;
        }

        // GDD p. 7: When player is far from the table inside the active room and their turn returns, bring camera to table.
        if (Building.RoomAt(Player.GlobalPosition) == room &&
            Player.GlobalPosition.DistanceTo(room.TableOrigin) > 2.4f)
        {
            EnterTable(room, top: room.Rules.BallInHand, aim: false);
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (Screen == ScreenMode.Playing && !Paused)
        {
            UpdateAllVisuals(dt);
        }
        _hud.QueueRedraw();
    }

    private void UpdateAllVisuals(float dt)
    {
        foreach (var room in Building.DuelRooms.Values)
        {
            bool showPlayerCue = TableRoom == room && Aiming && room.Rules.ActiveSide == Side.Player;
            bool showAiCue = room.Rules.ActiveSide == Side.Rival && _aiStep == AiStep.Aiming && !room.Table.Moving;
            bool placing = TableRoom == room && State == TableState.Place && room.Rules.ActiveSide == Side.Player;
            Vector2 cueDir = showAiCue ? _aiPlan.Direction : Direction;
            float pull = showAiCue ? _aiPlan.Power * 0.65f : Power;
            if (showPlayerCue && State == TableState.Stroke)
                pull = Mathf.Lerp(Power, -.05f, Mathf.Pow(_strokeTime / StrokeDuration, 2));
            room.Visuals.Update(room.Table, showPlayerCue || showAiCue, cueDir, pull, placing, Placement);
        }

        if (TableRoom == null) return;
        var active = TableRoom;
        float aspect = Math.Max(.65f, GetViewport().GetVisibleRect().Size.Aspect());
        _overhead.Size = Math.Max(1.985f, 3.10f / aspect);
        _blend = Mathf.MoveToward(_blend, Aiming ? 1f : 0f, dt / .35f);
        float weight = Mathf.SmoothStep(0, 1, _blend);

        var whiteWorld = active.WorldCentre(active.Table.White.Position);
        var ahead = new Vector3(Direction.X, 0, Direction.Y);
        float elevation = Mathf.Max(.636f, .86f * Mathf.Tan(active.Visuals.CueLift + .22f));
        Vector3 eye = whiteWorld - ahead * .86f + Vector3.Up * elevation;
        // Clamp aim camera inside the room's inner walls (11 x 9 m around TableOrigin) and raise if tight.
        Vector3 relEye = eye - active.TableOrigin;
        if (Mathf.Abs(relEye.X) > 4.9f || Mathf.Abs(relEye.Z) > 3.9f)
        {
            relEye.X = Mathf.Clamp(relEye.X, -4.9f, 4.9f);
            relEye.Z = Mathf.Clamp(relEye.Z, -3.9f, 3.9f);
            relEye.Y += 0.35f;
            eye = active.TableOrigin + relEye;
        }
        Vector3 normal = active.TableOrigin + new Vector3(.34f, 1.87f, 2.935f);
        Vector3 focus = active.TableOrigin + new Vector3(0, .94f, 0);
        var home = new Transform3D(Basis.Identity, normal).LookingAt(focus);
        float homeFov = Math.Max(48f, 69f / aspect);
        if (Aiming && _approach.HasValue)
        {
            home = _approach.Value;
            homeFov = Player.Eyes.Fov;
        }
        else _approach = null;
        var aimTransform = new Transform3D(Basis.Identity, eye).LookingAt(whiteWorld + ahead * .36f);
        _perspective.GlobalTransform = home.InterpolateWith(aimTransform, weight);
        active.PendantLamp.Visible = !Top && (_perspective.GlobalPosition.Y - active.TableOrigin.Y) < 2.22f;
        _perspective.Fov = Mathf.Lerp(homeFov, 50f, weight);
    }
}
