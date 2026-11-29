using System;

namespace BurstDuel.Battle
{
    public static class BattleStageDebugTools
    {
        public const int MaxTestStage = 999;

        public static bool TryParseTargetStage(string input, out int stage)
        {
            if (!int.TryParse(input, out int requestedStage))
            {
                stage = 1;
                return false;
            }

            stage = NormalizeTargetStage(requestedStage);
            return true;
        }

        public static int NormalizeTargetStage(int requestedStage)
        {
            return Math.Max(1, Math.Min(MaxTestStage, requestedStage));
        }
    }
}
