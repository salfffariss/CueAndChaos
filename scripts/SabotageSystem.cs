using System;

namespace CueAndChaos;

public enum SabotageSkill { None, ChalkFog, SquareCue, HeavyBall }

// Manages [Q] sabotage slots, queueing against opponent's next normal shot, and cleanup.
public sealed class SabotageSystem
{
    public const float MaxFogSeconds = 5f;

    private readonly SabotageSkill[] _held = new SabotageSkill[2];
    private readonly SabotageSkill[] _queuedOn = new SabotageSkill[2];

    public SabotageSkill ActiveEffect { get; private set; }
    public Side ActiveTarget { get; private set; }
    public float FogRemaining { get; private set; }
    public bool IsFogVisibleFor(Side side) =>
        ActiveEffect == SabotageSkill.ChalkFog && ActiveTarget == side && FogRemaining > 0f;

    public SabotageSkill Held(Side side) => _held[(int)side];
    public SabotageSkill QueuedOn(Side side) => _queuedOn[(int)side];
    public bool CanPickup(Side side) => _held[(int)side] == SabotageSkill.None;

    public static string Label(SabotageSkill skill) => skill switch
    {
        SabotageSkill.ChalkFog => "Kapur Buram",
        SabotageSkill.SquareCue => "Bola Putih Kotak",
        SabotageSkill.HeavyBall => "Bola Berat",
        _ => "Kosong"
    };

    public SabotageSkill PickupRandom(Side side, bool allowHeavy, Random? rng = null)
    {
        if (!CanPickup(side)) return SabotageSkill.None;
        var random = rng ?? Random.Shared;
        SabotageSkill[] pool = allowHeavy
            ? new[] { SabotageSkill.ChalkFog, SabotageSkill.SquareCue, SabotageSkill.HeavyBall }
            : new[] { SabotageSkill.ChalkFog, SabotageSkill.SquareCue };
        var picked = pool[random.Next(pool.Length)];
        _held[(int)side] = picked;
        return picked;
    }

    public bool Give(Side side, SabotageSkill skill)
    {
        if (skill == SabotageSkill.None || !CanPickup(side)) return false;
        _held[(int)side] = skill;
        return true;
    }

    public bool TryQueue(Side caster, out string notice)
    {
        var skill = _held[(int)caster];
        if (skill == SabotageSkill.None)
        {
            notice = "Slot skill kosong.";
            return false;
        }
        Side target = NineBallRules.Opponent(caster);
        if (_queuedOn[(int)target] != SabotageSkill.None ||
            (ActiveEffect != SabotageSkill.None && ActiveTarget == target))
        {
            notice = "Sasaran sudah memiliki efek aktif.";
            return false;
        }
        _queuedOn[(int)target] = skill;
        _held[(int)caster] = SabotageSkill.None;
        notice = $"{Label(skill)} disiapkan untuk pukulan lawan berikutnya!";
        return true;
    }

    // Applies queued sabotage only on normal shots (skips Lag, Break, and PushOut per GDD).
    public bool ActivateForTurn(Side shooter, ShotKind kind, TablePhysics table, out string notice)
    {
        notice = "";
        if (kind != ShotKind.Normal) return false;
        if (ActiveEffect != SabotageSkill.None) return false;
        var queued = _queuedOn[(int)shooter];
        if (queued == SabotageSkill.None) return false;

        if (queued == SabotageSkill.SquareCue)
        {
            if (!table.SetSquareWhite(true))
            {
                notice = "Bola Putih Kotak ditunda karena ruang sempit.";
                return false;
            }
        }
        else if (queued == SabotageSkill.HeavyBall)
        {
            table.SetHeavyWhite(true);
        }
        else if (queued == SabotageSkill.ChalkFog)
        {
            FogRemaining = MaxFogSeconds;
        }

        _queuedOn[(int)shooter] = SabotageSkill.None;
        ActiveEffect = queued;
        ActiveTarget = shooter;
        notice = $"{Label(queued)} aktif untuk pukulan ini!";
        return true;
    }

    public void AdvanceFog(float dt)
    {
        if (ActiveEffect != SabotageSkill.ChalkFog || FogRemaining <= 0f || dt <= 0f) return;
        FogRemaining = Math.Max(0f, FogRemaining - dt);
    }

    public void ClearActive(TablePhysics table)
    {
        ActiveEffect = SabotageSkill.None;
        FogRemaining = 0f;
        table.ClearBallModifiers();
    }

    public void ResetAll(TablePhysics table)
    {
        _held[0] = _held[1] = SabotageSkill.None;
        _queuedOn[0] = _queuedOn[1] = SabotageSkill.None;
        ClearActive(table);
    }
}
