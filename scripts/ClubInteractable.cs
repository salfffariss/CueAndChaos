using Godot;
using System;

namespace CueAndChaos;

public enum InteractKind { Table, Door, Dispenser, LightSwitch, TrophyPodium }

public sealed class DoorInteractable
{
    public RoomId Room { get; }
    public string Title { get; }
    public StaticBody3D HitBody { get; }
    public bool Unlocked { get; private set; }
    public bool IsOpen { get; private set; }

    private readonly Node3D _leaf;
    private readonly CollisionShape3D _blocker;
    private readonly Node3D _padlock;
    private readonly StandardMaterial3D _lampPaint;
    private readonly Label3D _statusLabel;
    private readonly Vector3 _closedPos;
    private readonly Vector3 _openPos;
    private float _openAmount;

    public DoorInteractable(
        RoomId room, string title, StaticBody3D hitBody, Node3D leaf, CollisionShape3D blocker,
        Node3D padlock, StandardMaterial3D lampPaint, Label3D statusLabel, Vector3 closedPos, Vector3 openPos)
    {
        Room = room;
        Title = title;
        HitBody = hitBody;
        _leaf = leaf;
        _blocker = blocker;
        _padlock = padlock;
        _lampPaint = lampPaint;
        _statusLabel = statusLabel;
        _closedPos = closedPos;
        _openPos = openPos;
    }

    public void SetUnlocked(bool unlocked, bool gold = false)
    {
        Unlocked = unlocked;
        _padlock.Visible = !unlocked;
        if (!unlocked)
        {
            IsOpen = false;
            _openAmount = 0f;
            _leaf.Position = _closedPos;
            _blocker.Disabled = false;
            _lampPaint.AlbedoColor = new Color("d63b3b");
            _lampPaint.Emission = new Color("ff4747");
            _lampPaint.EmissionEnergyMultiplier = 1.6f;
            _statusLabel.Text = "TERKUNCI";
            _statusLabel.Modulate = new Color("ff9e9e");
        }
        else if (gold)
        {
            _lampPaint.AlbedoColor = new Color("f4c542");
            _lampPaint.Emission = new Color("ffd866");
            _lampPaint.EmissionEnergyMultiplier = 2.4f;
            _statusLabel.Text = IsOpen ? "TERBUKA" : "MASUK [E]";
            _statusLabel.Modulate = new Color("ffe994");
        }
        else
        {
            _lampPaint.AlbedoColor = new Color("28c980");
            _lampPaint.Emission = new Color("3ef09e");
            _lampPaint.EmissionEnergyMultiplier = 2.0f;
            _statusLabel.Text = IsOpen ? "TERBUKA" : "MASUK [E]";
            _statusLabel.Modulate = new Color("a8ffd4");
        }
    }

    public bool TryOpen()
    {
        if (!Unlocked) return false;
        if (IsOpen) return false;
        IsOpen = true;
        _blocker.Disabled = true;
        _statusLabel.Text = "TERBUKA";
        return true;
    }

    public void CloseImmediate()
    {
        IsOpen = false;
        _openAmount = 0f;
        _leaf.Visible = true;
        _leaf.Position = _closedPos;
        _blocker.Disabled = false;
    }

    public void Step(float dt)
    {
        float target = IsOpen ? 1f : 0f;
        if (Mathf.IsEqualApprox(_openAmount, target))
        {
            _leaf.Visible = !IsOpen;
            return;
        }
        _leaf.Visible = true;
        _openAmount = Mathf.MoveToward(_openAmount, target, dt * 2.4f);
        _leaf.Position = _closedPos.Lerp(_openPos, Mathf.SmoothStep(0f, 1f, _openAmount));
    }

    public string PromptText()
    {
        if (!Unlocked) return "Terkunci, menangi ruang sebelumnya";
        return IsOpen ? $"{Title} terbuka" : $"[E] Masuk {Title}";
    }
}

public sealed class DispenserInteractable
{
    public RoomId Room { get; }
    public float CooldownDuration { get; }
    public float RemainingCooldown { get; private set; }
    public bool IsReady => RemainingCooldown <= 0f;
    public StaticBody3D HitBody { get; }

    private readonly MeshInstance3D? _orbMesh;
    private readonly StandardMaterial3D _orbPaint;
    private readonly OmniLight3D _orbLight;
    private readonly Label3D _timerLabel;
    private float _pulse;

    public DispenserInteractable(
        RoomId room, float cooldownDuration, StaticBody3D hitBody,
        MeshInstance3D? orbMesh, OmniLight3D orbLight, Label3D timerLabel)
    {
        Room = room;
        CooldownDuration = cooldownDuration;
        HitBody = hitBody;
        _orbMesh = orbMesh;
        _orbLight = orbLight;
        _timerLabel = timerLabel;
        _orbPaint = new StandardMaterial3D
        {
            AlbedoColor = new Color("4af0d8"),
            EmissionEnabled = true,
            Emission = new Color("4af0d8"),
            EmissionEnergyMultiplier = 2.4f,
            Roughness = 0.15f
        };
        if (_orbMesh != null) _orbMesh.MaterialOverride = _orbPaint;
        RefreshVisual();
    }

    public bool Consume()
    {
        if (!IsReady) return false;
        RemainingCooldown = CooldownDuration;
        RefreshVisual();
        return true;
    }

    public void ResetReady()
    {
        RemainingCooldown = 0f;
        RefreshVisual();
    }

    public void Step(float dt)
    {
        if (RemainingCooldown > 0f)
        {
            RemainingCooldown = Math.Max(0f, RemainingCooldown - dt);
            RefreshVisual();
            return;
        }
        _pulse += dt * 2.8f;
        _orbLight.LightEnergy = 1.05f + 0.25f * Mathf.Sin(_pulse);
    }

    private void RefreshVisual()
    {
        if (IsReady)
        {
            _orbPaint.AlbedoColor = new Color("4af0d8");
            _orbPaint.Emission = new Color("4af0d8");
            _orbPaint.EmissionEnergyMultiplier = 2.4f;
            _orbLight.Visible = true;
            _timerLabel.Text = "SKILL SIAP";
            _timerLabel.Modulate = new Color("8cfce9");
        }
        else
        {
            _orbPaint.AlbedoColor = new Color("294145");
            _orbPaint.Emission = new Color("15282b");
            _orbPaint.EmissionEnergyMultiplier = 0.2f;
            _orbLight.Visible = false;
            _timerLabel.Text = $"ISI ULANG {Mathf.CeilToInt(RemainingCooldown)} dtk";
            _timerLabel.Modulate = new Color("b8c9c4");
        }
    }

    public string PromptText(bool playerSlotEmpty)
    {
        if (!IsReady) return $"Dispenser isi ulang ({Mathf.CeilToInt(RemainingCooldown)} dtk)";
        return playerSlotEmpty ? "[E] Ambil skill" : "Slot penuh";
    }
}

public sealed class SwitchInteractable
{
    public RoomId Room { get; }
    public StaticBody3D HitBody { get; }
    public bool IsDimmed { get; private set; }

    private readonly SpotLight3D _tableSpot;
    private readonly OmniLight3D _roomKey;
    private readonly MeshInstance3D _toggleKnob;
    private readonly StandardMaterial3D _ledPaint;
    private readonly float _brightSpot;
    private readonly float _dimSpot;
    private readonly float _brightKey;
    private readonly float _dimKey;

    public SwitchInteractable(
        RoomId room, StaticBody3D hitBody, SpotLight3D tableSpot, OmniLight3D roomKey,
        MeshInstance3D toggleKnob, StandardMaterial3D ledPaint,
        float brightSpot, float dimSpot, float brightKey, float dimKey)
    {
        Room = room;
        HitBody = hitBody;
        _tableSpot = tableSpot;
        _roomKey = roomKey;
        _toggleKnob = toggleKnob;
        _ledPaint = ledPaint;
        _brightSpot = brightSpot;
        _dimSpot = dimSpot;
        _brightKey = brightKey;
        _dimKey = dimKey;
        Apply();
    }

    public void Toggle()
    {
        IsDimmed = !IsDimmed;
        Apply();
    }

    public void SetBright()
    {
        IsDimmed = false;
        Apply();
    }

    private void Apply()
    {
        _tableSpot.LightEnergy = IsDimmed ? _dimSpot : _brightSpot;
        _roomKey.LightEnergy = IsDimmed ? _dimKey : _brightKey;
        _toggleKnob.Rotation = new Vector3(IsDimmed ? -0.35f : 0.35f, 0, 0);
        _ledPaint.Emission = IsDimmed ? new Color("ff9d47") : new Color("5cffae");
        _ledPaint.AlbedoColor = _ledPaint.Emission;
    }

    public string PromptText() => IsDimmed ? "[E] Terangkan lampu" : "[E] Redupkan lampu";
}

public sealed class TrophyInteractable
{
    public StaticBody3D HitBody { get; }
    public Node3D TrophyNode { get; }
    public SpotLight3D SpotLight { get; }
    public Vector3 FocusWorld => TrophyNode.GlobalPosition + new Vector3(0, 0.36f, 0);

    public TrophyInteractable(StaticBody3D hitBody, Node3D trophyNode, SpotLight3D spotLight)
    {
        HitBody = hitBody;
        TrophyNode = trophyNode;
        SpotLight = spotLight;
    }

    public void Step(float dt, bool showcase)
    {
        TrophyNode.RotateY(dt * (showcase ? 1.15f : 0.35f));
        SpotLight.LightEnergy = showcase ? 4.4f : 2.8f;
    }

    public string PromptText(bool unlocked, bool claimed)
    {
        if (!unlocked) return "Menangi ketiga ruang untuk membuka piala";
        return claimed ? "Piala Juara telah diklaim" : "[E] Klaim Piala Juara";
    }
}
