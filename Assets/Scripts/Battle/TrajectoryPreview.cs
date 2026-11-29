using System.Collections.Generic;
using UnityEngine;

namespace BurstDuel.Battle
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class TrajectoryPreview : MonoBehaviour
    {
        [SerializeField] private float timeStep = 0.08f;

        /// <summary>
        /// Hard ceiling on how far ahead the preview simulates. The old fixed
        /// budget (24 * 0.08 = 1.84s) cut the arc off mid-flight on most long
        /// shots, so players could never see where the throw would land.
        /// </summary>
        [SerializeField] private float maxPreviewSeconds = 4f;

        [SerializeField] private Color weakColor = new Color(0.45f, 0.78f, 1f, 0.85f);
        [SerializeField] private Color strongColor = new Color(1f, 0.42f, 0.28f, 0.95f);

        private LineRenderer lineRenderer;
        private Gradient colorGradient;

        private void Awake()
        {
            lineRenderer = GetComponent<LineRenderer>();
            lineRenderer.positionCount = 0;

            colorGradient = new Gradient();
            colorGradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        }

        public void Show(Vector2 origin, Vector2 velocity)
        {
            Show(origin, velocity, Vector2.zero);
        }

        public void Show(Vector2 origin, Vector2 velocity, Vector2 extraAcceleration)
        {
            Show(origin, velocity, extraAcceleration, null);
        }

        public void Show(
            Vector2 origin,
            Vector2 velocity,
            Vector2 extraAcceleration,
            BattleTerrainProfile terrainProfile)
        {
            Show(origin, velocity, extraAcceleration, terrainProfile, -1f);
        }

        /// <summary>
        /// Draws the predicted arc. <paramref name="power01"/> (0..1) tints the
        /// line from cool to hot so the player can read shot strength at a glance;
        /// pass a negative value to keep the current colour.
        /// </summary>
        public void Show(
            Vector2 origin,
            Vector2 velocity,
            Vector2 extraAcceleration,
            BattleTerrainProfile terrainProfile,
            float power01)
        {
            Vector2 acceleration = BattleBallistics.BattleGravity + extraAcceleration;
            float previewMaxTime = Mathf.Max(0.5f, maxPreviewSeconds);

            bool hasTerrainImpact = BattleBallistics.TryFindTerrainImpact(
                origin,
                velocity,
                acceleration,
                terrainProfile,
                previewMaxTime,
                timeStep,
                out float impactTime,
                out Vector2 impactPosition);

            // Draw densely enough that the curve reads as a smooth arc, and keep
            // drawing after impact resolution so a long throw still shows its full
            // path instead of vanishing at the horizon.
            float step = Mathf.Max(0.01f, timeStep);
            float duration = hasTerrainImpact ? impactTime : previewMaxTime;
            int segments = Mathf.Clamp(Mathf.CeilToInt(duration / step), 8, 512);
            lineRenderer.positionCount = segments + 1;

            for (int i = 0; i <= segments; i++)
            {
                float t = duration * (float)i / segments;
                Vector2 position = BattleBallistics.CalculatePosition(
                    origin,
                    velocity,
                    t,
                    acceleration);
                lineRenderer.SetPosition(i, position);
            }

            ApplyPowerColor(power01);
        }

        private void ApplyPowerColor(float power01)
        {
            if (lineRenderer == null || lineRenderer.positionCount <= 0) return;
            if (colorGradient == null) colorGradient = new Gradient();

            Color color = power01 < 0f
                ? lineRenderer.startColor
                : Color.Lerp(weakColor, strongColor, Mathf.Clamp01(power01));

            float peakAlpha = color.a;

            // Cool -> hot along the shot strength, plus a fading tail so the line
            // reads as "this far and no further".
            Color tail = new Color(color.r, color.g, color.b, peakAlpha * 0.25f);
            colorGradient.SetKeys(
                new[] { new GradientColorKey(tail, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(tail.a, 0f), new GradientAlphaKey(peakAlpha, 1f) });

            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
            lineRenderer.colorGradient = colorGradient;
        }

        public void Hide()
        {
            lineRenderer.positionCount = 0;
        }
    }
}
