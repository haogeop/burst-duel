using System;
using BurstDuel.Battle;
using UnityEngine;

public static class BattleBallisticsSmokeTest
{
    public static void Main()
    {
        Vector2 origin = new Vector2(-3f, 1f);
        Vector2 target = new Vector2(5f, 4f);
        Vector2 acceleration = new Vector2(1.2f, -9.81f);
        float flightTime = 1.4f;

        Vector2 velocity = BattleBallistics.CalculateVelocity(origin, target, flightTime, acceleration);
        Vector2 projected = BattleBallistics.CalculatePosition(origin, velocity, flightTime, acceleration);

        AssertClose(projected.x, target.x, "x");
        AssertClose(projected.y, target.y, "y");
        Console.WriteLine("Battle ballistics smoke test passed.");
    }

    private static void AssertClose(float actual, float expected, string axis)
    {
        if (Mathf.Abs(actual - expected) > 0.001f)
        {
            throw new InvalidOperationException(
                $"{axis} mismatch: expected {expected:0.000}, actual {actual:0.000}");
        }
    }
}
