using System;
using System.Collections.Generic;
using UnityEngine;

namespace BurstDuel.Battle
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField] private int baseDamage = 20;
        [SerializeField] private float lifeSeconds = 8f;

        private Rigidbody2D body;
        private CircleCollider2D hitCollider;
        private TrailRenderer trail;
        private Combatant owner;
        private BattleTerrainSurface terrainSurface;
        private Action<Projectile, HitZone> hitCallback;
        private Action<Projectile, Vector2> groundHitCallback;
        private float damageMultiplier = 1f;
        private float baseColliderRadius = 0.1f;
        private Vector3 baseScale;
        private float baseTrailStartWidth = 0.12f;
        private float baseTrailEndWidth = 0.01f;
        private Vector2 extraAcceleration;
        private readonly HashSet<BattleBonusZone> appliedBonusZones = new HashSet<BattleBonusZone>();
        private Action<Projectile, BattleBonusZone> bonusZoneCallback;
        private float visualScaleMultiplier = 1f;
        private float shotHitRadius;
        private Vector2 previousPosition;
        private bool hasSpread;
        private int spreadCount = 1;
        private bool hasHit;
        private ProjectileImpactProfile impactProfile = ProjectileImpactProfile.Standard;

        public Combatant Owner => owner;
        public Vector2 CurrentPosition => body != null ? body.position : (Vector2)transform.position;
        public Vector2 PreviousPosition => previousPosition;
        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;
        public float ShotDamageMultiplier => damageMultiplier;
        public float ShotHitRadius => shotHitRadius;
        public float VisualScaleMultiplier => visualScaleMultiplier;
        public Vector2 WindAcceleration => extraAcceleration;
        public int SpreadCount => spreadCount;
        public ProjectileImpactProfile ImpactProfile => impactProfile;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitCollider = GetComponent<CircleCollider2D>();
            trail = GetComponent<TrailRenderer>();
            baseScale = transform.localScale;

            if (hitCollider != null)
            {
                baseColliderRadius = hitCollider.radius;
            }

            if (trail != null)
            {
                baseTrailStartWidth = trail.startWidth;
                baseTrailEndWidth = trail.endWidth;
            }
        }

        public void Configure(int damage, float lifetime)
        {
            baseDamage = Mathf.Max(1, damage);
            lifeSeconds = Mathf.Max(0.5f, lifetime);
        }

        public void Launch(
            Combatant projectileOwner,
            Vector2 velocity,
            Action<Projectile, HitZone> onHit,
            float shotDamageMultiplier = 1f,
            float hitRadius = 0f,
            float visualScaleMultiplier = 1f,
            Vector2 windAcceleration = default,
            Action<Projectile, BattleBonusZone> onBonusZoneEntered = null,
            Action<Projectile, Vector2> onGroundHit = null,
            ProjectileImpactProfile impact = default)
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
            }

            if (hitCollider == null)
            {
                hitCollider = GetComponent<CircleCollider2D>();
            }

            if (trail == null)
            {
                trail = GetComponent<TrailRenderer>();
            }

            gameObject.SetActive(true);
            owner = projectileOwner;
            terrainSurface = BattleTerrainSurface.Active;
            hitCallback = onHit;
            groundHitCallback = onGroundHit;
            bonusZoneCallback = onBonusZoneEntered;
            extraAcceleration = windAcceleration;
            damageMultiplier = Mathf.Max(0.01f, shotDamageMultiplier);
            visualScaleMultiplier = Mathf.Max(0.2f, visualScaleMultiplier);
            shotHitRadius = hitRadius > 0f ? Mathf.Max(0.01f, hitRadius) : baseColliderRadius;
            impactProfile = impact.Sanitized();
            spreadCount = 1;
            hasSpread = false;
            appliedBonusZones.Clear();
            hasHit = false;
            previousPosition = transform.position;
            float safeVisualScale = this.visualScaleMultiplier;
            transform.localScale = baseScale * safeVisualScale;

            if (hitCollider != null)
            {
                hitCollider.radius = shotHitRadius;
            }

            if (trail != null)
            {
                trail.startWidth = baseTrailStartWidth * safeVisualScale;
                trail.endWidth = baseTrailEndWidth * safeVisualScale;
            }

            body.linearVelocity = velocity;
            body.gravityScale = BattleBallistics.ProjectileGravityScale;
            Destroy(gameObject, lifeSeconds);
        }

        public void ApplyBonusZone(BattleBonusZone zone)
        {
            if (zone == null || hasSpread || !appliedBonusZones.Add(zone)) return;

            spreadCount = Mathf.Max(2, zone.SpreadCount);
            hasSpread = true;
            bonusZoneCallback?.Invoke(this, zone);
        }

        public void SetVelocity(Vector2 velocity)
        {
            if (body != null)
            {
                body.linearVelocity = velocity;
            }
        }

        public void CopySpreadStateFrom(Projectile source)
        {
            if (source == null) return;

            spreadCount = source.spreadCount;
            hasSpread = source.hasSpread;
            appliedBonusZones.Clear();
            foreach (BattleBonusZone zone in source.appliedBonusZones)
            {
                if (zone != null)
                {
                    appliedBonusZones.Add(zone);
                }
            }
        }

        private void FixedUpdate()
        {
            if (body == null || extraAcceleration.sqrMagnitude <= 0.0001f) return;

            body.AddForce(extraAcceleration * body.mass, ForceMode2D.Force);
        }

        private void Update()
        {
            if (body == null || body.linearVelocity.sqrMagnitude < 0.01f) return;

            float angle = Mathf.Atan2(body.linearVelocity.y, body.linearVelocity.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void LateUpdate()
        {
            if (body == null || !gameObject.activeInHierarchy) return;

            Vector2 currentPosition = CurrentPosition;
            if (terrainSurface == null)
            {
                terrainSurface = BattleTerrainSurface.Active;
            }

            if (TryStopAtTerrain(previousPosition, currentPosition))
            {
                return;
            }

            if (TryStopIfOutOfBounds(currentPosition))
            {
                return;
            }

            for (int i = 0; i < BattleBonusZone.ActiveZoneCount; i++)
            {
                BattleBonusZone zone = BattleBonusZone.GetActiveZone(i);
                zone?.TryApplyToProjectile(this);
            }

            previousPosition = currentPosition;
        }

        public int CalculateDamage(HitZone hitZone)
        {
            return Mathf.RoundToInt(
                baseDamage
                * damageMultiplier
                * hitZone.DamageMultiplier);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasHit) return;

            BattleTerrainSurface collidedSurface = other.GetComponent<BattleTerrainSurface>();
            if (collidedSurface != null)
            {
                StopAtTerrain(collidedSurface, CurrentPosition);
                return;
            }

            HitZone hitZone = other.GetComponent<HitZone>();
            if (hitZone == null || hitZone.Owner == null || hitZone.Owner == owner) return;

            hasHit = true;
            hitCallback?.Invoke(this, hitZone);
            Destroy(gameObject);
        }

        private bool TryStopAtTerrain(Vector2 segmentStart, Vector2 segmentEnd)
        {
            if (hasHit || terrainSurface == null || terrainSurface.Profile == null)
            {
                return false;
            }

            if (!BattleBallistics.TryFindTerrainSegmentImpact(
                    segmentStart,
                    segmentEnd,
                    terrainSurface.Profile,
                    GetWorldSweepRadius(),
                    out Vector2 contactPoint))
            {
                return false;
            }

            StopAtTerrain(terrainSurface, contactPoint);
            return true;
        }

        private bool TryStopIfOutOfBounds(Vector2 currentPosition)
        {
            if (hasHit || terrainSurface == null || terrainSurface.Profile == null)
            {
                return false;
            }

            BattleTerrainProfile profile = terrainSurface.Profile;

            // Horizontal bounds: treat anything beyond the map's x extents as the
            // projectile having left the arena. Also treat a projectile that has
            // fallen well below the terrain's lowest point as dead.
            float margin = 0.5f;
            bool outOfBounds =
                currentPosition.x < profile.StartX - margin
                || currentPosition.x > profile.EndX + margin
                || currentPosition.y < profile.BottomY - 1.5f;

            if (!outOfBounds)
            {
                return false;
            }

            // Clamp the contact point onto the nearest map edge so the impact
            // callback still receives a sensible position and the turn resolves.
            Vector2 contactPoint = new Vector2(
                Mathf.Clamp(currentPosition.x, profile.StartX, profile.EndX),
                profile.SampleSurfaceY(Mathf.Clamp(currentPosition.x, profile.StartX, profile.EndX)));

            StopAtTerrain(terrainSurface, contactPoint);
            return true;
        }

        private void StopAtTerrain(BattleTerrainSurface surface, Vector2 position)
        {
            if (hasHit) return;

            hasHit = true;
            terrainSurface = surface != null ? surface : terrainSurface;

            Vector2 contactPoint = position;
            if (terrainSurface != null && terrainSurface.Profile != null)
            {
                BattleTerrainProfile profile = terrainSurface.Profile;
                contactPoint = new Vector2(
                    Mathf.Clamp(position.x, profile.StartX, profile.EndX),
                    profile.SampleSurfaceY(position.x));
                Vector2 safeNormal = profile.SampleSurfaceNormal(contactPoint.x);
                Vector2 bodyPosition = contactPoint + safeNormal * GetWorldSweepRadius();
                body.position = bodyPosition;
                transform.position = bodyPosition;
            }

            body.linearVelocity = Vector2.zero;
            groundHitCallback?.Invoke(this, contactPoint);
            Destroy(gameObject);
        }

        private float GetWorldSweepRadius()
        {
            if (hitCollider != null)
            {
                Bounds bounds = hitCollider.bounds;
                return Mathf.Max(0.025f, Mathf.Max(bounds.extents.x, bounds.extents.y));
            }

            return 0.05f;
        }
    }
}
