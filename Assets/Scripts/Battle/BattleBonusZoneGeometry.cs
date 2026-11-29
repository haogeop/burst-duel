using UnityEngine;

namespace BurstDuel.Battle
{
    public static class BattleBonusZoneGeometry
    {
        public static bool ContainsPoint(Vector2 point, Rect rect)
        {
            return point.x >= rect.xMin
                && point.x <= rect.xMax
                && point.y >= rect.yMin
                && point.y <= rect.yMax;
        }

        public static bool IntersectsSegment(Vector2 start, Vector2 end, Rect rect)
        {
            if (ContainsPoint(start, rect) || ContainsPoint(end, rect)) return true;

            Vector2 delta = end - start;
            float entry = 0f;
            float exit = 1f;

            return Clip(-delta.x, start.x - rect.xMin, ref entry, ref exit)
                && Clip(delta.x, rect.xMax - start.x, ref entry, ref exit)
                && Clip(-delta.y, start.y - rect.yMin, ref entry, ref exit)
                && Clip(delta.y, rect.yMax - start.y, ref entry, ref exit);
        }

        private static bool Clip(float coefficient, float constant, ref float entry, ref float exit)
        {
            if (Mathf.Abs(coefficient) < 0.00001f)
            {
                return constant >= 0f;
            }

            float value = constant / coefficient;
            if (coefficient < 0f)
            {
                if (value > exit) return false;
                if (value > entry) entry = value;
            }
            else
            {
                if (value < entry) return false;
                if (value < exit) exit = value;
            }

            return entry <= exit;
        }
    }
}
