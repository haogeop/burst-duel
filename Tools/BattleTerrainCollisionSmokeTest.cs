using System;
using UnityEngine;
using BurstDuel.Battle;

public static class BattleTerrainCollisionSmokeTest
{
    public static void Main()
    {
        BattleTerrainProfileConfig config = new BattleTerrainProfileConfig
        {
            startX = -16f,
            endX = 16f,
            baseCharacterY = -2f,
            minCharacterY = -2.5f,
            maxCharacterY = -1.4f,
            surfaceOffset = -0.14f,
            bottomY = -4.6f,
            sampleCount = 33,
            randomAmplitude = 0.68f,
            smoothing = 0.6f,
        };

        BattleTerrainProfile profile = BattleTerrainProfile.CreateRandom(config, 4096);
        Vector2[] points = BattleTerrainCollisionGeometry.BuildSurfacePoints(profile);

        if (points.Length != profile.SampleCount)
        {
            throw new InvalidOperationException("Terrain collider points must match terrain samples.");
        }

        for (int i = 0; i < points.Length; i++)
        {
            Vector2 expected = profile.GetSamplePoint(i);
            if (Vector2.Distance(points[i], expected) > 0.0001f)
            {
                throw new InvalidOperationException("Terrain collider point must align with the rendered slope.");
            }

            if (i > 0 && points[i].x <= points[i - 1].x)
            {
                throw new InvalidOperationException("Terrain collider points must progress from left to right.");
            }
        }

        if (BattleTerrainCollisionGeometry.BuildSurfacePoints(null).Length != 0)
        {
            throw new InvalidOperationException("Missing terrain profiles must not create collider points.");
        }

        BattleTerrainProfile flatProfile = BattleTerrainProfile.CreateRandom(
            new BattleTerrainProfileConfig
            {
                startX = -10f,
                endX = 10f,
                baseCharacterY = -2f,
                minCharacterY = -2f,
                maxCharacterY = -2f,
                surfaceOffset = 0f,
                bottomY = -5f,
                sampleCount = 17,
                randomAmplitude = 0f,
                smoothing = 0.5f,
            },
            7);

        bool sweptHit = BattleBallistics.TryFindTerrainSegmentImpact(
            new Vector2(-4f, 0.5f),
            new Vector2(4f, -4f),
            flatProfile,
            0.1f,
            out Vector2 sweptContact);

        if (!sweptHit)
        {
            throw new InvalidOperationException("A fast segment crossing the terrain must report a swept impact.");
        }

        if (Math.Abs(sweptContact.y - flatProfile.SampleSurfaceY(sweptContact.x)) > 0.001f)
        {
            throw new InvalidOperationException("Swept terrain contact must lie on the terrain surface.");
        }

        bool sweptMiss = BattleBallistics.TryFindTerrainSegmentImpact(
            new Vector2(-4f, 0.5f),
            new Vector2(4f, 0.4f),
            flatProfile,
            0.1f,
            out _);

        if (sweptMiss)
        {
            throw new InvalidOperationException("A segment above the terrain must not report a false swept impact.");
        }

        Console.WriteLine("Battle terrain collision smoke test passed.");
    }
}
