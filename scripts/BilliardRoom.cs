using Godot;
using System;
using System.Collections.Generic;

namespace CueAndChaos;

// Encapsulates one playable indoor billiard room (P1, P2, or P3) with its own table, rules, AI, and props.
public sealed class BilliardRoom
{
    public RoomId Id { get; }
    public string Code { get; }
    public string Name { get; }
    public FloorSurface Surface { get; }
    public AiTier Tier { get; }
    public RulesFormat Format { get; }
    public float ClockLimit { get; }
    public float DispenserCooldown { get; }
    public bool AllowHeavySkill { get; }
    public bool AiUsesSkills { get; }
    public Node3D Root { get; }
    public Vector3 TableOrigin { get; }
    public Node3D PendantLamp { get; }
    public SpotLight3D TableSpot { get; }
    public TablePhysics Table { get; } = new();
    public NineBallRules Rules { get; } = new();
    public TurnClock Clock { get; } = new();
    public SabotageSystem Sabotage { get; } = new();
    public TableView Visuals { get; }
    public RivalAvatar Rival { get; }
    public SwitchInteractable LightSwitch { get; }
    public List<DispenserInteractable> Dispensers { get; } = new();
    public StaticBody3D TableBody { get; }
    public Area3D TableFocus { get; }

    public bool MatchStarted { get; set; }
    public bool PlayerWonRoom { get; set; }
    public string LastStatus { get; set; } = "";

    public BilliardRoom(
        RoomId id, string code, string name, FloorSurface surface, AiTier tier,
        RulesFormat format, float clockLimit, float dispenserCooldown,
        bool allowHeavySkill, bool aiUsesSkills,
        Node3D root, Node3D billiardSet, Node3D pendantLamp, SpotLight3D tableSpot,
        RivalAvatar rival, SwitchInteractable lightSwitch,
        StaticBody3D tableBody, Area3D tableFocus)
    {
        Id = id;
        Code = code;
        Name = name;
        Surface = surface;
        Tier = tier;
        Format = format;
        ClockLimit = clockLimit;
        DispenserCooldown = dispenserCooldown;
        AllowHeavySkill = allowHeavySkill;
        AiUsesSkills = aiUsesSkills;
        Root = root;
        TableOrigin = billiardSet.GlobalPosition;
        PendantLamp = pendantLamp;
        TableSpot = tableSpot;
        Visuals = new TableView(billiardSet);
        Rival = rival;
        LightSwitch = lightSwitch;
        TableBody = tableBody;
        TableFocus = tableFocus;

        Rules.SetSideNames("Kamu", "Rival");
        ResetDuel();
    }

    public void ResetDuel(int? seed = null)
    {
        MatchStarted = false;
        Sabotage.ResetAll(Table);
        Table.Reset(Format == RulesFormat.NineBall, seed);
        if (Format == RulesFormat.Tutorial)
        {
            Rules.StartTutorial(Side.Player);
            Clock.Configure(0f);
            LastStatus = "Kenai 1 dulu";
        }
        else
        {
            Rules.StartNineBall(Side.Player);
            Clock.Configure(ClockLimit);
            Clock.ResetTurn(false);
            LastStatus = $"{Name}: Break — kenai 1 dulu";
        }
        foreach (var d in Dispensers) d.ResetReady();
        Rival.ReturnToIdle();
        Visuals.Update(Table, false, Vector2.Right, 0f, false, Vector2.Zero);
    }

    public Vector3 WorldCentre(Vector2 tablePoint) => TableOrigin + TableView.Centre(tablePoint);

    public Vector2 WorldToTable(Vector3 worldPoint)
    {
        var local = worldPoint - TableOrigin;
        return new Vector2(local.X, local.Z);
    }
}
