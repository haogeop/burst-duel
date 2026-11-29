using System;
using BurstDuel.Battle;

public static class BattleTerrainProfileSmokeTest
{
    public static void Main()
    {
        BattleTerrainProfileConfig config = new BattleTerrainProfileConfig
        {
            startX = -32f,
            endX = 32f,
            baseCharacterY = -2f,
            minCharacterY = -2.4f,
            maxCharacterY = -1.45f,
            surfaceOffset = -0.14f,
            bottomY = -4.6f,
            sampleCount = 41,
            randomAmplitude = 0.72f,
            smoothing = 0.58f,
        };

        BattleTerrainProfile first = BattleTerrainProfile.CreateRandom(config, 101);
        BattleTerrainProfile second = BattleTerrainProfile.CreateRandom(config, 202);

        if (first.SampleCount != config.sampleCount)
        {
            throw new InvalidOperationException("Terrain profile must preserve the configured sample count.");
        }

        if (first.StartX != config.startX || first.EndX != config.endX)
        {
            throw new InvalidOperationException("Terrain profile bounds must match the configuration.");
        }

        bool shapesDiffer = false;
        for (int i = 0; i < first.SampleCount; i++)
        {
            float firstHeight = first.GetSampleCharacterY(i);
            float secondHeight = second.GetSampleCharacterY(i);

            if (firstHeight < config.minCharacterY || firstHeight > config.maxCharacterY)
            {
                throw new InvalidOperationException("Generated terrain exceeded the configured height range.");
            }

            if (Math.Abs(first.GetSampleSurfaceY(i) - firstHeight - config.surfaceOffset) > 0.0001f)
            {
                throw new InvalidOperationException("Terrain surface offset must remain stable.");
            }

            if (i > 0 && Math.Abs(firstHeight - first.GetSampleCharacterY(i - 1)) > 0.6f)
            {
                throw new InvalidOperationException("Generated terrain contains an overly sharp height jump.");
            }

            if (Math.Abs(firstHeight - secondHeight) > 0.01f)
            {
                shapesDiffer = true;
            }
        }

        if (!shapesDiffer)
        {
            throw new InvalidOperationException("Different battle seeds must create different terrain shapes.");
        }

        float interpolatedHeight = first.SampleCharacterY(0.5f * (first.StartX + first.EndX));
        if (interpolatedHeight < config.minCharacterY || interpolatedHeight > config.maxCharacterY)
        {
            throw new InvalidOperationException("Interpolated terrain height must stay within the safe range.");
        }

        Console.WriteLine("Battle terrain profile smoke test passed.");
    }
}
