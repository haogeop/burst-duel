using System;
using BurstDuel.Battle;
using UnityEngine;

public static class BattleBonusZoneSmokeTest
{
    public static void Main()
    {
        StageProgressionConfig progression = new StageProgressionConfig();
        if (progression.bonusZoneRules == null || progression.bonusZoneRules.Length == 0)
        {
            throw new InvalidOperationException("Default bonus zone rules must not be empty.");
        }

        int previousStage = 0;
        for (int i = 0; i < progression.bonusZoneRules.Length; i++)
        {
            StageBonusZoneConfig zone = progression.bonusZoneRules[i];
            if (zone == null) throw new InvalidOperationException("Bonus zone rule cannot be null.");
            if (zone.firstStage <= previousStage)
            {
                throw new InvalidOperationException("Bonus zone stages must be strictly increasing.");
            }

            if (zone.spreadCount < 2)
            {
                throw new InvalidOperationException(
                    $"Bonus zone '{zone.displayName}' must create at least two projectiles.");
            }

            if (zone.horizontalPositionRange.x <= 0f
                || zone.horizontalPositionRange.y >= 1f
                || zone.horizontalPositionRange.x >= zone.horizontalPositionRange.y)
            {
                throw new InvalidOperationException($"Bonus zone '{zone.displayName}' has an invalid horizontal range.");
            }

            if (zone.verticalPositionRange.x <= 0f
                || zone.verticalPositionRange.x >= zone.verticalPositionRange.y)
            {
                throw new InvalidOperationException($"Bonus zone '{zone.displayName}' has an invalid vertical range.");
            }

            if (zone.size.x <= 0f || zone.size.y <= 0f || zone.size.y <= zone.size.x)
            {
                throw new InvalidOperationException(
                    $"Bonus zone '{zone.displayName}' must be a vertical rectangle.");
            }

            if (!zone.randomizePlacement)
            {
                throw new InvalidOperationException(
                    $"Bonus zone '{zone.displayName}' should randomize its placement per battle.");
            }

            if (zone.movementMode != StageBonusZoneMovementMode.Random)
            {
                throw new InvalidOperationException(
                    $"Bonus zone '{zone.displayName}' should randomly choose fixed or moving behavior.");
            }

            previousStage = zone.firstStage;
        }

        Rect bonusRect = Rect.MinMaxRect(-0.3f, -1.2f, 0.3f, 1.2f);
        if (!BattleBonusZoneGeometry.ContainsPoint(new Vector2(0f, 0f), bonusRect))
        {
            throw new InvalidOperationException("A point inside the bonus rectangle must be detected.");
        }

        if (BattleBonusZoneGeometry.ContainsPoint(new Vector2(0.35f, 0f), bonusRect))
        {
            throw new InvalidOperationException("A point beside the bonus rectangle must not be detected.");
        }

        if (!BattleBonusZoneGeometry.IntersectsSegment(
                new Vector2(-1f, 0.45f),
                new Vector2(1f, 0.45f),
                bonusRect))
        {
            throw new InvalidOperationException("A projectile path through the rectangle must be detected.");
        }

        if (BattleBonusZoneGeometry.IntersectsSegment(
                new Vector2(-1f, 1.35f),
                new Vector2(1f, 1.35f),
                bonusRect))
        {
            throw new InvalidOperationException("A projectile path above the rectangle must not be detected.");
        }

        Console.WriteLine("Battle bonus zone smoke test passed.");
    }
}
