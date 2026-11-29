using UnityEngine;

namespace BurstDuel.Battle
{
    public static class BattleBallistics
    {
        /// <summary>
        /// Dedicated vertical gravity used for all projectile trajectories.
        /// The engine default (Physics2D.gravity, ~-9.81) drops projectiles far too
        /// fast over the ~16-unit combat range, so ranged shots always hit the ground
        /// before reaching the opponent. A lighter gravity flattens the arc and keeps
        /// long-distance shots on target. Projectile rigidbodies scale their
        /// gravityScale off this value so the simulated arc matches the preview.
        /// </summary>
        public static readonly Vector2 BattleGravity = new Vector2(0f, -4.5f);

        public static float ProjectileGravityScale
        {
            get
            {
                float engineGravity = Physics2D.gravity.y;
                if (Mathf.Abs(engineGravity) < 0.0001f)
                {
                    return 1f;
                }

                return BattleGravity.y / engineGravity;
            }
        }

        public static bool TryFindTerrainImpact(
            Vector2 origin,
            Vector2 velocity,
            Vector2 acceleration,
            BattleTerrainProfile terrainProfile,
            float maxTime,
            float timeStep,
            out float impactTime,
            out Vector2 impactPosition)
        {
            impactTime = 0f;
            impactPosition = origin;

            if (terrainProfile == null || maxTime < 0f)
            {
                return false;
            }

            float safeTimeStep = Mathf.Max(0.01f, timeStep);
            Vector2 startPosition = CalculatePosition(origin, velocity, 0f, acceleration);
            if (IsBelowTerrain(startPosition, terrainProfile))
            {
                impactPosition = new Vector2(
                    startPosition.x,
                    terrainProfile.SampleSurfaceY(startPosition.x));
                return true;
            }

            float previousTime = 0f;
            int stepCount = Mathf.CeilToInt(maxTime / safeTimeStep);
            for (int i = 1; i <= stepCount; i++)
            {
                float currentTime = Mathf.Min(maxTime, i * safeTimeStep);
                Vector2 currentPosition = CalculatePosition(
                    origin,
                    velocity,
                    currentTime,
                    acceleration);

                if (IsBelowTerrain(currentPosition, terrainProfile))
                {
                    impactTime = RefineTerrainImpactTime(
                        origin,
                        velocity,
                        acceleration,
                        terrainProfile,
                        previousTime,
                        currentTime);
                    impactPosition = CalculatePosition(
                        origin,
                        velocity,
                        impactTime,
                        acceleration);
                    impactPosition.y = terrainProfile.SampleSurfaceY(impactPosition.x);
                    return true;
                }

                previousTime = currentTime;
            }

            return false;
        }

        public static bool TryFindTerrainSegmentImpact(
            Vector2 start,
            Vector2 end,
            BattleTerrainProfile terrainProfile,
            float radius,
            out Vector2 contactPoint)
        {
            contactPoint = start;
            if (terrainProfile == null)
            {
                return false;
            }

            float safeRadius = Mathf.Max(0f, radius);
            if (IsBelowTerrain(start, terrainProfile, safeRadius))
            {
                contactPoint = GetTerrainContactPoint(start, terrainProfile);
                return true;
            }

            const int subdivisionCount = 64;
            float previousT = 0f;
            for (int i = 1; i <= subdivisionCount; i++)
            {
                float currentT = (float)i / subdivisionCount;
                Vector2 currentPosition = Vector2.Lerp(start, end, currentT);
                if (!IsBelowTerrain(currentPosition, terrainProfile, safeRadius))
                {
                    previousT = currentT;
                    continue;
                }

                float impactT = RefineTerrainSegmentImpact(
                    start,
                    end,
                    terrainProfile,
                    safeRadius,
                    previousT,
                    currentT);
                Vector2 impactCenter = Vector2.Lerp(start, end, impactT);
                contactPoint = GetTerrainContactPoint(impactCenter, terrainProfile);
                return true;
            }

            return false;
        }

        public static Vector2 CalculateVelocity(
            Vector2 origin,
            Vector2 target,
            float flightTime,
            Vector2 acceleration)
        {
            float safeFlightTime = Mathf.Max(0.05f, flightTime);
            Vector2 displacement = target - origin;
            return (displacement - 0.5f * acceleration * (safeFlightTime * safeFlightTime)) / safeFlightTime;
        }

        public static Vector2 CalculatePosition(
            Vector2 origin,
            Vector2 velocity,
            float elapsedTime,
            Vector2 acceleration)
        {
            float safeElapsedTime = Mathf.Max(0f, elapsedTime);
            return origin
                + velocity * safeElapsedTime
                + 0.5f * acceleration * (safeElapsedTime * safeElapsedTime);
        }

        private static bool IsBelowTerrain(
            Vector2 position,
            BattleTerrainProfile terrainProfile)
        {
            return IsBelowTerrain(position, terrainProfile, 0f);
        }

        private static bool IsBelowTerrain(
            Vector2 position,
            BattleTerrainProfile terrainProfile,
            float radius)
        {
            if (position.x < terrainProfile.StartX || position.x > terrainProfile.EndX)
            {
                return false;
            }

            return position.y - radius <= terrainProfile.SampleSurfaceY(position.x);
        }

        private static Vector2 GetTerrainContactPoint(
            Vector2 position,
            BattleTerrainProfile terrainProfile)
        {
            return new Vector2(
                Mathf.Clamp(position.x, terrainProfile.StartX, terrainProfile.EndX),
                terrainProfile.SampleSurfaceY(position.x));
        }

        private static float RefineTerrainSegmentImpact(
            Vector2 start,
            Vector2 end,
            BattleTerrainProfile terrainProfile,
            float radius,
            float lowerT,
            float upperT)
        {
            float safeLowerT = Mathf.Min(lowerT, upperT);
            float safeUpperT = Mathf.Max(lowerT, upperT);

            for (int i = 0; i < 14; i++)
            {
                float middleT = (safeLowerT + safeUpperT) * 0.5f;
                Vector2 middlePosition = Vector2.Lerp(start, end, middleT);
                if (IsBelowTerrain(middlePosition, terrainProfile, radius))
                {
                    safeUpperT = middleT;
                }
                else
                {
                    safeLowerT = middleT;
                }
            }

            return safeUpperT;
        }

        private static float RefineTerrainImpactTime(
            Vector2 origin,
            Vector2 velocity,
            Vector2 acceleration,
            BattleTerrainProfile terrainProfile,
            float lowerTime,
            float upperTime)
        {
            float safeLowerTime = Mathf.Min(lowerTime, upperTime);
            float safeUpperTime = Mathf.Max(lowerTime, upperTime);

            for (int i = 0; i < 14; i++)
            {
                float middleTime = (safeLowerTime + safeUpperTime) * 0.5f;
                Vector2 middlePosition = CalculatePosition(
                    origin,
                    velocity,
                    middleTime,
                    acceleration);
                if (IsBelowTerrain(middlePosition, terrainProfile))
                {
                    safeUpperTime = middleTime;
                }
                else
                {
                    safeLowerTime = middleTime;
                }
            }

            return safeUpperTime;
        }
    }
}
