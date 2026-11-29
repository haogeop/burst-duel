using System;
using BurstDuel.Battle;

public static class BattleVfxSmokeTest
{
    public static void Main()
    {
        if (!BattleVfxPreset.IsValid())
        {
            throw new InvalidOperationException("Battle VFX presets must define positive particle counts and lifetimes.");
        }

        if (BattleVfxPreset.GroundDustParticleCount <= 0
            || BattleVfxPreset.GroundSparkParticleCount <= 0)
        {
            throw new InvalidOperationException("Ground impact must contain both dust and spark particles.");
        }

        if (BattleVfxPreset.HitSparkParticleCount <= 0
            || BattleVfxPreset.BonusBurstParticleCount <= 0)
        {
            throw new InvalidOperationException("Hit and bonus-zone feedback must contain visible particle bursts.");
        }

        if (BattleVfxPreset.GroundImpactDuration <= BattleVfxPreset.MaxParticleLifetime
            || BattleVfxPreset.HitImpactDuration <= BattleVfxPreset.MaxParticleLifetime)
        {
            throw new InvalidOperationException("VFX roots must live long enough for their particles to finish.");
        }

        Console.WriteLine("Battle VFX smoke test passed.");
    }
}
