using Godot;
using System;

namespace CueAndChaos.Tests;

/// <summary>Pemeriksaan impor model dengan koordinat lokal Godot dalam meter.</summary>
public partial class CheckModels : Node
{
    public override void _Ready()
    {
        try
        {
            var anchor = GetNode<Node3D>("TrainingRoom/TableAnchor");
            var set = anchor.GetNode<Node3D>("BilliardSet");
            if (anchor.GetNode<Node3D>("ScaleBlock").Visible ||
                !set.IsVisibleInTree() || !set.Transform.IsEqualApprox(Transform3D.Identity))
                throw new InvalidOperationException("Periksa posisi dan visibilitas BilliardSet.");

            Check(set.GetNode<Node3D>("Table"), new Vector3(-1.25f, 0, -0.70f),
                new Vector3(2.50f, 0.85f, 1.40f));
            Check(set.GetNode<Node3D>("Cue"), new Vector3(-1.47f, -0.016f, -0.016f),
                new Vector3(1.47f, 0.032f, 0.032f));
            GD.Print("CNC | Impor A-01 A-02 OK");

            CheckPacked("res://assets/models/lampu_gantung.glb", new Vector3(-0.96f, 0, -0.26f), new Vector3(1.92f, 0.90f, 0.52f));
            CheckPacked("res://assets/models/dispenser_skill.glb", new Vector3(-0.26f, 0, -0.26f), new Vector3(0.52f, 1.18f, 0.52f));
            CheckPacked("res://assets/models/piala_juara.glb", new Vector3(-0.23f, 0, -0.15f), new Vector3(0.46f, 0.68f, 0.30f));
            var rivalScene = GD.Load<PackedScene>("res://assets/models/characters/character-female-a.glb");
            if (rivalScene == null) throw new InvalidOperationException("Model rival E-13 gagal dimuat.");
            var rival = rivalScene.Instantiate<Node3D>();
            AddChild(rival);
            if (rival.FindChildren("*", "MeshInstance3D", true, false).Count == 0)
                throw new InvalidOperationException("Mesh rival E-13 kosong.");
            rival.QueueFree();
            GD.Print("CNC | Impor A-03 A-04 A-05 E-13 OK");
            GetTree().Quit(0);
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private void CheckPacked(string path, Vector3 origin, Vector3 size)
    {
        var packed = GD.Load<PackedScene>(path) ?? throw new InvalidOperationException($"Gagal memuat {path}");
        var inst = packed.Instantiate<Node3D>();
        AddChild(inst);
        try { Check(inst, origin, size); }
        finally { RemoveChild(inst); inst.QueueFree(); }
    }

    private static void Check(Node3D root, Vector3 origin, Vector3 size)
    {
        Aabb? bounds = null;
        var toLocal = root.GlobalTransform.AffineInverse();
        if (!root.Scale.IsEqualApprox(Vector3.One))
            throw new InvalidOperationException($"Skala {root.Name} harus 1.");
        foreach (var child in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            var node = (MeshInstance3D)child;
            if (node.Mesh == null || !node.IsVisibleInTree() || node.Mesh.GetSurfaceCount() == 0)
                throw new InvalidOperationException($"Mesh tidak terlihat atau kosong pada {node.Name}.");
            for (int i = 0; i < node.Mesh.GetSurfaceCount(); ++i)
                if (node.GetActiveMaterial(i) == null)
                    throw new InvalidOperationException($"Material kosong pada {node.Name}.");
            var part = (toLocal * node.GlobalTransform) * node.GetAabb();
            bounds = bounds.HasValue ? bounds.Value.Merge(part) : part;
        }
        if (!bounds.HasValue || bounds.Value.Position.DistanceTo(origin) > 0.001f ||
            bounds.Value.Size.DistanceTo(size) > 0.001f)
            throw new InvalidOperationException($"Dimensi atau pivot {root.Name} berubah saat impor. AABB {bounds}");
        GD.Print(root.Name, " | AABB ", bounds.Value);
    }
}
