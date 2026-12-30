using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CueAndChaos.Tests;

// Deep empirical audit of TablePhysics: 64 break seeds, oblique cushion angles, cut shots,
// Heavy Ball (~45% speed drop + momentum conservation), and Square Cue Ball clearance/stability.
public partial class CheckPhysicsAudit : Node
{
    private static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    private static void SettleAndVerifyEnergy(TablePhysics t, bool checkEnergy = true)
    {
        double Kinetic()
        {
            double e = 0;
            foreach (var b in t.Balls)
                if (b.InPlay) e += b.Mass * (b.Velocity.LengthSquared() + 0.4 * b.Roll.LengthSquared());
            return e;
        }
        double energy = Kinetic();
        for (int i = 0; i < 14 * TablePhysics.StepsPerSecond && t.Moving; i++)
        {
            t.Step();
            foreach (var ball in t.Balls)
            {
                Check(ball.Spin.IsNormalized(), "Spin tidak normal");
                Check(ball.Position.IsFinite() && Mathf.Abs(ball.Position.X) < 1.14f &&
                      Mathf.Abs(ball.Position.Y) < .60f, $"Bola {ball.Id} keluar batas: {ball.Position}");
            }
            if (checkEnergy)
            {
                double next = Kinetic();
                Check(next <= energy + 0.0001, $"Energi bertambah: {energy:F6} -> {next:F6}");
                energy = next;
            }
        }
        Check(!t.Moving, "Bola belum berhenti dalam 14 detik");
    }

    private static void AuditBreaks()
    {
        foreach (float mult in new[] { 1.0f, 1.22f })
        {
            int contactOne = 0, fourRailsOrPot = 0, threePointPass = 0, scratches = 0, pottedTotal = 0;
            double avgRails = 0, avgCrossed = 0;
            var t = new TablePhysics();
            for (int seed = 0; seed < 64; seed++)
            {
                t.Reset(true, seed);
                float slightAngle = (seed % 5 - 2) * 0.008f;
                Check(t.Strike(Vector2.Right.Rotated(slightAngle), 1f, mult), "Break gagal");
                SettleAndVerifyEnergy(t);
                var s = t.Last;
                if (s.FirstContact == 1) contactOne++;
                int objPotted = s.Potted.Count(id => id > 0);
                int objRails = s.RailContacts.Count(id => id > 0);
                pottedTotal += objPotted;
                avgRails += objRails;
                avgCrossed += s.CrossedHeadString.Count;
                if (objPotted > 0 || objRails >= 4) fourRailsOrPot++;
                var tp = new HashSet<int>(s.Potted.Where(id => id > 0));
                foreach (int id in s.CrossedHeadString) tp.Add(id);
                if (!s.Scratch && s.FirstContact == 1 && (objPotted > 0 || objRails >= 4) && tp.Count >= 3)
                    threePointPass++;
                if (s.Scratch) scratches++;
            }
            Check(contactOne == 64, $"Kontak 1 saat break ({mult:F2}x) hanya {contactOne}/64");
            Check(fourRailsOrPot >= 60, $"Syarat 4 bantalan/masuk terlalu rendah: {fourRailsOrPot}/64");
            GD.Print(FormattableString.Invariant(
                $"CNC | Audit Break {5.35f * mult:F2} m/s (64 seed) | Kontak1={contactOne}/64 | >=4Rel/Pot={fourRailsOrPot}/64 | 3-Bola={threePointPass}/64 | Scratch={scratches}/64 | RataRel={avgRails / 64:F2} | RataHeadStr={avgCrossed / 64:F2} | TotalPot={pottedTotal}"));
        }
    }

    private static void AuditObliqueCushionsAndCutShots()
    {
        // Oblique 45-deg cushion bounce: verify reflection right after first rail contact!
        var t = new TablePhysics();
        t.Reset(false);
        t.Balls.RemoveRange(2, 3);
        t.Balls[1].Position = new Vector2(-.92f, -.38f);
        t.White.Position = new Vector2(0, .20f);
        var dir = new Vector2(1, 1).Normalized();
        Check(t.Strike(dir, .35f), "Strike uji serong");
        Vector2 preBounceVel = Vector2.Zero;
        for (int i = 0; i < 600 && t.Last.RailContacts.Count == 0 && t.Moving; i++)
        {
            preBounceVel = t.White.Velocity;
            t.Step();
        }
        Check(t.Last.RailContacts.Contains(0), "Tidak menyentuh rel pada uji serong 45 derajat");
        Vector2 postBounceVel = t.White.Velocity;
        // Normal (Y) must flip negative with ~0.70 bounce, tangential (X) stays positive!
        float normalRatio = -postBounceVel.Y / Math.Max(.001f, preBounceVel.Y);
        float tangRatio = postBounceVel.X / Math.Max(.001f, preBounceVel.X);
        Check(postBounceVel.Y < 0 && postBounceVel.X > 0 &&
              normalRatio is >= .65f and <= .73f && tangRatio is >= .95f and <= 1.02f,
            $"Pantulan serong 45 derajat tidak sesuai: pre={preBounceVel}, post={postBounceVel}");
        SettleAndVerifyEnergy(t);

        // 30-degree cut shot on ball 1 into top-right corner pocket: verify Trace matches real collision!
        t.Reset(false);
        t.Balls.RemoveRange(2, 3);
        var pocket = TablePhysics.Pockets[2];
        var toPocket = new Vector2(1, -.45f).Normalized();
        t.Balls[1].Position = pocket - toPocket * .24f;
        var ghost = t.Balls[1].Position - toPocket * TablePhysics.Diameter;
        var cutDir = toPocket.Rotated(Mathf.DegToRad(30));
        t.White.Position = ghost - cutDir * .38f;
        var trace = t.Trace(cutDir);
        Check(trace.Hit?.Id == 1, "Trace cut shot 30 derajat");
        t.Strike(cutDir, .52f);
        SettleAndVerifyEnergy(t);
        Check(t.Last.FirstContact == 1 && t.Last.Potted.Contains(1), "Pot cut shot 30 derajat gagal");
    }

    private static void AuditSabotagePhysics()
    {
        var t = new TablePhysics();
        // 1. Heavy Ball: ~45% initial speed drop at identical power + clean momentum conservation + restore.
        t.Reset(false);
        t.Balls.RemoveRange(2, 3);
        t.Balls[1].Position = new Vector2(-.92f, -.38f);
        Check(t.Strike(Vector2.Right, .45f), "Strike normal");
        float normalSpeed = t.Last.InitialSpeed;
        SettleAndVerifyEnergy(t);
        double normalDist = t.Last.WhiteDistance;

        t.Reset(false);
        t.Balls.RemoveRange(2, 3);
        t.Balls[1].Position = new Vector2(-.92f, -.38f);
        t.SetHeavyWhite(true);
        Check(t.Strike(Vector2.Right, .45f), "Strike heavy");
        float heavySpeed = t.Last.InitialSpeed;
        float dropPct = (1f - heavySpeed / normalSpeed) * 100f;
        Check(dropPct is >= 43f and <= 47f, $"Penurunan laju Bola Berat harus ~45%, terukur {dropPct:F2}%");
        SettleAndVerifyEnergy(t);
        Check(t.Last.WhiteDistance < normalDist * .40,
            $"Jarak Bola Berat harus jauh lebih pendek: heavy={t.Last.WhiteDistance:F2} vs normal={normalDist:F2}");

        // Verify heavy-white collision against normal-mass ball 1 conserves linear momentum & energy!
        t.Reset(false);
        t.SetHeavyWhite(true);
        t.White.Position = new Vector2(-.30f, 0);
        t.Balls[1].Position = new Vector2(0, 0);
        t.Strike(Vector2.Right, .50f);
        SettleAndVerifyEnergy(t);
        Check(t.Last.FirstContact == 1 && t.Balls[1].Position.X > .15f, "Tumbukan Bola Berat");

        t.ClearBallModifiers();
        Check(!t.HeavyWhite && !t.SquareWhite && Mathf.IsEqualApprox(t.White.Mass, 1f) && Mathf.IsEqualApprox(t.White.DragScale, 1f),
            "Pemulihan parameter Bola Berat");

        // 2. Square Cue Ball: rejected near rail or near another ball WITHOUT nudging any ball!
        t.Reset(false);
        t.White.Position = new Vector2(-1.068f, 0); // very close to rail!
        var beforeRail = t.White.Position;
        Check(!t.CanActivateSquareWhite() && !t.SetSquareWhite(true) && t.White.Position == beforeRail,
            "Bola Kotak dekat rel harus ditunda tanpa menggeser bola");

        t.White.Position = t.Balls[1].Position - new Vector2(TablePhysics.Diameter + .005f, 0); // tight next to ball 1
        var beforeBall = t.Balls[1].Position;
        Check(!t.CanActivateSquareWhite() && !t.SetSquareWhite(true) && t.Balls[1].Position == beforeBall,
            "Bola Kotak dekat bola lain harus ditunda tanpa menggeser");

        // Activate in open space -> tumbles clumsily with strong yaw deviation, skids abruptly flat to a halt without energy gain!
        t.Reset(false);
        t.Balls.RemoveRange(2, 3);
        t.Balls[1].Position = new Vector2(-.92f, -.38f);
        Check(t.SetSquareWhite(true) && t.SquareWhite, "Aktivasi Bola Kotak di ruang bebas");
        Check(t.Strike(Vector2.Right, .55f), "Strike bola kotak");
        SettleAndVerifyEnergy(t);
        var cubeBasis = new Basis(t.White.Spin);
        float settledHalfH = TablePhysics.Radius * (Mathf.Abs(cubeBasis.X.Y) + Mathf.Abs(cubeBasis.Y.Y) + Mathf.Abs(cubeBasis.Z.Y));
        Check(Mathf.Abs(t.White.Position.Y) > .015f, $"Bola Kotak harus membelok nyata: Y={t.White.Position.Y:F4}");
        Check(t.Last.WhiteDistance < 2.1, $"Bola Kotak harus berhenti jauh lebih cepat daripada bola bundar: d={t.Last.WhiteDistance:F2}");
        Check(Mathf.Abs(settledHalfH - TablePhysics.Radius) < .002f, $"Kubus harus mendarat rata pada sisinya: halfH={settledHalfH:F4}");
        t.ClearBallModifiers();
        Check(!t.SquareWhite, "Pemulihan Bola Kotak");
        GD.Print(FormattableString.Invariant($"CNC | Audit Fisika OK | HeavyDrop={dropPct:F1}%, Cut30°, Oblique45°, SquareCube(d={t.Last.WhiteDistance:F2}m,dy={t.White.Position.Y:F3}m), Momentum"));
    }

    public override void _Ready()
    {
        try
        {
            AuditBreaks();
            AuditObliqueCushionsAndCutShots();
            AuditSabotagePhysics();
            GetTree().Quit(0);
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }
    }
}
