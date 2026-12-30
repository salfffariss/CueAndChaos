using Godot;
using System;
using System.Collections.Generic;

namespace CueAndChaos;

// Builds the complete indoor Cue & Chaos venue (GDD Gambar 4 & 5):
// North Lobby -> Central Corridor -> West (P1 Kafe Klasik, P2 Aula Turnamen) & East (P3 VIP Final, PE Hall of Fame).
public sealed class ClubBuilding
{
    public const float CeilingY = 3.70f;
    public static readonly Vector3 LobbySpawn = new(0f, 0.001f, -10.4f);
    public const float LobbyYaw = Mathf.Pi; // Looking South (+Z): P1 & P2 appear on the right (West), P3 & PE on the left (East).

    public Node3D Root { get; }
    public Dictionary<RoomId, BilliardRoom> DuelRooms { get; } = new();
    public Dictionary<RoomId, DoorInteractable> Doors { get; } = new();
    public List<DispenserInteractable> Dispensers { get; } = new();
    public List<SwitchInteractable> Switches { get; } = new();
    public TrophyInteractable Trophy { get; private set; } = null!;

    private readonly Dictionary<CollisionObject3D, (InteractKind Kind, object Target)> _lookup = new();
    private Label3D _boardProgress = null!;
    private Label3D _boardNext = null!;
    private Label3D _archNext = null!;
    private PackedScene _billiardSetScene = null!;
    private PackedScene _lampScene = null!;
    private PackedScene _dispenserScene = null!;
    private PackedScene _trophyScene = null!;
    private PackedScene _cueScene = null!;
    private Shader _woodShader = null!;
    private Shader _baizeShader = null!;

    public ClubBuilding(Node3D parent)
    {
        Root = new Node3D { Name = "ClubVenue" };
        parent.AddChild(Root);
        _billiardSetScene = GD.Load<PackedScene>("res://scenes/BilliardSet.tscn");
        _lampScene = GD.Load<PackedScene>("res://assets/models/lampu_gantung.glb");
        _dispenserScene = GD.Load<PackedScene>("res://assets/models/dispenser_skill.glb");
        _trophyScene = GD.Load<PackedScene>("res://assets/models/piala_juara.glb");
        _cueScene = GD.Load<PackedScene>("res://assets/models/stik_cue.glb");
        _woodShader = GD.Load<Shader>("res://shaders/wood.gdshader");
        _baizeShader = GD.Load<Shader>("res://shaders/baize.gdshader");

        BuildLobbyAndCorridor();
        BuildDuelRoom(RoomId.P1, "P1", "Kafe Klasik", new Vector3(-8.1f, 0, -0.5f), doorOnEast: true,
            FloorSurface.Parquet, AiTier.Novice, RulesFormat.Tutorial, 0f, 15f, false, false,
            wallColor: "17433f", lowerColor: "2b1b15", floorColor: "7f5235", lightColor: "fff0ce", spotEnergy: 1.55f);

        BuildDuelRoom(RoomId.P2, "P2", "Aula Turnamen", new Vector3(-8.1f, 0, 10.5f), doorOnEast: true,
            FloorSurface.Tile, AiTier.Intermediate, RulesFormat.NineBall, 25f, 15f, true, true,
            wallColor: "7d3e2f", lowerColor: "2c292b", floorColor: "b9c0bc", lightColor: "fff7e6", spotEnergy: 2.25f);

        BuildDuelRoom(RoomId.P3, "P3", "VIP Final", new Vector3(8.1f, 0, -0.5f), doorOnEast: false,
            FloorSurface.Carpet, AiTier.Champion, RulesFormat.NineBall, 15f, 10f, true, true,
            wallColor: "231824", lowerColor: "191119", floorColor: "6b1c2a", lightColor: "ffe4a8", spotEnergy: 2.15f);

        BuildHallOfFame(new Vector3(8.1f, 0, 10.5f));
    }

    public bool TryLookup(CollisionObject3D body, out InteractKind kind, out object target)
    {
        if (_lookup.TryGetValue(body, out var entry))
        {
            kind = entry.Kind;
            target = entry.Target;
            return true;
        }
        kind = default;
        target = null!;
        return false;
    }

    public FloorSurface SurfaceAt(Vector3 pos)
    {
        if (pos.X < -2.6f && pos.Z < 5.0f) return FloorSurface.Parquet; // P1 Kafe Klasik
        if (pos.X > 2.6f) return FloorSurface.Carpet;                    // P3 VIP & PE Hall of Fame
        return FloorSurface.Tile;                                        // Lobi, Lorong, P2 Aula Turnamen
    }

    public BilliardRoom? RoomAt(Vector3 pos)
    {
        if (pos.X < -2.6f && pos.Z < 5.0f) return DuelRooms[RoomId.P1];
        if (pos.X < -2.6f && pos.Z >= 5.0f) return DuelRooms[RoomId.P2];
        if (pos.X > 2.6f && pos.Z < 5.0f) return DuelRooms[RoomId.P3];
        return null;
    }

    public bool IsInHallOfFame(Vector3 pos) => pos.X > 2.6f && pos.Z >= 5.0f;

    public void SyncProgress(TournamentProgress progress)
    {
        Doors[RoomId.P1].SetUnlocked(progress.IsUnlocked(RoomId.P1));
        Doors[RoomId.P2].SetUnlocked(progress.IsUnlocked(RoomId.P2));
        Doors[RoomId.P3].SetUnlocked(progress.IsUnlocked(RoomId.P3));
        Doors[RoomId.PE].SetUnlocked(progress.IsUnlocked(RoomId.PE), gold: true);

        foreach (var (id, room) in DuelRooms)
            room.PlayerWonRoom = progress.IsCleared(id);

        _boardProgress.Text = $"PROGRES TURNAMEN:  {progress.Wins} / 3 RUANG";
        string next = !progress.IsCleared(RoomId.P1) ? "PINTU AKTIF:  P1 · KAFE KLASIK (KANAN)"
            : !progress.IsCleared(RoomId.P2) ? "LANJUT KE:  P2 · AULA TURNAMEN (KANAN)"
            : !progress.IsCleared(RoomId.P3) ? "LANJUT KE:  P3 · VIP FINAL (KIRI)"
            : progress.TrophyClaimed ? "SELAMAT! PIALA JUARA TELAH DIKLAIM"
            : "LANJUT KE:  PE · HALL OF FAME (KIRI · EMAS)";
        _boardNext.Text = next;
        _archNext.Text = next;
    }

    public void ResetDoorsForNewGame(TournamentProgress progress)
    {
        foreach (var door in Doors.Values) door.CloseImmediate();
        foreach (var room in DuelRooms.Values)
        {
            room.LightSwitch.SetBright();
            room.ResetDuel();
        }
        SyncProgress(progress);
    }

    public void StepProps(float dt, bool trophyShowcase)
    {
        foreach (var door in Doors.Values) door.Step(dt);
        foreach (var dispenser in Dispensers) dispenser.Step(dt);
        Trophy.Step(dt, trophyShowcase);
    }

    // ---------- Building Geometry Builders ----------

    private static StandardMaterial3D Paint(string hex, float metal = 0f, float rough = 0.65f, string? emitHex = null, float emitEnergy = 0f)
    {
        var m = new StandardMaterial3D { AlbedoColor = new Color(hex), Metallic = metal, Roughness = rough };
        if (emitHex != null)
        {
            m.EmissionEnabled = true;
            m.Emission = new Color(emitHex);
            m.EmissionEnergyMultiplier = emitEnergy;
        }
        return m;
    }

    private static MeshInstance3D Box(Node3D parent, Vector3 pos, Vector3 size, Material mat, bool castShadow = true)
    {
        var m = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            Position = pos,
            MaterialOverride = mat,
            CastShadow = castShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(m);
        return m;
    }

    private static StaticBody3D SolidBox(Node3D parent, string name, Vector3 pos, Vector3 size, Material? mat = null, uint layer = 1)
    {
        var body = new StaticBody3D { Name = name, Position = pos, CollisionLayer = layer, CollisionMask = 0 };
        parent.AddChild(body);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        if (mat != null)
            body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat });
        return body;
    }

    private void BuildLobbyAndCorridor()
    {
        var hub = new Node3D { Name = "LobbyAndCorridor" };
        Root.AddChild(hub);

        var tileMat = Paint("cfd4cf", 0f, 0.55f);
        var runnerMat = Paint("155c4e", 0f, 0.85f);
        var wallMat = Paint("dfd2b8", 0f, 0.78f);
        var trimMat = Paint("103133", 0f, 0.65f);
        var walnutMat = Paint("4d2a1b", 0f, 0.55f);
        var brassMat = Paint("daa44b", 0.55f, 0.30f);
        var ceilingMat = Paint("e5dcc9", 0f, 0.85f);
        var lampGlow = Paint("fff0c8", 0f, 0.2f, "ffe8aa", 2.0f);

        // Lobby floor (11.2 x 7.0 m, Z in [-13.5, -6.5]) and Corridor floor (5.2 x 22.5 m, Z in [-6.5, 16.0]).
        SolidBox(hub, "LobbyFloor", new Vector3(0, -0.08f, -10.0f), new Vector3(11.4f, 0.16f, 7.2f), tileMat);
        SolidBox(hub, "CorridorFloor", new Vector3(0, -0.08f, 4.75f), new Vector3(5.4f, 0.16f, 22.8f), tileMat);
        // Subtle corridor runner rug guiding players south (distinct heights prevent Z-fighting!).
        Box(hub, new Vector3(0, 0.003f, 4.6f), new Vector3(1.98f, 0.006f, 21.52f), brassMat, false);
        Box(hub, new Vector3(0, 0.009f, 4.6f), new Vector3(1.84f, 0.006f, 21.38f), runnerMat, false);

        // Ceilings.
        SolidBox(hub, "LobbyCeiling", new Vector3(0, CeilingY + 0.06f, -10.0f), new Vector3(11.4f, 0.12f, 7.2f), ceilingMat);
        SolidBox(hub, "CorridorCeiling", new Vector3(0, CeilingY + 0.06f, 4.75f), new Vector3(5.4f, 0.12f, 22.8f), ceilingMat);

        // Lobby outer walls (North, West, East, and South shoulders framing the corridor entrance).
        SolidBox(hub, "LobbyNorth", new Vector3(0, CeilingY / 2, -13.56f), new Vector3(11.4f, CeilingY, 0.14f), wallMat);
        SolidBox(hub, "LobbyWest", new Vector3(-5.66f, CeilingY / 2, -10.0f), new Vector3(0.14f, CeilingY, 7.2f), wallMat);
        SolidBox(hub, "LobbyEast", new Vector3(5.66f, CeilingY / 2, -10.0f), new Vector3(0.14f, CeilingY, 7.2f), wallMat);
        SolidBox(hub, "LobbySouthW", new Vector3(-4.1f, CeilingY / 2, -6.5f), new Vector3(3.0f, CeilingY, 0.16f), trimMat);
        SolidBox(hub, "LobbySouthE", new Vector3(4.1f, CeilingY / 2, -6.5f), new Vector3(3.0f, CeilingY, 0.16f), trimMat);
        // Overhead arch beam above corridor entry with live sign.
        Box(hub, new Vector3(0, 3.15f, -6.5f), new Vector3(5.2f, 1.10f, 0.18f), trimMat);
        Box(hub, new Vector3(0, 2.58f, -6.5f), new Vector3(5.26f, 0.07f, 0.22f), brassMat);

        var archTitle = new Label3D
        {
            Text = "CUE & CHAOS · LORONG TURNAMEN",
            Position = new Vector3(0, 3.30f, -6.62f),
            Rotation = new Vector3(0, Mathf.Pi, 0),
            FontSize = 68,
            PixelSize = 0.0032f,
            Modulate = new Color("fff2cf"),
            OutlineSize = 0
        };
        hub.AddChild(archTitle);
        _archNext = new Label3D
        {
            Text = "PINTU AKTIF: P1 · KAFE KLASIK (KANAN)",
            Position = new Vector3(0, 2.92f, -6.62f),
            Rotation = new Vector3(0, Mathf.Pi, 0),
            FontSize = 54,
            PixelSize = 0.0026f,
            Modulate = new Color("66ffb8"),
            OutlineSize = 0
        };
        hub.AddChild(_archNext);

        // Standing Lobby Tournament Board (positioned cleanly inside the spawn FOV on the right shoulder!).
        var board = new Node3D { Name = "TournamentBoard", Position = new Vector3(-3.38f, 0, -6.75f), Rotation = new Vector3(0, Mathf.Pi - 0.14f, 0) };
        hub.AddChild(board);
        SolidBox(board, "BoardStand", new Vector3(0, 1.28f, 0), new Vector3(2.04f, 2.56f, 0.14f), walnutMat);
        Box(board, new Vector3(0, 1.54f, 0.08f), new Vector3(1.90f, 1.50f, 0.04f), trimMat);
        Box(board, new Vector3(0, 1.54f, 0.06f), new Vector3(1.98f, 1.58f, 0.03f), brassMat);
        board.AddChild(new Label3D
        {
            Text = "PAPAN TURNAMEN CNC",
            Position = new Vector3(0, 2.04f, 0.11f),
            FontSize = 50,
            PixelSize = 0.0022f,
            Modulate = new Color("ffd479"),
            OutlineSize = 0
        });
        _boardProgress = new Label3D
        {
            Text = "PROGRES TURNAMEN:  0 / 3 RUANG",
            Position = new Vector3(0, 1.74f, 0.11f),
            FontSize = 40,
            PixelSize = 0.0020f,
            Modulate = new Color("fff6e0"),
            OutlineSize = 0
        };
        board.AddChild(_boardProgress);
        _boardNext = new Label3D
        {
            Text = "PINTU AKTIF:  P1 · KAFE KLASIK (KANAN)",
            Position = new Vector3(0, 1.42f, 0.11f),
            FontSize = 33,
            PixelSize = 0.0018f,
            Modulate = new Color("6effbe"),
            OutlineSize = 0
        };
        board.AddChild(_boardNext);
        board.AddChild(new Label3D
        {
            Text = "Kanan: P1 Kafe Klasik -> P2 Aula Turnamen\nKiri:  P3 VIP Final   -> PE Hall of Fame",
            Position = new Vector3(0, 1.06f, 0.11f),
            FontSize = 30,
            PixelSize = 0.0017f,
            Modulate = new Color("cde3dc"),
            OutlineSize = 0
        });

        // Lobby & Corridor South end wall.
        SolidBox(hub, "CorridorSouth", new Vector3(0, CeilingY / 2, 16.06f), new Vector3(5.4f, CeilingY, 0.16f), trimMat);
        hub.AddChild(new Label3D
        {
            Text = "<- P2 AULA TURNAMEN     |     PE HALL OF FAME ->",
            Position = new Vector3(0, 2.2f, 15.95f),
            Rotation = new Vector3(0, Mathf.Pi, 0),
            FontSize = 54,
            PixelSize = 0.0025f,
            Modulate = new Color("ffd885"),
            OutlineSize = 0
        });

        // Corridor West & East walls segmented cleanly around the 4 doorways (2.2m wide, 2.5m high).
        BuildCorridorWallWithDoors(hub, x: -2.6f, isWestWall: true, wallMat, trimMat, walnutMat, brassMat,
            (RoomId.P1, "P1 · KAFE KLASIK", -0.5f), (RoomId.P2, "P2 · AULA TURNAMEN", 10.5f));
        BuildCorridorWallWithDoors(hub, x: +2.6f, isWestWall: false, wallMat, trimMat, walnutMat, brassMat,
            (RoomId.P3, "P3 · VIP FINAL", -0.5f), (RoomId.PE, "PE · HALL OF FAME", 10.5f));

        // Warm corridor & lobby ceiling lights.
        foreach (float z in new[] { -10.2f, -3.5f, 4.5f, 12.0f })
        {
            Box(hub, new Vector3(0, CeilingY - 0.05f, z), new Vector3(1.1f, 0.08f, 0.34f), brassMat, false);
            Box(hub, new Vector3(0, CeilingY - 0.10f, z), new Vector3(0.96f, 0.04f, 0.24f), lampGlow, false);
            hub.AddChild(new OmniLight3D
            {
                Position = new Vector3(0, CeilingY - 0.35f, z),
                LightColor = new Color("ffefd2"),
                LightEnergy = z < -6f ? 2.4f : 1.9f,
                OmniRange = 9.5f
            });
        }
    }

    private void BuildCorridorWallWithDoors(
        Node3D parent, float x, bool isWestWall,
        Material wallMat, Material trimMat, Material walnutMat, Material brassMat,
        (RoomId Id, string Title, float Z) doorA, (RoomId Id, string Title, float Z) doorB)
    {
        string side = isWestWall ? "West" : "East";
        // Wall spans Z in [-6.5, 16.0] with 2.2m openings around doorA.Z (-0.5 -> [-1.6, 0.6]) and doorB.Z (10.5 -> [9.4, 11.6]).
        SolidBox(parent, $"Corr{side}Seg0", new Vector3(x, CeilingY / 2, -4.05f), new Vector3(0.16f, CeilingY, 4.9f), wallMat);
        SolidBox(parent, $"Corr{side}Seg1", new Vector3(x, CeilingY / 2, 5.0f), new Vector3(0.16f, CeilingY, 8.8f), wallMat);
        SolidBox(parent, $"Corr{side}Seg2", new Vector3(x, CeilingY / 2, 13.8f), new Vector3(0.16f, CeilingY, 4.4f), wallMat);

        foreach (var d in new[] { doorA, doorB })
        {
            // Lintel above doorway (Y in [2.5, 3.7]).
            SolidBox(parent, $"Lintel_{d.Id}", new Vector3(x, 3.10f, d.Z), new Vector3(0.18f, 1.20f, 2.24f), trimMat);
            // Door frame jambs.
            foreach (int s in new[] { -1, 1 })
                Box(parent, new Vector3(x, 1.25f, d.Z + s * 1.12f), new Vector3(0.24f, 2.50f, 0.10f), walnutMat);
            Box(parent, new Vector3(x, 2.52f, d.Z), new Vector3(0.24f, 0.10f, 2.34f), walnutMat);

            // Sliding door leaf + collider (Layer 1 Room blocker + Layer 4 Interactable = 9).
            var leaf = new Node3D { Name = $"DoorLeaf_{d.Id}", Position = new Vector3(x, 1.25f, d.Z) };
            parent.AddChild(leaf);
            var doorBody = new StaticBody3D { Name = $"DoorBody_{d.Id}", CollisionLayer = 9, CollisionMask = 0 };
            leaf.AddChild(doorBody);
            var blocker = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.14f, 2.48f, 2.16f) } };
            doorBody.AddChild(blocker);
            Box(leaf, Vector3.Zero, new Vector3(0.08f, 2.46f, 2.14f), walnutMat);
            Box(leaf, new Vector3(0, 0.15f, 0), new Vector3(0.10f, 1.75f, 1.78f), trimMat);
            Box(leaf, new Vector3(0, 0, 0), new Vector3(0.11f, 2.30f, 0.04f), brassMat);

            // Corridor-facing indicator lamp + padlock + room label.
            float inward = isWestWall ? 0.14f : -0.14f;
            float faceYaw = isWestWall ? Mathf.Pi / 2 : -Mathf.Pi / 2;
            var signRoot = new Node3D { Position = new Vector3(x + inward, 2.86f, d.Z), Rotation = new Vector3(0, faceYaw, 0) };
            parent.AddChild(signRoot);
            Box(signRoot, Vector3.Zero, new Vector3(1.96f, 0.56f, 0.05f), brassMat);
            Box(signRoot, new Vector3(0, 0, 0.025f), new Vector3(1.88f, 0.48f, 0.02f), trimMat);
            var lampPaint = Paint("d63b3b", 0.1f, 0.25f, "ff4747", 1.8f);
            Box(signRoot, new Vector3(-0.76f, 0, 0.05f), new Vector3(0.18f, 0.30f, 0.04f), lampPaint);
            signRoot.AddChild(new Label3D
            {
                Text = d.Title,
                Position = new Vector3(0.10f, 0.09f, 0.05f),
                FontSize = 54,
                PixelSize = 0.0021f,
                Modulate = new Color("fff3d4"),
                OutlineSize = 0
            });
            var statusLbl = new Label3D
            {
                Text = "TERKUNCI",
                Position = new Vector3(0.10f, -0.11f, 0.05f),
                FontSize = 42,
                PixelSize = 0.0019f,
                Modulate = new Color("ff9e9e"),
                OutlineSize = 0
            };
            signRoot.AddChild(statusLbl);

            // 3D Padlock badge mounted on the closed door leaf (hidden once unlocked!).
            var padlock = new Node3D { Name = $"Padlock_{d.Id}", Position = new Vector3(inward * 0.7f, 0.10f, 0), Rotation = new Vector3(0, faceYaw, 0) };
            leaf.AddChild(padlock);
            Box(padlock, new Vector3(0, -0.05f, 0), new Vector3(0.24f, 0.24f, 0.06f), Paint("d63b3b", 0.2f, 0.35f, "c92a2a", 0.6f));
            Box(padlock, new Vector3(0, 0.12f, 0), new Vector3(0.16f, 0.14f, 0.04f), brassMat);

            Vector3 closedPos = new(x, 1.25f, d.Z);
            Vector3 openPos = new(x, 1.25f, d.Z + (d.Z < 5f ? -2.28f : 2.28f));
            var door = new DoorInteractable(d.Id, d.Title, doorBody, leaf, blocker, padlock, lampPaint, statusLbl, closedPos, openPos);
            Doors[d.Id] = door;
            _lookup[doorBody] = (InteractKind.Door, door);
        }
    }

    private void BuildDuelRoom(
        RoomId id, string code, string title, Vector3 centre, bool doorOnEast,
        FloorSurface surface, AiTier tier, RulesFormat format, float clockLimit,
        float dispenserCooldown, bool allowHeavySkill, bool aiUsesSkills,
        string wallColor, string lowerColor, string floorColor, string lightColor, float spotEnergy)
    {
        var roomNode = new Node3D { Name = $"Room_{code}", Position = centre };
        Root.AddChild(roomNode);

        Material floorMat = surface == FloorSurface.Parquet
            ? new ShaderMaterial { Shader = _woodShader }
            : Paint(floorColor, 0f, surface == FloorSurface.Carpet ? 0.94f : 0.48f);
        var upperWallMat = Paint(wallColor, 0f, 0.76f);
        var lowerWallMat = Paint(lowerColor, 0f, 0.65f);
        var brassMat = Paint("daa44b", 0.55f, 0.30f);
        var ceilingMat = Paint(id == RoomId.P3 ? "241c24" : "ded0b4", 0f, 0.85f);

        // Floor & Ceiling (11 x 9 m).
        SolidBox(roomNode, "Floor", new Vector3(0, -0.08f, 0), new Vector3(11.1f, 0.16f, 9.1f), floorMat);
        SolidBox(roomNode, "Ceiling", new Vector3(0, CeilingY + 0.06f, 0), new Vector3(11.1f, 0.12f, 9.1f), ceilingMat);

        // Checkerboard accent tiles in P2 Aula Turnamen (GDD Gambar 5!).
        if (id == RoomId.P2)
        {
            var darkTile = Paint("4e5d5c", 0f, 0.50f);
            for (int gx = -5; gx <= 4; gx++)
            for (int gz = -4; gz <= 3; gz++)
            {
                if ((gx + gz) % 2 != 0) continue;
                Box(roomNode, new Vector3(gx + 0.5f, 0.004f, gz + 0.5f), new Vector3(0.98f, 0.008f, 0.98f), darkTile, false);
            }
        }

        // North, South, and outer West/East walls (the corridor-side wall is shared with CorridorWallWithDoors!).
        SolidBox(roomNode, "NorthWall", new Vector3(0, CeilingY / 2, -4.56f), new Vector3(11.2f, CeilingY, 0.14f), upperWallMat);
        SolidBox(roomNode, "SouthWall", new Vector3(0, CeilingY / 2, 4.56f), new Vector3(11.2f, CeilingY, 0.14f), upperWallMat);
        float outerX = doorOnEast ? -5.56f : 5.56f;
        SolidBox(roomNode, "OuterWall", new Vector3(outerX, CeilingY / 2, 0), new Vector3(0.14f, CeilingY, 9.2f), upperWallMat);

        // Lower wainscoting trim & brass rail around North, South, and Outer walls.
        Box(roomNode, new Vector3(0, 0.52f, -4.46f), new Vector3(10.9f, 1.04f, 0.06f), lowerWallMat);
        Box(roomNode, new Vector3(0, 1.06f, -4.45f), new Vector3(10.9f, 0.04f, 0.08f), brassMat);
        Box(roomNode, new Vector3(0, 0.52f, 4.46f), new Vector3(10.9f, 1.04f, 0.06f), lowerWallMat);
        Box(roomNode, new Vector3(0, 1.06f, 4.45f), new Vector3(10.9f, 0.04f, 0.08f), brassMat);
        float trimX = doorOnEast ? -5.46f : 5.46f;
        Box(roomNode, new Vector3(trimX, 0.52f, 0), new Vector3(0.06f, 1.04f, 8.9f), lowerWallMat);
        Box(roomNode, new Vector3(trimX, 1.06f, 0), new Vector3(0.08f, 0.04f, 8.9f), brassMat);

        // Room title plaque on North wall.
        Box(roomNode, new Vector3(0, 2.25f, -4.44f), new Vector3(3.4f, 0.84f, 0.06f), brassMat);
        Box(roomNode, new Vector3(0, 2.25f, -4.40f), new Vector3(3.28f, 0.72f, 0.04f), lowerWallMat);
        roomNode.AddChild(new Label3D
        {
            Text = $"{code}  ·  {title.ToUpperInvariant()}",
            Position = new Vector3(0, 2.34f, -4.37f),
            FontSize = 72,
            PixelSize = 0.0028f,
            Modulate = new Color("fff0cd"),
            OutlineSize = 0
        });
        roomNode.AddChild(new Label3D
        {
            Text = format == RulesFormat.Tutorial
                ? "TUTORIAL 4 BOLA  ·  TANPA WAKTU"
                : $"9-BALL WPA  ·  {clockLimit:0} DETIK PER PUKULAN",
            Position = new Vector3(0, 2.06f, -4.37f),
            FontSize = 42,
            PixelSize = 0.0022f,
            Modulate = new Color("ffd072"),
            OutlineSize = 0
        });

        // Billiard Table (A-01 & A-02) at center with baize & walnut shaders applied.
        var tableAnchor = new Node3D { Name = "TableAnchor" };
        roomNode.AddChild(tableAnchor);
        var set = _billiardSetScene.Instantiate<Node3D>();
        set.Name = "BilliardSet";
        tableAnchor.AddChild(set);
        StyleBilliardTable(set);

        // Table collider (Layer 2) + standing reach focus Area3D (Layer 2).
        var tableBody = new StaticBody3D { Name = "TableBody", CollisionLayer = 2, CollisionMask = 0 };
        tableAnchor.AddChild(tableBody);
        tableBody.AddChild(new CollisionShape3D { Position = new Vector3(0, 0.425f, 0), Shape = new BoxShape3D { Size = new Vector3(2.5f, 0.85f, 1.4f) } });
        var tableFocus = new Area3D { Name = "TableFocus", CollisionLayer = 2, CollisionMask = 0, Monitoring = false };
        tableAnchor.AddChild(tableFocus);
        tableFocus.AddChild(new CollisionShape3D { Position = new Vector3(0, 1.235f, 0), Shape = new BoxShape3D { Size = new Vector3(2.48f, 0.78f, 1.38f) } });

        // Hanging Lamp (A-03 lampu_gantung.glb) mounted cleanly above the table.
        var lamp = _lampScene.Instantiate<Node3D>();
        lamp.Name = "PendantLamp";
        lamp.Position = new Vector3(0, CeilingY - 0.90f, 0);
        roomNode.AddChild(lamp);

        // Lighting: main overhead spotlight + warm room key + fill.
        var spot = new SpotLight3D
        {
            Name = "TableLight",
            Position = new Vector3(0, 2.55f, 0),
            Rotation = new Vector3(-Mathf.Pi / 2, 0, 0),
            LightColor = new Color(lightColor),
            LightEnergy = spotEnergy,
            SpotRange = 5.2f,
            SpotAngle = 62f,
            ShadowEnabled = true,
            ShadowBias = 0.04f
        };
        roomNode.AddChild(spot);
        var key = new OmniLight3D
        {
            Name = "RoomKey",
            Position = new Vector3(doorOnEast ? 2.2f : -2.2f, 3.2f, 2.2f),
            LightColor = new Color(lightColor),
            LightEnergy = id == RoomId.P3 ? 1.55f : 2.0f,
            OmniRange = 11.5f
        };
        roomNode.AddChild(key);
        roomNode.AddChild(new OmniLight3D
        {
            Name = "RoomFill",
            Position = new Vector3(doorOnEast ? -2.8f : 2.8f, 2.9f, -2.0f),
            LightColor = new Color("fff4e4"),
            LightEnergy = 0.95f,
            OmniRange = 9.0f
        });

        // Decorative cue rack on outer wall.
        BuildCueRack(roomNode, new Vector3(doorOnEast ? -5.42f : 5.42f, 2.05f, 0), doorOnEast ? Mathf.Pi / 2 : -Mathf.Pi / 2);

        // Light switch (L) on North-East wall per GDD Gambar 5!
        var swPos = new Vector3(3.4f, 1.32f, -4.44f);
        var swInteract = BuildLightSwitch(roomNode, id, swPos, spot, key, spotEnergy, key.LightEnergy);
        Switches.Add(swInteract);

        // Rival avatar (A-06 karakter_rival.glb, 1.76 m) positioned per GDD Gambar 5: West in P1 & P2, East in P3!
        var rival = new RivalAvatar { Name = $"Rival_{code}" };
        roomNode.AddChild(rival);
        Vector3 rivalIdle = id == RoomId.P3 ? new Vector3(2.45f, 0, 0) : new Vector3(-2.45f, 0, 0);
        string rivalLabel = tier switch
        {
            AiTier.Novice => "Rival · Pemula",
            AiTier.Intermediate => "Rival · Menengah",
            _ => "Juara Bertahan · VIP"
        };
        Color vestColor = id switch
        {
            RoomId.P1 => new Color("155449"), // Emerald retro cafe waistcoat
            RoomId.P2 => new Color("7c2330"), // Burgundy tournament waistcoat
            _ => new Color("1a1822")          // Midnight VIP tuxedo vest
        };
        rival.Setup(rivalIdle, rivalLabel, vestColor);

        var duelRoom = new BilliardRoom(
            id, code, title, surface, tier, format, clockLimit, dispenserCooldown,
            allowHeavySkill, aiUsesSkills, roomNode, set, lamp, spot, rival, swInteract, tableBody, tableFocus);

        // Two skill dispensers (A-04 dispenser_skill.glb) at NW and SE corners per GDD Gambar 5!
        foreach (var (tag, pos) in new[] { ("NW", new Vector3(-4.15f, 0, -3.25f)), ("SE", new Vector3(4.15f, 0, 3.25f)) })
        {
            var disp = BuildDispenser(roomNode, id, tag, pos, dispenserCooldown);
            duelRoom.Dispensers.Add(disp);
            Dispensers.Add(disp);
        }

        DuelRooms[id] = duelRoom;
        _lookup[tableBody] = (InteractKind.Table, duelRoom);
        _lookup[tableFocus] = (InteractKind.Table, duelRoom);
    }

    private void BuildHallOfFame(Vector3 centre)
    {
        var hall = new Node3D { Name = "Room_PE", Position = centre };
        Root.AddChild(hall);

        var carpetMat = Paint("6d1628", 0f, 0.94f);
        var darkWall = Paint("1d1522", 0f, 0.72f);
        var goldMat = Paint("f2c14e", 0.78f, 0.24f);
        var marbleMat = Paint("232730", 0.15f, 0.35f);
        var ceilingMat = Paint("1a1520", 0f, 0.85f);

        SolidBox(hall, "Floor", new Vector3(0, -0.08f, 0), new Vector3(11.1f, 0.16f, 9.1f), carpetMat);
        SolidBox(hall, "Ceiling", new Vector3(0, CeilingY + 0.06f, 0), new Vector3(11.1f, 0.12f, 9.1f), ceilingMat);
        SolidBox(hall, "NorthWall", new Vector3(0, CeilingY / 2, -4.56f), new Vector3(11.2f, CeilingY, 0.14f), darkWall);
        SolidBox(hall, "SouthWall", new Vector3(0, CeilingY / 2, 4.56f), new Vector3(11.2f, CeilingY, 0.14f), darkWall);
        SolidBox(hall, "EastWall", new Vector3(5.56f, CeilingY / 2, 0), new Vector3(0.14f, CeilingY, 9.2f), darkWall);

        // Golden carpet runner from PE doorway (-5.5, 0) straight to the Championship Podium (0, 0).
        Box(hall, new Vector3(-2.6f, 0.003f, 0), new Vector3(5.48f, 0.006f, 1.96f), goldMat, false);
        Box(hall, new Vector3(-2.6f, 0.009f, 0), new Vector3(5.36f, 0.006f, 1.80f), Paint("8f1e35", 0f, 0.90f), false);

        // Four decorative golden gallery columns guiding sightline to the trophy.
        foreach (float px in new[] { -2.4f, 2.4f })
        foreach (float pz in new[] { -2.5f, 2.5f })
        {
            var col = new StaticBody3D { Position = new Vector3(px, 1.85f, pz), CollisionLayer = 1, CollisionMask = 0 };
            hall.AddChild(col);
            col.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.24f, Height = CeilingY } });
            col.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.22f, BottomRadius = 0.24f, Height = CeilingY }, MaterialOverride = marbleMat });
            Box(hall, new Vector3(px, 0.16f, pz), new Vector3(0.58f, 0.32f, 0.58f), goldMat);
            Box(hall, new Vector3(px, CeilingY - 0.14f, pz), new Vector3(0.58f, 0.28f, 0.58f), goldMat);
        }

        // Hall of Fame wall plaque on East wall.
        Box(hall, new Vector3(5.44f, 2.35f, 0), new Vector3(0.06f, 0.92f, 3.8f), goldMat);
        Box(hall, new Vector3(5.40f, 2.35f, 0), new Vector3(0.04f, 0.80f, 3.68f), marbleMat);
        hall.AddChild(new Label3D
        {
            Text = "PE  ·  HALL OF FAME",
            Position = new Vector3(5.36f, 2.46f, 0),
            Rotation = new Vector3(0, -Mathf.Pi / 2, 0),
            FontSize = 74,
            PixelSize = 0.0030f,
            Modulate = new Color("ffe184"),
            OutlineSize = 0
        });
        hall.AddChild(new Label3D
        {
            Text = "PIALA JUARA CUE & CHAOS",
            Position = new Vector3(5.36f, 2.15f, 0),
            Rotation = new Vector3(0, -Mathf.Pi / 2, 0),
            FontSize = 46,
            PixelSize = 0.0024f,
            Modulate = new Color("fff6db"),
            OutlineSize = 0
        });

        // Championship Podium + A-05 piala_juara.glb!
        var podiumBody = new StaticBody3D { Name = "TrophyPodium", CollisionLayer = 9, CollisionMask = 0 };
        hall.AddChild(podiumBody);
        podiumBody.AddChild(new CollisionShape3D { Position = new Vector3(0, 0.82f, 0), Shape = new CylinderShape3D { Radius = 0.72f, Height = 1.64f } });
        podiumBody.AddChild(new MeshInstance3D { Position = new Vector3(0, 0.16f, 0), Mesh = new CylinderMesh { TopRadius = 1.02f, BottomRadius = 1.12f, Height = 0.32f }, MaterialOverride = marbleMat });
        podiumBody.AddChild(new MeshInstance3D { Position = new Vector3(0, 0.34f, 0), Mesh = new CylinderMesh { TopRadius = 1.04f, BottomRadius = 1.04f, Height = 0.04f }, MaterialOverride = goldMat });
        podiumBody.AddChild(new MeshInstance3D { Position = new Vector3(0, 0.72f, 0), Mesh = new CylinderMesh { TopRadius = 0.44f, BottomRadius = 0.52f, Height = 0.74f }, MaterialOverride = marbleMat });
        podiumBody.AddChild(new MeshInstance3D { Position = new Vector3(0, 1.10f, 0), Mesh = new CylinderMesh { TopRadius = 0.48f, BottomRadius = 0.48f, Height = 0.05f }, MaterialOverride = goldMat });

        var trophy = _trophyScene.Instantiate<Node3D>();
        trophy.Name = "ChampionshipTrophy";
        trophy.Position = new Vector3(0, 1.125f, 0);
        hall.AddChild(trophy);

        var spot = new SpotLight3D
        {
            Name = "TrophySpot",
            Position = new Vector3(0, 3.45f, 0),
            Rotation = new Vector3(-Mathf.Pi / 2, 0, 0),
            LightColor = new Color("ffdf85"),
            LightEnergy = 2.8f,
            SpotRange = 5.5f,
            SpotAngle = 48f,
            ShadowEnabled = true
        };
        hall.AddChild(spot);
        hall.AddChild(new OmniLight3D { Position = new Vector3(-2.6f, 2.9f, 0), LightColor = new Color("ffe4a8"), LightEnergy = 1.5f, OmniRange = 9.5f });
        hall.AddChild(new OmniLight3D { Position = new Vector3(2.8f, 2.9f, 0), LightColor = new Color("ffe4a8"), LightEnergy = 1.3f, OmniRange = 9.5f });

        Trophy = new TrophyInteractable(podiumBody, trophy, spot);
        _lookup[podiumBody] = (InteractKind.TrophyPodium, Trophy);
    }

    private DispenserInteractable BuildDispenser(Node3D roomNode, RoomId roomId, string tag, Vector3 pos, float cooldown)
    {
        var holder = new Node3D { Name = $"Dispenser_{tag}", Position = pos };
        roomNode.AddChild(holder);
        var model = _dispenserScene.Instantiate<Node3D>();
        holder.AddChild(model);

        MeshInstance3D? orb = null;
        foreach (var child in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (child is MeshInstance3D m && m.Name.ToString().Contains("Orb", StringComparison.OrdinalIgnoreCase))
            { orb = m; break; }
        }

        // Collider on Layer 1 (solid prop) + Layer 4 (Interactable) = 9.
        var body = new StaticBody3D { Name = $"DispenserBody_{tag}", CollisionLayer = 9, CollisionMask = 0 };
        holder.AddChild(body);
        body.AddChild(new CollisionShape3D { Position = new Vector3(0, 0.62f, 0), Shape = new CylinderShape3D { Radius = 0.30f, Height = 1.24f } });

        var light = new OmniLight3D { Position = new Vector3(0, 1.12f, 0), LightColor = new Color("4af0d8"), LightEnergy = 1.1f, OmniRange = 2.8f };
        holder.AddChild(light);
        var label = new Label3D
        {
            Text = "SKILL SIAP",
            Position = new Vector3(0, 1.42f, 0),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 40,
            PixelSize = 0.0022f,
            Modulate = new Color("8cfce9"),
            OutlineSize = 6
        };
        holder.AddChild(label);

        var interactable = new DispenserInteractable(roomId, cooldown, body, orb, light, label);
        _lookup[body] = (InteractKind.Dispenser, interactable);
        return interactable;
    }

    private SwitchInteractable BuildLightSwitch(
        Node3D roomNode, RoomId roomId, Vector3 pos, SpotLight3D spot, OmniLight3D key, float brightSpot, float brightKey)
    {
        var root = new Node3D { Name = "LightSwitch", Position = pos };
        roomNode.AddChild(root);
        var plateMat = Paint("daa44b", 0.55f, 0.30f);
        var darkMat = Paint("182829", 0f, 0.6f);
        var ledPaint = Paint("5cffae", 0f, 0.2f, "5cffae", 2.0f);

        Box(root, Vector3.Zero, new Vector3(0.22f, 0.30f, 0.04f), plateMat);
        Box(root, new Vector3(0, 0, 0.025f), new Vector3(0.15f, 0.22f, 0.02f), darkMat);
        var knob = Box(root, new Vector3(0, -0.02f, 0.042f), new Vector3(0.06f, 0.11f, 0.03f), plateMat);
        Box(root, new Vector3(0, 0.08f, 0.038f), new Vector3(0.05f, 0.03f, 0.015f), ledPaint);
        root.AddChild(new Label3D
        {
            Text = "SAKLAR LAMPU",
            Position = new Vector3(0, 0.24f, 0.03f),
            FontSize = 36,
            PixelSize = 0.0020f,
            Modulate = new Color("ffe6ad"),
            OutlineSize = 4
        });

        var body = new StaticBody3D { Name = "SwitchBody", CollisionLayer = 8, CollisionMask = 0 };
        root.AddChild(body);
        body.AddChild(new CollisionShape3D { Position = new Vector3(0, 0, 0.04f), Shape = new BoxShape3D { Size = new Vector3(0.32f, 0.42f, 0.14f) } });

        var sw = new SwitchInteractable(
            roomId, body, spot, key, knob, ledPaint,
            brightSpot, brightSpot * 0.42f, brightKey, brightKey * 0.38f);
        _lookup[body] = (InteractKind.LightSwitch, sw);
        return sw;
    }

    private void BuildCueRack(Node3D roomNode, Vector3 pos, float yaw)
    {
        var rack = new Node3D { Name = "CueRack", Position = pos, Rotation = new Vector3(0, yaw, 0) };
        roomNode.AddChild(rack);
        var timber = Paint("573121");
        var brass = Paint("dca35c", 0.44f, 0.34f);
        var teal = Paint("184943");
        Box(rack, Vector3.Zero, new Vector3(1.85f, 1.02f, 0.06f), timber);
        Box(rack, new Vector3(0, 0, 0.035f), new Vector3(1.78f, 0.94f, 0.02f), brass);
        Box(rack, new Vector3(0, 0, 0.048f), new Vector3(1.74f, 0.90f, 0.014f), teal);
        for (int i = 0; i < 4; i++)
        {
            int side = i % 2 == 0 ? 1 : -1;
            float y = 0.18f * (i - 1.5f);
            var cue = _cueScene.Instantiate<Node3D>();
            cue.Position = new Vector3(0.735f * side, y, 0.088f);
            if (side < 0) cue.RotateY(Mathf.Pi);
            rack.AddChild(cue);
        }
    }

    private void StyleBilliardTable(Node3D set)
    {
        var felt = new ShaderMaterial { Shader = _baizeShader };
        var walnut = new ShaderMaterial { Shader = _woodShader };
        walnut.SetShaderParameter("stain", new Color("7e4329"));
        walnut.SetShaderParameter("flooring", false);
        var cushion = Paint("075740", 0f, 0.91f);
        foreach (var item in set.GetNode<Node3D>("Table").FindChildren("*", "MeshInstance3D", true, false))
        {
            var mesh = (MeshInstance3D)item;
            switch (mesh.Name.ToString())
            {
                case "Kain": mesh.MaterialOverride = felt; break;
                case "Bingkai": case "Kaki": mesh.MaterialOverride = walnut; break;
                case "Bantalan": mesh.MaterialOverride = cushion; break;
            }
        }
    }
}
