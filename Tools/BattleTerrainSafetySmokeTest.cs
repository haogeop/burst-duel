using System;
using BurstDuel.Battle;

public static class BattleTerrainSafetySmokeTest
{
    public static void Main()
    {
        StageProgressionConfig progression = new StageProgressionConfig();
        if (progression.terrainRules == null || progression.terrainRules.Length == 0)
        {
            throw new InvalidOperationException("Default terrain rules must not be empty.");
        }

        for (int i = 0; i < progression.terrainRules.Length; i++)
        {
            StageTerrainConfig terrain = progression.terrainRules[i];
            if (terrain == null) throw new InvalidOperationException("Terrain rule cannot be null.");
            if (terrain.obstacleMode != TerrainObstacleMode.DecorativeOnly)
            {
                throw new InvalidOperationException(
                    $"Default terrain '{terrain.displayName}' unexpectedly blocks projectiles.");
            }
        }

        Console.WriteLine("Battle terrain safety smoke test passed.");
    }
}
