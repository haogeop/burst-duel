using UnityEngine;

namespace BurstDuel.Battle
{
    public sealed class BattleTerrainSurface : MonoBehaviour
    {
        public static BattleTerrainSurface Active { get; private set; }
        public BattleTerrainProfile Profile { get; private set; }

        public void Configure(BattleTerrainProfile profile)
        {
            Profile = profile;
        }

        private void OnEnable()
        {
            Active = this;
        }

        private void OnDisable()
        {
            if (Active == this)
            {
                Active = null;
            }
        }
    }

    public static class BattleTerrainCollisionGeometry
    {
        public static Vector2[] BuildSurfacePoints(BattleTerrainProfile profile)
        {
            if (profile == null || profile.SampleCount < 2)
            {
                return new Vector2[0];
            }

            Vector2[] points = new Vector2[profile.SampleCount];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = profile.GetSamplePoint(i);
            }

            return points;
        }
    }
}
