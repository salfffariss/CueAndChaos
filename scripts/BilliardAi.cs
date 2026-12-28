using Godot;
using System;
using System.Collections.Generic;

namespace CueAndChaos;

public enum AiTier { Novice, Intermediate, Champion }

public readonly record struct AiShotPlan(Vector2 Direction, float Power, Vector2? PlaceWhite = null);

// Selects billiard shots for the 3 rival difficulty tiers using the exact same table physics & rules.
public static class BilliardAi
{
    private static float AngleErrorDeg(AiTier tier) => tier switch
    {
        AiTier.Novice => 4.8f,
        AiTier.Intermediate => 2.0f,
        _ => 0.85f
    };

    private static float PowerJitter(AiTier tier) => tier switch
    {
        AiTier.Novice => 0.11f,
        AiTier.Intermediate => 0.06f,
        _ => 0.03f
    };

    public static float SkillUseChance(AiTier tier) => tier switch
    {
        AiTier.Novice => 0f,
        AiTier.Intermediate => 0.45f,
        _ => 0.78f
    };

    public static Vector2 ChooseBallInHandSpot(TablePhysics table, Random? rng = null)
    {
        var target = table.Balls.Find(b => b.Id == table.Target && b.InPlay);
        if (target == null) return new Vector2(-.66f, 0);

        Vector2 bestSpot = new(-.66f, 0);
        float bestScore = float.NegativeInfinity;
        foreach (var pocket in TablePhysics.Pockets)
        {
            var toPocket = (pocket - target.Position).Normalized();
            var ghost = target.Position - toPocket * TablePhysics.Diameter;
            foreach (float dist in new[] { .28f, .42f, .56f, .20f })
            {
                var candidate = ghost - toPocket * dist;
                if (!table.CanPlace(candidate)) continue;
                if (!PathClear(table, target.Position, pocket, target.Id, 0)) continue;
                if (!PathClear(table, candidate, ghost, 0, target.Id)) continue;
                float score = 2.0f - candidate.DistanceTo(pocket) * .5f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestSpot = candidate;
                }
            }
        }
        if (bestScore > float.NegativeInfinity) return bestSpot;

        for (float x = -.90f; x <= .90f; x += .18f)
        for (float y = -.40f; y <= .40f; y += .16f)
        {
            var pt = new Vector2(x, y);
            if (table.CanPlace(pt)) return pt;
        }
        return new Vector2(-.66f, 0);
    }

    public static AiShotPlan PlanShot(
        TablePhysics table, NineBallRules rules, AiTier tier, bool fogActive, Random? rng = null)
    {
        var random = rng ?? Random.Shared;
        Vector2? place = null;
        var whitePos = table.White.Position;
        if (!table.White.InPlay || rules.BallInHand)
        {
            var spot = ChooseBallInHandSpot(table, random);
            place = spot;
            whitePos = spot;
        }

        var target = table.Balls.Find(b => b.Id == table.Target && b.InPlay);
        if (target == null) return new AiShotPlan(Vector2.Right, .45f, place);

        Vector2 baseDir;
        float basePower;

        if (rules.CurrentShotKind == ShotKind.Break)
        {
            baseDir = (target.Position - whitePos).Normalized();
            basePower = tier == AiTier.Champion ? .98f : .92f;
        }
        else if (TryBestDirectPot(table, whitePos, target, out var potDir, out float potPower))
        {
            baseDir = potDir;
            basePower = potPower;
        }
        else if (tier != AiTier.Novice && TryCombinationToNine(table, whitePos, target, out var comboDir, out float comboPower))
        {
            baseDir = comboDir;
            basePower = comboPower;
        }
        else if (TryBestDirectHit(table, whitePos, target, out var hitDir, out float hitPower))
        {
            baseDir = hitDir;
            basePower = hitPower;
        }
        else
        {
            // Bank toward target via top or bottom rail when direct line is blocked.
            baseDir = TryBankToTarget(table, whitePos, target, out var bankDir)
                ? bankDir
                : (target.Position - whitePos).Normalized();
            basePower = .66f;
        }

        float errorDeg = AngleErrorDeg(tier) + (fogActive ? 5.5f : 0f);
        float noiseRad = Mathf.DegToRad((float)(random.NextDouble() * 2 - 1) * errorDeg);
        float powerNoise = (float)(random.NextDouble() * 2 - 1) * PowerJitter(tier);
        return new AiShotPlan(baseDir.Rotated(noiseRad).Normalized(), Mathf.Clamp(basePower + powerNoise, .24f, 1f), place);
    }

    public static DecisionAction DecideTableOption(TablePhysics table, AiTier tier)
    {
        var target = table.Balls.Find(b => b.Id == table.Target && b.InPlay);
        if (target != null && TryBestDirectPot(table, table.White.Position, target, out _, out _))
            return DecisionAction.AcceptTable;
        return tier == AiTier.Novice ? DecisionAction.AcceptTable : DecisionAction.PassBack;
    }

    private static bool TryBestDirectPot(
        TablePhysics table, Vector2 whitePos, TablePhysics.Ball target, out Vector2 dir, out float power)
    {
        dir = Vector2.Right;
        power = .55f;
        float best = float.NegativeInfinity;
        foreach (var pocket in TablePhysics.Pockets)
        {
            var toPocket = pocket - target.Position;
            float objDist = toPocket.Length();
            if (objDist < .02f) continue;
            var objDir = toPocket / objDist;
            var ghost = target.Position - objDir * TablePhysics.Diameter;
            var toGhost = ghost - whitePos;
            float cueDist = toGhost.Length();
            if (cueDist < .02f) continue;
            var aimDir = toGhost / cueDist;
            float align = aimDir.Dot(objDir);
            if (align < .26f) continue;
            if (!PathClear(table, whitePos, ghost, 0, target.Id)) continue;
            if (!PathClear(table, target.Position, pocket, target.Id, 0)) continue;
            float sideBonus = Mathf.Abs(pocket.X) < .05f ? .05f : 0f;
            float score = align * 2.2f - (cueDist + objDist) * .45f + sideBonus;
            if (score > best)
            {
                best = score;
                dir = aimDir;
                power = Mathf.Clamp(.32f + (cueDist + objDist) * .20f + (1f - align) * .22f, .34f, .82f);
            }
        }
        return best > float.NegativeInfinity;
    }

    private static bool TryCombinationToNine(
        TablePhysics table, Vector2 whitePos, TablePhysics.Ball target, out Vector2 dir, out float power)
    {
        dir = Vector2.Right;
        power = .6f;
        if (target.Id == 9) return false;
        var nine = table.Balls.Find(b => b.Id == 9 && b.InPlay);
        if (nine == null) return false;
        foreach (var pocket in TablePhysics.Pockets)
        {
            var nineToPocket = (pocket - nine.Position).Normalized();
            var nineGhost = nine.Position - nineToPocket * TablePhysics.Diameter;
            var targetToNine = (nineGhost - target.Position).Normalized();
            if (targetToNine.Dot(nineToPocket) < .55f) continue;
            var cueGhost = target.Position - targetToNine * TablePhysics.Diameter;
            var cueDir = (cueGhost - whitePos).Normalized();
            if (cueDir.Dot(targetToNine) < .50f) continue;
            if (!PathClear(table, whitePos, cueGhost, 0, target.Id)) continue;
            if (!PathClear(table, target.Position, nineGhost, target.Id, 9)) continue;
            if (!PathClear(table, nine.Position, pocket, 9, 0)) continue;
            dir = cueDir;
            power = .62f;
            return true;
        }
        return false;
    }

    private static bool TryBestDirectHit(
        TablePhysics table, Vector2 whitePos, TablePhysics.Ball target, out Vector2 dir, out float power)
    {
        dir = (target.Position - whitePos).Normalized();
        power = .58f;
        if (PathClear(table, whitePos, target.Position, 0, target.Id)) return true;
        foreach (float offset in new[] { -.022f, .022f, -.038f, .038f })
        {
            var perp = new Vector2(-dir.Y, dir.X);
            var aimPt = target.Position + perp * offset;
            if (PathClear(table, whitePos, aimPt, 0, target.Id))
            {
                dir = (aimPt - whitePos).Normalized();
                return true;
            }
        }
        return false;
    }

    private static bool TryBankToTarget(TablePhysics table, Vector2 whitePos, TablePhysics.Ball target, out Vector2 dir)
    {
        var mirrors = new[]
        {
            new Vector2(target.Position.X, -1.1f + TablePhysics.Diameter - target.Position.Y),
            new Vector2(target.Position.X,  1.1f - TablePhysics.Diameter - target.Position.Y),
            new Vector2(-2.2f + TablePhysics.Diameter - target.Position.X, target.Position.Y),
            new Vector2( 2.2f - TablePhysics.Diameter - target.Position.X, target.Position.Y)
        };
        foreach (var mirror in mirrors)
        {
            var candidate = (mirror - whitePos).Normalized();
            if (PathClear(table, whitePos, whitePos + candidate * .55f, 0, target.Id))
            {
                dir = candidate;
                return true;
            }
        }
        dir = (target.Position - whitePos).Normalized();
        return false;
    }

    private static bool PathClear(TablePhysics table, Vector2 from, Vector2 to, int ignoreA, int ignoreB)
    {
        var delta = to - from;
        float len = delta.Length();
        if (len < .005f) return true;
        var unit = delta / len;
        foreach (var b in table.Balls)
        {
            if (!b.InPlay || b.Id == ignoreA || b.Id == ignoreB) continue;
            var offset = b.Position - from;
            float along = offset.Dot(unit);
            if (along <= 0 || along >= len) continue;
            float side = Mathf.Abs(unit.Cross(offset));
            if (side < TablePhysics.Diameter * 1.03f) return false;
        }
        return true;
    }
}
