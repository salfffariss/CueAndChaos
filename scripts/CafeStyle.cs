using Godot;

namespace CueAndChaos;

// Local, reusable furnishings built from primitives. They are separate from the Blender assets.
public static class CafeStyle
{
    private static StandardMaterial3D Paint(string color, float metal = 0, float rough = .58f) =>
        new() { AlbedoColor = new Color(color), Metallic = metal, Roughness = rough };

    private static MeshInstance3D Add(Node3D parent, Mesh mesh, Vector3 at, Material material)
    {
        var node = new MeshInstance3D { Mesh = mesh, Position = at, MaterialOverride = material };
        parent.AddChild(node);
        return node;
    }

    private static MeshInstance3D Box(Node3D parent, Vector3 at, Vector3 size, Material paint) =>
        Add(parent, new BoxMesh { Size = size }, at, paint);

    private static MeshInstance3D Cylinder(Node3D parent, Vector3 at,
        float top, float bottom, float height, Material paint) =>
        Add(parent, new CylinderMesh { TopRadius = top, BottomRadius = bottom,
            Height = height, RadialSegments = 36 }, at, paint);

    private static Node3D Group(Node3D parent, string name, Vector3 at, float yaw = 0)
    {
        var root = new Node3D { Name = name, Position = at, Rotation = new Vector3(0,yaw,0) };
        parent.AddChild(root);
        return root;
    }

    private static void Plant(Node3D root, Material pot, Material trim)
    {
        Cylinder(root,new(0,.26f,0),.23f,.16f,.52f,pot);
        Cylinder(root,new(0,.50f,0),.236f,.236f,.028f,trim);
        Cylinder(root,new(0,.522f,0),.21f,.21f,.012f,Paint("281e14"));
        var leaves = new[] { Paint("26674c"),Paint("449164"),Paint("6aaf72") };
        for (int i = 0; i < 15; i++)
        {
            float length = .53f + i % 5 * .12f;
            float angle = 2.4f * i;
            var stem = Group(root,"Leaf" + i,new(0,.50f,0),angle);
            var leaf = Add(stem,new SphereMesh {RadialSegments = 10, Rings = 5,
                Height = length, Radius = .066f},new(0,length*.41f,0), leaves[i%3]);
            leaf.Scale = new Vector3(1,1,.37f);
            stem.RotateObjectLocal(Vector3.Right, .98f - .19f * (i%5));
        }
    }

    private static void Seating(Node3D root, Material wood, Material brass, Material leather, Material basePaint)
    {
        Box(root,new(0,.205f,0),new(2.72f,.35f,.70f),basePaint);
        Box(root,new(0,.33f,0),new(2.74f,.036f,.73f),brass);
        Box(root,new(0,.68f,-.265f),new(2.69f,.74f,.17f),leather);
        Box(root,new(0,1.051f,-.26f),new(2.69f,.024f,.18f),brass);
        for (int i=-6;i<=6;i++)
        {
            var cushion = Add(root,new SphereMesh { Height = 1, Radius = .5f, Rings = 8, RadialSegments = 16 },
                new(.205f*i,.736f,-.165f),leather);
            cushion.Scale = new(.235f,.614f,.127f);
        }
        for (int i=-1;i<=1;i++)
            Box(root,new(i*.879f,.43f,.045f),new(.866f,.148f,.63f),leather);
        foreach (int sign in new[] { -1,1 })
        {
            Box(root,new(1.326f*sign,.49f,0),new(.105f,.42f,.71f),wood);
            Box(root,new(1.326f*sign,.704f,0),new(.115f,.02f,.72f),brass);
        }
        Cylinder(root,new(0,.04f,.95f),.19f,.29f,.08f,basePaint);
        Cylinder(root,new(0,.38f,.95f),.042f,.064f,.70f,brass);
        Cylinder(root,new(0,.718f,.95f),.44f,.437f,.055f,wood);
        Cylinder(root,new(0,.698f,.95f),.442f,.442f,.016f,brass);
        var cup = Paint("fff0cc");
        Cylinder(root,new(.12f,.764f,.94f),.084f,.068f,.02f,cup);
        Cylinder(root,new(.12f,.819f,.94f),.059f,.042f,.09f,cup);
        Cylinder(root,new(.12f,.865f,.94f),.048f,.048f,.002f,basePaint);
    }

    public static void Apply(Node3D room, Node3D set)
    {
        var parquet = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/wood.gdshader") };
        room.GetNode<MeshInstance3D>("Envelope/Floor").MaterialOverride = parquet;
        var felt = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/baize.gdshader") };
        var walnut = new ShaderMaterial { Shader = parquet.Shader };
        walnut.SetShaderParameter("stain", new Color("7e4329"));
        walnut.SetShaderParameter("flooring",false);
        foreach (var item in set.GetNode<Node3D>("Table").FindChildren("*","MeshInstance3D",true,false))
        {
            var mesh = (MeshInstance3D)item;
            switch (mesh.Name.ToString())
            {
                case "Kain": mesh.MaterialOverride = felt; break;
                case "Bingkai": case "Kaki": mesh.MaterialOverride = walnut; break;
                case "Bantalan": mesh.MaterialOverride = Paint("075740",0,.91f); break;
            }
        }

        var brass = Paint("dca35c",.44f,.34f);
        var teal = Paint("184943");
        var dark = Paint("182829");
        var leather = Paint("227062",0,.47f);
        var timber = Paint("573121");
        var panelWood = Paint("43261f");
        foreach (var name in new[] { "Frame", "Face", "Name", "Room" })
        {
            var part = room.GetNode<Node3D>("Sign/" + name);
            part.Scale = new Vector3(.68f,.68f,1);
            part.Position = new Vector3(0, 1.78f + (part.Position.Y - 2.2f) * .68f, part.Position.Z);
        }
        foreach (var name in new[] { "Sconce0", "Sconce1", "Glow0", "Glow1" })
        {
            var part = room.GetNode<Node3D>("Sign/" + name);
            part.Position = new Vector3(part.Position.X*.7f, 1.70f, part.Position.Z);
        }
        var west = Group(room,"Cafe",Vector3.Zero);
        for (int i=0;i<4;i++)
        {
            float yaw = i * Mathf.Pi/2;
            float offset = i%2 == 0 ? 4.45f : 5.45f;
            var wall = Group(west,"Wall"+i, new Vector3(0,0,-offset).Rotated(Vector3.Up,yaw),yaw);
            int extent = i%2 == 0 ? 10 : 8;
            for (int j=-extent; j<=extent;j++)
            {
                if (i==3 && Mathf.Abs(j)<=2) continue;
                Box(wall,new(j*.51f,.537f,.015f),new(.493f,.856f,.062f),timber);
                Box(wall,new(j*.51f,.537f,.048f),new(.435f,.752f,.012f),panelWood);
            }
            if (i != 0)
            {
                foreach (int sign in new[] {-1,1})
                {
                    var panel = Group(wall,"Panel"+(sign+1),new(sign*2.59f,2.16f,.056f));
                    Box(panel,Vector3.Zero,new(1.38f,1.68f,.08f),brass);
                    Box(panel,new(0,0,.042f),new(1.33f,1.63f,.02f),teal);
                    Box(panel,new(0,0,.060f),new(.738f,.738f,.018f),brass).RotateZ(Mathf.Pi/4);
                    Box(panel,new(0,0,.072f),new(.688f,.688f,.018f),dark).RotateZ(Mathf.Pi/4);
                    panel.AddChild(new Label3D { Text = "9", PixelSize = .0053f, FontSize = 108,
                        Position = new(0,0,.096f), Modulate = new Color("f7d18a"), OutlineSize = 0 });
                }
            }
            if (i!=3)
            {
                Seating(Group(wall,"Booth",new(0,0,.46f)),walnut,brass,leather,dark);
                foreach (int sign in new[] { -1,1 })
                    Plant(Group(wall,"Fern"+(sign+1),new(sign*2.20f,0,.56f)),teal,brass);
            }
        }
        // A dark, recessed doorway stands in for the corridor while the table is being tested.
        Box(west,new(5.73f,1.22f,0),new(.1f,2.45f,1.91f),dark);
        Box(west,new(5.67f,1.21f,0),new(.018f,2.31f,.018f),brass);
        foreach (int s in new[] {-1, 1})
        {
            Box(west,new(5.64f,.9f,.13f*s),new(.07f,.38f,.026f),brass);
            Box(west,new(5.65f,.098f,.43f*s),new(.035f,.108f,.77f),timber);
        }
        room.GetNode<OmniLight3D>("Lights/Key").LightEnergy = 2.5f;
        room.GetNode<OmniLight3D>("Lights/Fill").LightEnergy = 1.04f;
        var pool = room.GetNode<SpotLight3D>("Lights/TableLight");
        pool.LightEnergy = 1.14f;
        pool.ShadowBias = .035f;
        pool.ShadowNormalBias = .3f;
        pool.LightSize = .064f;
    }
}
