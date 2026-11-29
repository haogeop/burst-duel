using UnityEngine;

namespace BurstDuel.Battle
{
    public enum BattleCameraFocusAnchor
    {
        Center,
        LeftLower,
        RightLower,
    }

    public sealed class BattleCameraController : MonoBehaviour
    {
        [SerializeField] private Camera battleCamera;
        [SerializeField] private float smoothTime = 0.26f;
        [SerializeField] private float turnTransitionSeconds = 0.22f;

        private Vector3 targetPosition;
        private Vector3 baseCameraPosition;
        private Vector3 smoothVelocity;
        private Transform trackedTarget;
        private bool hasTrackingBounds;
        private float trackingMinX;
        private float trackingMaxX;
        private bool followTargetVertically;
        private float transitionRemaining;
        private float shakeRemaining;
        private float shakeDuration;
        private float shakeAmplitude;

        public void Configure(Camera camera)
        {
            battleCamera = camera;
            if (battleCamera != null)
            {
                targetPosition = battleCamera.transform.position;
                baseCameraPosition = targetPosition;
            }
        }

        public void FocusOn(Combatant combatant, BattleCameraFocusAnchor anchor)
        {
            if (combatant == null) return;

            trackedTarget = null;
            followTargetVertically = false;
            SetTargetPosition(combatant.transform.position, anchor);
        }

        public void Track(Transform target, float minX, float maxX)
        {
            trackedTarget = target;
            hasTrackingBounds = true;
            trackingMinX = Mathf.Min(minX, maxX);
            trackingMaxX = Mathf.Max(minX, maxX);
        }

        /// <summary>
        /// Tracks a fast-moving projectile. Unlike <see cref="Track"/>, this lets
        /// the camera rise and fall with the arc (within soft limits) so a high lob
        /// doesn't get yanked back to the ground band — the classic "camera fights
        /// the shot" feel.
        /// </summary>
        public void TrackProjectile(Transform target, float minX, float maxX)
        {
            Track(target, minX, maxX);
            followTargetVertically = true;
        }

        public void StopTracking()
        {
            trackedTarget = null;
            hasTrackingBounds = false;
            followTargetVertically = false;
        }

        public void Shake(float amplitude, float duration)
        {
            float safeDuration = Mathf.Max(0.01f, duration);
            shakeAmplitude = Mathf.Max(shakeAmplitude, Mathf.Max(0f, amplitude));
            shakeDuration = Mathf.Max(shakeDuration, safeDuration);
            shakeRemaining = Mathf.Max(shakeRemaining, safeDuration);
        }

        private void LateUpdate()
        {
            if (battleCamera == null) return;

            if (trackedTarget != null)
            {
                Vector3 trackedPosition = trackedTarget.position;
                if (hasTrackingBounds)
                {
                    trackedPosition.x = Mathf.Clamp(trackedPosition.x, trackingMinX, trackingMaxX);
                }

                if (followTargetVertically)
                {
                    // Follow the arc, but keep the ground in frame: the camera may
                    // rise with a high shot yet must never lose the terrain.
                    trackedPosition.y = Mathf.Clamp(trackedPosition.y, -1.6f, 5.2f);
                }
                else
                {
                    trackedPosition.y = Mathf.Clamp(trackedPosition.y, -0.2f, 2.0f);
                }

                SetTargetPosition(trackedPosition, BattleCameraFocusAnchor.Center);
            }

            TickTurnTransition();

            // During a turn handover the camera follows more loosely, so the move
            // between fighters reads as a deliberate transition rather than a cut.
            float activeSmoothTime = transitionRemaining > 0f
                ? smoothTime * 1.8f
                : smoothTime;

            baseCameraPosition = Vector3.SmoothDamp(
                baseCameraPosition,
                targetPosition,
                ref smoothVelocity,
                activeSmoothTime);

            Vector3 shakeOffset = Vector3.zero;
            if (shakeRemaining > 0f)
            {
                float falloff = Mathf.Clamp01(
                    shakeRemaining / Mathf.Max(0.01f, shakeDuration));
                Vector2 randomOffset = Random.insideUnitCircle
                    * (shakeAmplitude * falloff);
                shakeOffset = new Vector3(randomOffset.x, randomOffset.y, 0f);
                shakeRemaining -= Time.deltaTime;
            }
            else
            {
                shakeAmplitude = 0f;
                shakeDuration = 0f;
            }

            battleCamera.transform.position = baseCameraPosition + shakeOffset;
        }

        private void SetTargetPosition(Vector3 focusPoint, BattleCameraFocusAnchor anchor)
        {
            if (battleCamera == null) return;

            Vector2 viewportPoint = GetViewportPoint(anchor);
            float halfHeight = battleCamera.orthographicSize;
            float halfWidth = halfHeight * battleCamera.aspect;
            float centerX = focusPoint.x + halfWidth - 2f * halfWidth * viewportPoint.x;
            float centerY = focusPoint.y + halfHeight - 2f * halfHeight * viewportPoint.y;

            targetPosition = new Vector3(
                centerX,
                centerY,
                battleCamera.transform.position.z);
        }

        /// <summary>
        /// Briefly widens the follow smoothing so a turn handover glides into place
        /// instead of snapping. Gives the rhythm a beat to breathe.
        /// </summary>
        public void PlayTurnTransition()
        {
            transitionRemaining = turnTransitionSeconds;
        }

        private void TickTurnTransition()
        {
            if (transitionRemaining <= 0f) return;

            transitionRemaining = Mathf.Max(0f, transitionRemaining - Time.deltaTime);
        }

        private static Vector2 GetViewportPoint(BattleCameraFocusAnchor anchor)
        {
            return anchor switch
            {
                BattleCameraFocusAnchor.LeftLower => new Vector2(0.26f, 0.31f),
                BattleCameraFocusAnchor.RightLower => new Vector2(0.74f, 0.31f),
                _ => new Vector2(0.5f, 0.5f),
            };
        }
    }
}
