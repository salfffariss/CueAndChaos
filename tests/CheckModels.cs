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
            GetTree().Quit(0);
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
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
