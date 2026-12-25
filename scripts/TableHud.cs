using Godot;
using System;
using System.Collections.Generic;

namespace CueAndChaos;

// The overlay projects the same contact point that the table uses for its first collision.
public partial class TableHud : Control
{
    public Main Game { get; set; } = null!;
    private static readonly Color Ink = new("0a2323");
    private static readonly Color Panel = new("082223f6");
    private static readonly Color Ivory = new("fff8e7");
    private static readonly Color Pale = new("bcdbd1");
    private static readonly Color Gold = new("ffcc72");
    private static readonly Color Line = new("54706a");
    private Font _font = null!;
    private Font _bold = null!;
    private float W => Size.X;
    private float H => Size.Y;
    private TablePhysics Table => Game.Table;
    private Camera3D Camera => Game.Camera;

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

    private Vector2 Screen(Vector2 point) => Camera.UnprojectPosition(TableView.Centre(point));
    private float BallRadius(Vector2 point)
    {
        Vector3 position = TableView.Centre(point);
        return Camera.UnprojectPosition(position + Camera.GlobalBasis.X * TablePhysics.Radius)
            .DistanceTo(Camera.UnprojectPosition(position));
    }

    private void Numbers()
    {
        foreach (var b in Table.Balls)
        {
            if (!b.InPlay || b.Id == 0 || b.Velocity.Length() > .25f) continue;
            Vector3 world = TableView.Centre(b.Position);
            if (Camera.IsPositionBehind(world)) continue;
            var p = Screen(b.Position);
            float r = BallRadius(b.Position);
            if (r < 5 || p.X < 0 || p.X >= W || p.Y < 0 || p.Y >= H) continue;
            // Keep back-row numbers off the nearer spheres in a low camera.
            bool hidden = false;
            foreach (var near in Table.Balls)
            {
                if (near == b || !near.InPlay || Camera.IsPositionBehind(TableView.Centre(near.Position))) continue;
                if (Camera.GlobalPosition.DistanceSquaredTo(TableView.Centre(near.Position)) >=
                    Camera.GlobalPosition.DistanceSquaredTo(world)) continue;
                if (Screen(near.Position).DistanceTo(p) < BallRadius(near.Position) + r * .4f)
                { hidden = true; break; }
            }
            if (hidden) continue;
            int fontSize = Mathf.Clamp(Mathf.RoundToInt(r * 1.06f), 8, 24);
            DrawCircle(p, Math.Min(16.5f, Math.Max(r * .58f, fontSize * .59f)), Ivory, true, -1, true);
            Text(b.Id.ToString(), p.X, p.Y, fontSize, Ink, true, true);
        }
    }

    private void Guide()
    {
        var (end, hit) = Table.Trace(Game.Direction);
        var cue = Table.White.Position;
        float length = end.DistanceTo(cue);
        Color guide = hit != null && hit.Id != Table.Target ? new Color("ffa384") : Ivory;
        var cueScreen = Screen(cue);
        float minDistance = BallRadius(cue) + 2;
        for (float d = .044f; d < length - TablePhysics.Radius; d += .032f)
        {
            var pos = cue + Game.Direction * d;
            var projected = Screen(pos);
            if (projected.DistanceTo(cueScreen) > minDistance)
                DrawCircle(projected, Mathf.Clamp(BallRadius(pos) * .12f, 1.45f, 3), guide, true, -1, true);
        }
        float r = BallRadius(end);
        var ghost = Screen(end);
        if (hit == null)
        {
            DrawArc(ghost, r, 0, Mathf.Tau, 64, guide, 1.65f, true);
            return;
        }
        var hitPos = Screen(hit.Position);
        float hitRadius = BallRadius(hit.Position);
        Vector2 previous = ghost + Vector2.Right * r;
        for (int i = 1; i <= 48; i++)
        {
            Vector2 next = ghost + Vector2.FromAngle(i * Mathf.Tau / 48) * r;
            if (next.DistanceTo(hitPos) >= hitRadius && previous.DistanceTo(hitPos) >= hitRadius)
                DrawLine(previous, next, guide, 1.65f, true);
            previous = next;
        }
        var direction = (hit.Position - end).Normalized();
        var tip = hit.Position + direction * .157f;
        if (Mathf.Abs(tip.X) < 1.11f && Mathf.Abs(tip.Y) < .56f)
        {
            var finish = Screen(tip);
            if (finish.DistanceTo(hitPos) > hitRadius + 3)
                DrawLine(hitPos + hitPos.DirectionTo(finish) * (hitRadius + 2), finish, Gold, 2, true);
        }
    }

    private void Header()
    {
        const int y = 18;
        Plate(22, y, 227, 57, Panel);
        DrawRect(new Rect2(22, y+9, 3, 39), Gold);
        // Crossed cues and a ball distinguish the room emblem from the numbered target.
        var badge = new Vector2(54, y+28);
        DrawArc(badge, 18, 0, Mathf.Tau, 56, Gold, 1.2f, true);
        foreach (int s in new[] { -1,1 })
        {
            DrawLine(badge+new Vector2(-9*s,9),badge+new Vector2(10*s,-9),Ivory,1.5f,true);
            DrawLine(badge+new Vector2(-10*s,10),badge+new Vector2(-4*s,4),Gold,3,true);
        }
        DrawCircle(badge+new Vector2(0,-9),3,Gold,true,-1,true);
        Text("KAFE KLASIK", 84, y+18, 17, Ivory, true);
        Text(Table.FullRack ? "Latihan  /  9-ball" : "Tutorial  /  4 bola", 84, y+39, 14, Gold);

        float w = 299;
        float x = W - w - 22;
        Plate(x, y, w, 57, Panel);
        Text("TARGET", x + 15, y+28, 13, Pale, true);
        if (Table.Target > 0) BallIcon(Table.Target, new Vector2(x+93, y+28), 16);
        else Text("–", x+93, y+28, 18, Ivory, true, true);
        DrawLine(new(x+125, y+11),new(x+125, y+46), Line);
        Text("SISA", x+162, y+14, 11, Pale, true, true);
        Text(Table.Remaining.ToString(), x+162, y+35, 19, Ivory, true, true);
        DrawLine(new(x+199, y+11),new(x+199, y+46), Line);
        Text("PUKULAN", x+248, y+14, 11, Pale, true, true);
        Text(Table.Shots.ToString("00"), x+248, y+35, 19, Ivory, true, true);
    }

    private void Controls(params (string key,string label)[] items)
    {
        float width = 12;
        foreach (var (key,label) in items)
            width += Width(key,13,true) + Width(label,15) + 45;
        float x = (W - width) * .5f;
        float y = H - 37;
        Plate(x, y - 23, width, 46, Panel);
        x += 16;
        foreach (var (key,label) in items)
        {
            float kw = Width(key,13,true) + 15;
            Plate(x,y-12,kw,24,Gold,3);
            Text(key,x + kw/2,y-1,13,Ink,true,true);
            Text(label,x+kw+8,y-1,15,Ivory);
            x += kw + Width(label,15) + 30;
        }
    }

    private void Message(string label)
    {
        float w = Width(label,16,true) + 42;
        Plate((W-w)/2,24,w,42,Panel);
        Text(label, W/2,44,16,Gold,true,true);
    }

    private void Charge()
    {
        float x = W - 100, y = H/2 - 125;
        Plate(x,y,78,250,Panel);
        Text("DAYA", x+39,y+21,13,Pale,true,true);
        for (int i=0;i<22;i++)
        {
            bool filled = i < Game.Power * 22;
            DrawRect(new Rect2(x+21, y+201-i*7.8f,36,5.4f), filled ?
                Gold.Lerp(new Color("fc854a"),i/24f) : new Color("30514e"));
        }
        Text($"{Game.Power * 100:0}%",x+39,y+227,16,Ivory,true,true);
    }

    public override void _Draw()
    {
        if (Game.Aiming) Guide();
        Numbers();
        Header();
        if (Game.Paused)
        {
            DrawRect(new Rect2(Vector2.Zero,Size), new Color("041617ac"));
            Plate(W/2-229,H/2-65,458,130,Panel,12);
            Text("Latihan dijeda", W/2,H/2-21,29,Ivory,true,true);
            Text("Esc   Lanjutkan      R   Ulangi      Q   Keluar", W/2,H/2+23,17,Gold,true,true);
            return;
        }
        if (Game.Aiming)
        {
            Charge();
            if (Game.State is Main.PlayState.Charging or Main.PlayState.Stroke)
                Controls(("KLIK KIRI", "Lepas untuk memukul"), ("KANAN", "Batal"));
            else
                Controls((Game.Top ? "MOUSE" : "MOUSE ↔", "Arah"), ("KLIK KIRI", "Tahan & lepas"),
                    ("KANAN", "Batal"), ("TAB", Game.Top ? "Dari stik" : "Dari atas"));
        }
        else if (Game.State == Main.PlayState.Place)
        {
            Message("Putih masuk");
            Controls(("MOUSE","Geser putih"),("KIRI","Pasang saat hijau"),("R","Ulangi"));
        }
        else if (Game.State == Main.PlayState.Cleared)
        {
            Message("Meja bersih");
            Controls(("R","Latihan lagi"),("1","Tutorial"),("2","9-ball"),("ESC","Jeda"));
        }
        else if (Game.State == Main.PlayState.Rolling)
        {
            Controls(("TAB",Game.Top ? "Perspektif" : "Dari atas"),("ESC","Jeda"));
        }
        else
        {
            if (Game.Feedback.Length > 0) Message(Game.Feedback);
            Controls(("E","Bidik"),("TAB",Game.Top ? "Perspektif" : "Dari atas"),
                (Table.FullRack ? "1" : "2",Table.FullRack ? "Tutorial" : "9-ball"),
                ("R","Ulangi"),("ESC","Jeda"));
        }
    }
}
