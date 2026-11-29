using System.Collections.Generic;
using UnityEngine;

namespace BurstDuel.Battle
{
    public sealed class BattleBonusZone : MonoBehaviour
    {
        private static readonly List<BattleBonusZone> activeZones = new List<BattleBonusZone>();

        public string DisplayName { get; private set; } = "扩散区域";
        public int SpreadCount { get; private set; } = 2;

        private StageBonusZoneMovementMode movementMode = StageBonusZoneMovementMode.Fixed;
        private Vector3 anchorPosition;
        private float movementDistance;
        private float movementSpeed;
        private float movementPhase;

        public static int ActiveZoneCount => activeZones.Count;

        private void OnEnable()
        {
            if (!activeZones.Contains(this))
            {
                activeZones.Add(this);
            }
        }

        private void OnDisable()
        {
            activeZones.Remove(this);
        }

        public void Configure(
            string displayName,
            int spreadCount,
            StageBonusZoneMovementMode zoneMovementMode,
            Vector3 anchor,
            float distance,
            float speed,
            float phase)
        {
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? "扩散区域" : displayName;
            SpreadCount = Mathf.Max(2, spreadCount);
            movementMode = zoneMovementMode;
            anchorPosition = anchor;
            movementDistance = Mathf.Max(0f, distance);
            movementSpeed = Mathf.Max(0f, speed);
            movementPhase = phase;
            transform.position = GetPosition(Time.time);
        }

        public static BattleBonusZone GetActiveZone(int index)
        {
            return index >= 0 && index < activeZones.Count ? activeZones[index] : null;
        }

        public Rect GetWorldRect()
        {
            BoxCollider2D trigger = GetComponent<BoxCollider2D>();
            if (trigger == null) return new Rect(transform.position, Vector2.zero);

            Bounds bounds = trigger.bounds;
            return Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);
        }

        public void TryApplyToProjectile(Projectile projectile)
        {
            if (projectile == null) return;

            Rect worldRect = GetWorldRect();
            if (!BattleBonusZoneGeometry.IntersectsSegment(
                    projectile.PreviousPosition,
                    projectile.CurrentPosition,
                    worldRect))
            {
                return;
            }

            projectile.ApplyBonusZone(this);
        }

        private void Update()
        {
            if (movementMode == StageBonusZoneMovementMode.Fixed) return;

            transform.position = GetPosition(Time.time);
        }

        private Vector3 GetPosition(float time)
        {
            if (movementMode != StageBonusZoneMovementMode.Horizontal
                || movementDistance <= 0f
                || movementSpeed <= 0f)
            {
                return anchorPosition;
            }

            Vector3 position = anchorPosition;
            position.x += Mathf.Sin((time + movementPhase) * movementSpeed) * movementDistance;
            return position;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Projectile projectile = other.GetComponent<Projectile>();
            TryApplyToProjectile(projectile);
        }
    }
}
