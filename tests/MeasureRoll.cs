using Godot;
using System;
using System.Collections.Generic;
using System.IO;

namespace CueAndChaos.Tests;

// Use a fixed rack and count physics ticks, independent of the renderer.
public partial class MeasureRoll : Node
{
    private const int Hz = TablePhysics.StepsPerSecond;
    private readonly List<string> _rows = new() {
        "case,power_pct,initial_m_s,white_m,last_white_s,table_s,white_1s_m_s,white_2s_m_s,white_3s_m_s"
    };

    private static void Near(double actual, double expected, double tolerance, string label)
    {
        if (!double.IsFinite(actual) || Math.Abs(actual - expected) > tolerance)
            throw new InvalidOperationException($"{label} | {actual} vs {expected}");
    }

    private static void CheckFreeRun(bool rolling, double speed, double distance, double duration, float[] samples)
    {
        // Closed-form predictions on flat cloth, independent of the stepping code.
        const double drag = .125, sliding = 1.962;
        double v = rolling ? speed : speed * 5 / 7;
        double slipTime = (speed - v) / sliding;
        double slipDistance = (speed + v) * slipTime / 2;
        Near(distance, slipDistance + v * v / (2 * drag), .0005, "Jarak bebas");
        Near(duration, slipTime + v / drag, 2d / Hz, "Waktu bebas");
        for (int i = 0; i < samples.Length; i++)
            Near(samples[i], Math.Max(0, v - drag * (i + 1 - slipTime)), .0005, $"Laju detik {i+1}");
    }

    private static void CheckCushion()
    {
        var table = new TablePhysics();
        table.Strike(Vector2.Right, .5f);
        table.Balls.RemoveRange(1, 4);
        var white = table.White;
        white.Position = new(.50f, 0);
        white.Roll = white.Velocity = Vector2.Right;
        for (int i = 0; i < Hz && table.Last.RailContacts.Count == 0; i++) table.Step();
        double incoming = Math.Sqrt(1 - 2 * .125 * (1.1 - TablePhysics.Radius - .50));
        Near(white.Velocity.X / incoming, -.70, .001, "Laju saat memantul");
        for (int i = 0; i < Hz && white.Roll != white.Velocity; i++) table.Step();
        Near(white.Velocity.X / incoming, -.50, .001, "Laju setelah selip");
        GD.Print(FormattableString.Invariant($"CNC | Pantulan lurus | {incoming:F4} → {-white.Velocity.X:F4} m/s"));
    }

    private void Measure(string name, float power = 0, float initial = 0)
    {
        var table = new TablePhysics();
        table.Reset(name == "break", 42);
        if (!table.Strike(Vector2.Right, power)) throw new InvalidOperationException(name);
        if (name is "roll" or "center" or "rails") table.Balls.RemoveRange(1, 4);
        var white = table.White;
        if (initial > 0)
        {
            white.Position = new(-.95f, 0);
            white.Velocity = Vector2.Right * initial;
            if (name == "roll") white.Roll = white.Velocity;
        }
        float speed = white.Velocity.Length();
        int ticks = 0, lastWhite = 0;
        double distance = 0;
        float[] samples = new float[3];
        while (table.Moving && ticks < 30 * Hz)
        {
            var from = white.Position;
            table.Step();
            ticks++;
            float step = from.DistanceTo(white.Position);
            distance += step;
            if (step > 0) lastWhite = ticks;
            if (ticks % Hz == 0 && ticks <= 3 * Hz) samples[ticks/Hz - 1] = white.Velocity.Length();
        }
        if (table.Moving || (initial > 0 && table.Last.RailContacts.Count != 0))
            throw new InvalidOperationException($"Uji {name} melewati batas.");
        Near(table.Last.WhiteDistance, distance, .00001, "Jarak pada F3");
        Near(table.Last.WhiteTime, (double)lastWhite / Hz, .00001, "Waktu putih pada F3");
        Near(table.Last.Elapsed, (double)ticks / Hz, .00001, "Total pada F3");
        if (initial > 0) CheckFreeRun(name == "roll", speed, distance, table.Last.Elapsed, samples);
        else Near(table.Last.InitialSpeed, speed, .00001, "Laju pada F3");
        string charge = initial > 0 ? "" : $"{power * 100:0}";
        _rows.Add(FormattableString.Invariant($"{name},{charge},{speed:F4},{distance:F5},{table.Last.WhiteTime:F4},{table.Last.Elapsed:F4},{samples[0]:F4},{samples[1]:F4},{samples[2]:F4}"));
    }

    public override void _Ready()
    {
        try
        {
            CheckCushion();
            foreach (float v in new[] { .25f, .50f, .70f }) Measure("roll", initial: v);
            foreach (float v in new[] { .25f, .50f, .70f }) Measure("center", initial: v);
            foreach (float power in new[] { .25f, .50f, .75f, 1f }) Measure("rails", power);
            Measure("tutorial", .5f);
            Measure("break", 1f);
            foreach (string row in _rows) GD.Print(row);
            string path = OS.GetEnvironment("CNC_MEASURE_CSV");
            if (!string.IsNullOrWhiteSpace(path)) File.WriteAllLines(path, _rows);
            GD.Print("CNC | Pengukuran OK");
            GetTree().Quit();
        }
        catch (Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(1); }
    }
}
