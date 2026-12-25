using Godot;
using System;
using System.Linq;

namespace CueAndChaos.Tests;

public partial class CheckPhysics : Node
{
    private static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    private static void Settle(TablePhysics t)
    {
        // Twice the kinetic energy per mass, including solid-sphere rotation.
        float energy = t.White.Velocity.LengthSquared();
        for (int i = 0; i < 12 * TablePhysics.StepsPerSecond && t.Moving; i++)
        {
            t.Step();
            float next = 0;
            foreach (var ball in t.Balls)
            {
                next += ball.Velocity.LengthSquared() + .4f * ball.Roll.LengthSquared();
                Check(ball.Spin.IsNormalized(), "Putaran tidak valid");
                Check(ball.Position.IsFinite() && Mathf.Abs(ball.Position.X) < 1.14f &&
                    Mathf.Abs(ball.Position.Y) < .60f, $"Bola {ball.Id} keluar meja di {ball.Position}");
            }
            Check(next <= energy + .00002f, "Energi kinetik bertambah");
            energy = next;
        }
        Check(energy == 0, "Masih ada putaran setelah berhenti");
        Check(!t.Moving, "Bola belum berhenti.");
        Check(t.Last.Potted.Count == t.Last.Potted.Distinct().Count(), "Pocket tercatat ganda.");
    }

    private static void Tests()
    {
        var t = new TablePhysics();
        Check(t.Balls.Select(b => b.Id).SequenceEqual(new[] { 0, 1, 2, 3, 9 }), "Tutorial");
        Check(t.Trace(Vector2.Right).Hit?.Id == 1, "Prediksi 1");
        Check(t.Strike(Vector2.Right, .52f), "Pukulan pertama");
        Check(!t.Strike(Vector2.Up, 1), "Pukulan ganda");
        Settle(t);
        Check(t.Last.FirstContact == 1 && t.Last.Target == 1, "Kontak pertama");
        Check(t.Shots == 1 && t.Balls[1].Position.X > -.2f, "Transfer momentum");
        t.Reset(false);
        t.White.Position = new(-.4f, 0);
        t.Strike(Vector2.Down, .30f);
        Settle(t);
        Check(t.Last.RailContacts.Contains(0) && t.Last.FirstContact == 0 &&
              !t.Last.RailAfterContact && t.White.Position.Y < .49f, "Pantulan sebelum kontak");

        foreach (var hole in TablePhysics.Pockets)
        {
            t.Reset(false);
            Vector2 axis = hole.Normalized();
            t.White.Position = hole - axis * .37f;
            t.Balls[1].Position = hole - axis * .19f;
            t.Balls.RemoveRange(2, 3);
            t.Strike(axis, .38f);
            Settle(t);
            Check(t.Last.Potted.SequenceEqual(new[] { 1 }) && t.Target == 0, $"Lubang {hole}");
        }

        t.Reset(false);
        t.White.Position = Vector2.Zero;
        t.Strike(Vector2.Up, .5f);
        Settle(t);
        Check(t.Last.Scratch && !t.White.InPlay && !t.Strike(Vector2.Right, .5f), "Scratch");
        Check(!t.PlaceWhite(t.Balls[1].Position) && !t.PlaceWhite(new(2,0)) &&
              !t.PlaceWhite(new(0,.52f)) && t.PlaceWhite(new(-.66f,0)), "Ball in hand");

        for (int i = 0; i < 64; i++)
        {
            t.Reset(true, i);
            Check(t.Balls.Count == 10 && t.Balls.Select(b => b.Id).Distinct().Count() == 10 &&
                  t.Balls[1].Id == 1 && t.Balls[5].Id == 9 &&
                  t.Balls[5].Position.IsEqualApprox(new(TablePhysics.FootSpot, 0)), "Susunan berlian");
            t.Strike(Vector2.Right.Rotated(i == 0 ? 0 : i * .0973f), 1);
            Settle(t);
            if (i == 0) Check(t.Last.FirstContact == 1 && t.Last.RailAfterContact, "Break");
        }
        GD.Print("CNC | Fisika OK | Tutorial, 6 pocket, scratch, pantulan, 64 pukulan penuh");
    }

    public override void _Ready()
    {
        try { Tests(); GetTree().Quit(); }
        catch (Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(1); }
    }
}
