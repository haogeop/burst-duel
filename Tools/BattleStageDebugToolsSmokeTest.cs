using System;
using BurstDuel.Battle;

public static class BattleStageDebugToolsSmokeTest
{
    public static void Main()
    {
        if (!BattleStageDebugTools.TryParseTargetStage("11", out int stage)
            || stage != 11)
        {
            throw new InvalidOperationException("A valid stage input must be parsed.");
        }

        if (BattleStageDebugTools.TryParseTargetStage("abc", out _))
        {
            throw new InvalidOperationException("Invalid stage input must be rejected.");
        }

        if (BattleStageDebugTools.NormalizeTargetStage(0) != 1)
        {
            throw new InvalidOperationException("Stage 0 must clamp to stage 1.");
        }

        if (BattleStageDebugTools.NormalizeTargetStage(1200) != BattleStageDebugTools.MaxTestStage)
        {
            throw new InvalidOperationException("An oversized stage must clamp to the test limit.");
        }

        Console.WriteLine("Battle stage debug tools smoke test passed.");
    }
}
