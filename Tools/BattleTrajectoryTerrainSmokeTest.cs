using System;
using UnityEngine;
using BurstDuel.Battle;

public static class BattleTrajectoryTerrainSmokeTest
{
    public static void Main()
    {
        BattleTerrainProfileConfig config = new BattleTerrainProfileConfig
        {
            startX = -16f,
            endX = 16f,
            baseCharacterY = -2f,
            minCharacterY = -2f,
            maxCharacterY = -2f,
            surfaceOffset = 0f,
            bottomY = -4.6f,
            sampleCount = 33,
            randomAmplitude = 0.2f,
            smoothing = 0.6f,
        };

        BattleTerrainProfile profile = BattleTerrainProfile.CreateRandom(config, 91);
        bool hit = BattleBallistics.TryFindTerrainImpact(
            new Vector2(-4f, 1f),
            new Vector2(8f, -3f),
            new Vector2(0f, -9.81f),
            profile,
            1.8f,
            0.05f,
            out float impactTime,
            out Vector2 impactPosition);

        if (!hit)
        {
            throw new InvalidOperationException("A descending trajectory must detect the continuous ground.");
        }

        if (impactTime <= 0f || impactTime >= 1.8f)
        {
            throw new InvalidOperationException("Terrain impact time must be inside the preview window.");
        }

        float expectedSurfaceY = profile.SampleSurfaceY(impactPosition.x);
        if (Math.Abs(impactPosition.y - expectedSurfaceY) > 0.01f)
        {
            throw new InvalidOperationException("Terrain impact position must lie on the terrain surface.");
        }

        bool noHit = BattleBallistics.TryFindTerrainImpact(
            new Vector2(-4f, 1f),
            new Vector2(5f, 4f),
            Vector2.zero,
            profile,
            0.5f,
            0.05f,
            out _,
            out _);

        if (noHit)
        {
            throw new InvalidOperationException("A trajectory above the terrain must not report a false impact.");
        }

        bool immediateHit = BattleBallistics.TryFindTerrainImpact(
            new Vector2(0f, -2.2f),
            Vector2.zero,
            Vector2.zero,
            profile,
            0.5f,
            0.05f,
            out float immediateTime,
            out Vector2 immediatePosition);

        if (!immediateHit || immediateTime != 0f || Math.Abs(immediatePosition.y + 2f) > 0.01f)
        {
            throw new InvalidOperationException("A projectile starting below the terrain must resolve an immediate impact.");
        }

        Console.WriteLine("Battle trajectory terrain smoke test passed.");
    }
}
