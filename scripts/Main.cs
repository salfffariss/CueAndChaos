using Godot;
using System;

namespace CueAndChaos;

public partial class Main : Node3D
{
    public enum PlayState { Ready, Aim, Charging, Stroke, Rolling, Place, Cleared }

    public readonly TablePhysics Table = new();
    public readonly MatchSession Session = new();
    public PlayState State { get; private set; }
    internal AimSettings Sensitivity { get; set; } = null!;
    internal AimSettings LookSensitivity { get; set; } = null!;
    public bool Roaming { get; private set; }
    public bool CanInteract { get; private set; }
    public bool ShowStats { get; private set; }
    public bool AwaitingChoice => Session.IsDuel &&
        Session.Rules.Phase is TurnPhase.ChooseAfterIllegalBreak or TurnPhase.ChooseAfterPushOut;
    public bool CanDeclarePushOut => Session.IsDuel && !Roaming && !Paused &&
        State == PlayState.Ready && Session.Rules.Phase == TurnPhase.Ready && Session.Rules.PushOutAvailable;
    public bool CanMeasureOpening => Session.IsPractice && !Roaming && ShowStats && !Paused &&
        State == PlayState.Ready && Table.Shots == 0;
    public float OpeningPower => Table.FullRack ? 1f : .5f;
    public bool Paused { get; private set; }
    public bool Top => _overhead.Current;
    public bool Aiming => !Roaming && State is PlayState.Aim or PlayState.Charging or PlayState.Stroke;
    public Camera3D Camera => Roaming ? _walker.Eyes : Top ? _overhead : _perspective;
    public Vector2 Direction { get; private set; } = Vector2.Right;
    public float Power { get; private set; }
    public Vector2 Placement { get; private set; }
    public string Feedback { get; private set; } = "";

    private Walker _walker = null!;
    private Transform3D? _approach;
    private Camera3D _perspective = null!;
    private Camera3D _overhead = null!;
    private Node3D _pendants = null!;
    private TableView _visuals = null!;
    private TableHud _hud = null!;
    private TableSound? _sound;
    private bool _wasTop;
    private float _strokeTime;
    private float _blend;
    private double _accumulator;
    private const float StrokeDuration = .105f;
    public const float ChargeDuration = 1.15f;

    public override void _Ready()
    {
        Sensitivity = new AimSettings();
        LookSensitivity = new AimSettings(section: "look");
        _walker = GetNode<Walker>("Walker");
        _perspective = GetNode<Camera3D>("Perspective");
        _overhead = GetNode<Camera3D>("Overhead");
        _pendants = GetNode<Node3D>("TrainingRoom/Pendants");
        var room = GetNode<Node3D>("TrainingRoom");
        var set = room.GetNode<Node3D>("TableAnchor/BilliardSet");
        CafeStyle.Apply(room, set);
        _visuals = new TableView(set);
        _hud = new TableHud { Name = "TableHud", Game = this, MouseFilter = Control.MouseFilterEnum.Ignore };
        GetNode<CanvasLayer>("Preview").AddChild(_hud);
        _hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if (DisplayServer.GetName() != "headless" && AudioServer.GetDriverName() != "Dummy")
        {
            _sound = new TableSound(this);
            Table.Impact += _sound.Play;
            _walker.Footstep += _sound.Step;
            Session.Clock.WarningTick += _sound.Tick;
        }
        Reset(false);
        LeaveTable();
        UpdateView(0);
        GD.Print("CNC | Main siap | C# | ", Engine.GetVersionInfo()["string"]);
    }

    public override void _ExitTree()
    {
        Sensitivity?.Save();
        LookSensitivity?.Save();
        if (_sound != null)
        {
            Table.Impact -= _sound.Play;
            _walker.Footstep -= _sound.Step;
            Session.Clock.WarningTick -= _sound.Tick;
            _sound.Stop();
        }
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void Reset(bool full)
    {
        if (Paused) _hud.EndAdjustment();
        Paused = false;
        if (!Roaming && State == PlayState.Place) SetTop(_wasTop);
        Session.StartPractice();
        State = PlayState.Ready;
        Table.Reset(full);
        Power = _strokeTime = 0;
        Direction = Vector2.Right;
        Feedback = "";
        _accumulator = 0;
        SetCursor();
    }

    public void StartDuel(RulesFormat format, float clockSeconds = MatchSession.DefaultNineBallClock,
        Side starter = Side.Player, int? seed = null)
    {
        if (Paused) _hud.EndAdjustment();
        Paused = false;
        if (!Roaming && State == PlayState.Place) SetTop(_wasTop);
        ShowStats = false;
        Session.StartDuel(format, clockSeconds, starter);
        State = PlayState.Ready;
        Table.Reset(format == RulesFormat.NineBall, seed);
        Power = _strokeTime = 0;
        Direction = Vector2.Right;
        Feedback = format == RulesFormat.Tutorial
            ? "Kenai 1 dulu"
            : $"{Session.Rules.NameOf(starter)} memulai break";
        _accumulator = 0;
        SetCursor();
    }

    internal void ResolveChoice(DecisionAction action)
    {
        if (!AwaitingChoice) return;
        Feedback = Session.Rules.Phase == TurnPhase.ChooseAfterIllegalBreak
            ? Session.Rules.ResolveIllegalBreakChoice(action)
            : Session.Rules.ResolvePushOutChoice(action);
        State = PlayState.Ready;
        Session.Clock.ResetTurn(true);
        SetCursor();
    }

    private void SetTop(bool enabled)
    {
        (enabled ? _overhead : _perspective).MakeCurrent();
        _pendants.Visible = !enabled;
        SetCursor();
    }

    private void SetCursor()
    {
        Input.MouseMode = !Paused && (Roaming || !AwaitingChoice && Aiming && !Top)
            ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
    }

    private void Pause()
    {
        if (!Paused && State == PlayState.Charging)
        {
            State = PlayState.Aim;
            Power = 0;
        }
        if (Paused) _hud.EndAdjustment();
        Paused = !Paused;
        SetCursor();
    }

    public override void _Notification(int what)
    {
        if (what != NotificationApplicationFocusOut || !IsNodeReady()) return;
        if (Paused) _hud.EndAdjustment();
        else if (Roaming || State == PlayState.Charging) Pause();
    }

    private void LeaveTable()
    {
        if (State is PlayState.Aim or PlayState.Charging)
        {
            State = PlayState.Ready;
            Power = 0;
        }
        // The rack and any committed shot keep their own state as the player walks.
        Roaming = true;
        _approach = null;
        _blend = 0;
        _walker.Eyes.MakeCurrent();
        _pendants.Visible = true;
        CanInteract = _walker.AtTable();
        SetCursor();
    }

    private void EnterTable(bool top, bool aim)
    {
        _walker.Stop();
        Roaming = false;
        CanInteract = false;
        SetTop(top || State == PlayState.Place);
        if (State == PlayState.Place)
        {
            _wasTop = top;
            Placement = OnCloth(GetViewport().GetMousePosition());
        }
        else if (aim && State == PlayState.Ready && !AwaitingChoice)
        {
            _approach = _walker.Eyes.GlobalTransform;
            BeginAim();
        }
    }

    private void WalkInput(InputEvent input)
    {
        if (input is InputEventMouseMotion turn)
        {
            _walker.Look(turn.ScreenRelative, LookSensitivity.Scale);
            return;
        }
        if (!input.IsPressed() || !_walker.AtTable()) return;
        if (input.IsActionPressed("interact")) EnterTable(false, true);
        else if (input.IsActionPressed("toggle_view")) EnterTable(true, false);
        else if (input.IsActionPressed("rack_tutorial") || input.IsActionPressed("rack_full"))
        {
            Reset(input.IsActionPressed("rack_full"));
            EnterTable(false, false);
        }
        else if (input.IsActionPressed("duel_tutorial") || input.IsActionPressed("duel_full"))
        {
            bool full = input.IsActionPressed("duel_full");
            StartDuel(full ? RulesFormat.NineBall : RulesFormat.Tutorial,
                full ? MatchSession.DefaultNineBallClock : 0);
            EnterTable(false, false);
        }
    }

    private void BeginAim()
    {
        int target = Table.Target;
        var ball = Table.Balls.Find(b => b.Id == target && b.InPlay);
        if (ball == null) return;
        Direction = (ball.Position - Table.White.Position).Normalized();
        Power = 0;
        Feedback = "";
        State = PlayState.Aim;
        SetCursor();
    }

    private Vector2 OnCloth(Vector2 mouse)
    {
        Vector3 from = Camera.ProjectRayOrigin(mouse);
        Vector3 ray = Camera.ProjectRayNormal(mouse);
        var position = from + ray * ((TablePhysics.CentreY - from.Y) / ray.Y);
        return new Vector2(position.X, position.Z);
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is InputEventKey { Echo: true }) return;
        if (input.IsActionPressed("pause")) Pause();
        else if (input.IsActionPressed("reset_rack") && !Roaming)
        {
            if (Session.IsDuel) StartDuel(Session.Rules.Format, Session.Clock.Limit);
            else Reset(Table.FullRack);
        }
        else if (Session.IsPractice && !Roaming && input is InputEventKey { Keycode: Key.F3, Pressed: true })
            ShowStats = !ShowStats;
        else if (Paused)
        {
            if (input.IsActionPressed("quit_practice")) GetTree().Quit();
            else _hud.AdjustSensitivity(input);
        }
        else if (Roaming) WalkInput(input);
        else if (input.IsActionPressed("leave_table")) LeaveTable();
        else if (CanMeasureOpening && input is InputEventKey { Keycode: Key.F4, Pressed: true, AltPressed: false })
        {
            // A reproducible first shot. Use the normal stroke, impact and end-of-shot logic.
            Direction = Vector2.Right;
            Power = OpeningPower;
            State = PlayState.Stroke;
            _strokeTime = 0;
        }
        else if (input.IsActionPressed("rack_tutorial")) Reset(false);
        else if (input.IsActionPressed("rack_full")) Reset(true);
        else if (input.IsActionPressed("duel_tutorial")) StartDuel(RulesFormat.Tutorial, 0);
        else if (input.IsActionPressed("duel_full")) StartDuel(RulesFormat.NineBall, MatchSession.DefaultNineBallClock);
        else if (input.IsActionPressed("toggle_view") &&
                 State is not (PlayState.Place or PlayState.Charging or PlayState.Stroke))
            SetTop(!Top);
        else if (AwaitingChoice)
        {
            if (input.IsActionPressed("choice_accept")) ResolveChoice(DecisionAction.AcceptTable);
            else if (input.IsActionPressed("choice_pass")) ResolveChoice(DecisionAction.PassBack);
            else if (!_hud.TryHandleChoiceClick(input)) return;
        }
        else if (CanDeclarePushOut && input.IsActionPressed("declare_push_out"))
        {
            if (Session.Rules.DeclarePushOut())
                Feedback = $"Push out diumumkan oleh {Session.Rules.NameOf(Session.Rules.ActiveSide)}.";
        }
        else if (State == PlayState.Place)
        {
            if (input is InputEventMouse position) Placement = OnCloth(position.Position);
            if (input.IsActionPressed("shoot") && Table.PlaceWhite(Placement))
            {
                State = PlayState.Ready;
                SetTop(_wasTop);
                if (Session.IsDuel)
                {
                    Session.Rules.ClearBallInHand();
                    Feedback = $"Bola putih siap · Giliran {Session.Rules.NameOf(Session.Rules.ActiveSide)}";
                }
                else Feedback = "Bola putih siap";
            }
        }
        else if (input.IsActionPressed("interact") && State == PlayState.Ready) BeginAim();
        else if ((input.IsActionPressed("interact") || input.IsActionPressed("cancel_aim")) &&
                 State is PlayState.Aim or PlayState.Charging)
        {
            State = PlayState.Ready;
            Power = 0;
            SetCursor();
        }
        else if (State == PlayState.Aim && input is InputEventMouseMotion motion)
        {
            if (Top)
            {
                var offset = OnCloth(motion.Position) - Table.White.Position;
                if (offset.Length() > TablePhysics.Radius) Direction = offset.Normalized();
            }
            else
            {
                float gain = motion.ShiftPressed ? .00045f : .0025f;
                Direction = Direction.Rotated(motion.ScreenRelative.X * gain * Sensitivity.Scale).Normalized();
            }
        }
        else if (input.IsActionPressed("shoot") && State == PlayState.Aim)
        {
            State = PlayState.Charging;
            Power = 0;
        }
        else if (input.IsActionReleased("shoot") && State == PlayState.Charging)
        {
            State = PlayState.Stroke;
            _strokeTime = 0;
        }
        else return;
        GetViewport().SetInputAsHandled();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Paused) return;
        if (Roaming)
        {
            _walker.Walk((float)delta);
            CanInteract = _walker.AtTable();
        }
        if (Session.IsDuel)
        {
            bool clockTicking = Session.Clock.Enabled &&
                Session.Rules.Phase == TurnPhase.Ready &&
                State is PlayState.Ready or PlayState.Aim or PlayState.Charging or PlayState.Place;
            Session.Clock.SetRunning(clockTicking);
            if (clockTicking && Session.Clock.Advance((float)delta))
            {
                HandleTimeout();
                return;
            }
        }
        if (State == PlayState.Aim)
        {
            float axis = Input.GetAxis("move_left", "move_right");
            float fine = Input.IsKeyPressed(Key.Shift) ? .14f : 1;
            if (axis != 0) Direction = Direction.Rotated(axis * fine * Sensitivity.Scale * (float)delta).Normalized();
        }
        if (State == PlayState.Charging) Power = Mathf.Min(1, Power + (float)delta / ChargeDuration);
        if (State == PlayState.Stroke)
        {
            _strokeTime += (float)delta;
            if (_strokeTime < StrokeDuration) return;
            float breakBoost = Session.IsDuel && Session.Rules.CurrentShotKind == ShotKind.Break ? 1.22f : 1f;
            if (!Table.Strike(Direction, Power, breakBoost))
            {
                State = PlayState.Ready;
                SetCursor();
                return;
            }
            State = PlayState.Rolling;
            SetCursor();
        }
        if (State != PlayState.Rolling) return;
        _accumulator += delta;
        const double tick = 1.0 / TablePhysics.StepsPerSecond;
        while (_accumulator + 1e-9 >= tick && Table.Moving)
        {
            Table.Step();
            _accumulator -= tick;
        }
        if (!Table.Moving) EndShot();
    }

    private void HandleTimeout()
    {
        if (State is PlayState.Aim or PlayState.Charging)
        {
            State = PlayState.Ready;
            Power = 0;
        }
        var verdict = Session.Rules.EvaluateTimeout();
        ApplyVerdict(verdict);
    }

    private void ApplyVerdict(RuleVerdict verdict)
    {
        Feedback = verdict.Summary;
        if (verdict.SpotNine) Table.SpotNine();
        if (verdict.IsFoul) _sound?.Foul();
        if (verdict.Winner.HasValue)
        {
            State = PlayState.Cleared;
            Session.Clock.SetRunning(false);
            _sound?.Win();
        }
        else if (verdict.NextPhase is TurnPhase.ChooseAfterIllegalBreak or TurnPhase.ChooseAfterPushOut)
        {
            State = PlayState.Ready;
            Session.Clock.SetRunning(false);
        }
        else if (verdict.BallInHand)
        {
            bool wasPlacing = State == PlayState.Place;
            Table.LiftWhite();
            State = PlayState.Place;
            Session.Clock.ResetTurn(true);
            if (!Roaming)
            {
                if (!wasPlacing) _wasTop = Top;
                SetTop(true);
                Placement = OnCloth(GetViewport().GetMousePosition());
            }
        }
        else
        {
            State = PlayState.Ready;
            Session.Clock.ResetTurn(true);
        }
        SetCursor();
    }

    private void EndShot()
    {
        _accumulator = 0;
        Power = 0;
        if (Session.IsDuel)
        {
            ApplyVerdict(Session.Rules.EvaluateShot(Table.Last));
            return;
        }
        var shot = Table.Last;
        if (Table.Target == 0)
        {
            State = PlayState.Cleared;
            Feedback = "Meja bersih";
        }
        else if (shot.Scratch)
        {
            State = PlayState.Place;
            if (!Roaming)
            {
                _wasTop = Top;
                SetTop(true);
                Placement = OnCloth(GetViewport().GetMousePosition());
            }
            Feedback = "Putih masuk";
        }
        else
        {
            State = PlayState.Ready;
            Feedback = shot.FirstContact == 0 ? "Tanpa kontak" : $"Kontak pertama  {shot.FirstContact}";
            if (shot.Potted.Count != 0) Feedback += "     ·     Masuk  " + string.Join(", ", shot.Potted);
        }
    }

    public override void _Process(double delta)
    {
        if (!Paused) UpdateView((float)delta);
        _hud.QueueRedraw();
    }

    private void UpdateView(float dt)
    {
        float pull = Power;
        if (State == PlayState.Stroke) pull = Mathf.Lerp(Power, -.05f, Mathf.Pow(_strokeTime / StrokeDuration, 2));
        _visuals.Update(Table, Aiming, Direction, pull, !Roaming && State == PlayState.Place, Placement);
        if (Roaming) return;
        float aspect = Math.Max(.65f, GetViewport().GetVisibleRect().Size.Aspect());
        _overhead.Size = Math.Max(1.985f, 3.10f / aspect);
        _blend = Mathf.MoveToward(_blend, Aiming ? 1f : 0f, dt / .35f);
        float weight = Mathf.SmoothStep(0, 1, _blend);
        var white = TableView.Centre(Table.White.Position);
        var ahead = new Vector3(Direction.X, 0, Direction.Y);
        float elevation = Mathf.Max(.636f, .86f * Mathf.Tan(_visuals.CueLift + .22f));
        Vector3 eye = white - ahead * .86f + Vector3.Up * elevation;
        Vector3 normal = new Vector3(.34f, 1.87f, 2.935f);
        Vector3 focus = new Vector3(0, .94f, 0);
        var home = new Transform3D(Basis.Identity, normal).LookingAt(focus);
        float homeFov = Math.Max(48f, 69f / aspect);
        if (Aiming && _approach.HasValue)
        {
            home = _approach.Value;
            homeFov = _walker.Eyes.Fov;
        }
        else _approach = null;
        var aim = new Transform3D(Basis.Identity, eye).LookingAt(white + ahead * .36f);
        _perspective.Transform = home.InterpolateWith(aim, weight);
        _pendants.Visible = !Top && _perspective.Position.Y < 2.22f;
        _perspective.Fov = Mathf.Lerp(homeFov, 50f, weight);
    }
}
