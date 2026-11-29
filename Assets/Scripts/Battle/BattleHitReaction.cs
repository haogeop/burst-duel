using System;
using UnityEngine;

namespace BurstDuel.Battle
{
    public enum HitReactionType
    {
        Stagger,
        Knockdown,
        Launch,
    }

    [Serializable]
    public struct ProjectileImpactProfile
    {
        [Min(0f)] public float forceMultiplier;
        [Min(0f)] public float liftMultiplier;
        [Min(0f)] public float torqueMultiplier;
        [Min(0f)] public float durationMultiplier;
        public bool allowLaunch;

        public static ProjectileImpactProfile Standard => new ProjectileImpactProfile
        {
            forceMultiplier = 1f,
            liftMultiplier = 1f,
            torqueMultiplier = 1f,
            durationMultiplier = 1f,
            allowLaunch = true,
        };

        public ProjectileImpactProfile Sanitized()
        {
            if (forceMultiplier <= 0f
                && liftMultiplier <= 0f
                && torqueMultiplier <= 0f
                && durationMultiplier <= 0f)
            {
                return Standard;
            }

            ProjectileImpactProfile result = this;
            result.forceMultiplier = Mathf.Max(0f, result.forceMultiplier);
            result.liftMultiplier = Mathf.Max(0f, result.liftMultiplier);
            result.torqueMultiplier = Mathf.Max(0f, result.torqueMultiplier);
            result.durationMultiplier = Mathf.Max(0.1f, result.durationMultiplier);
            return result;
        }
    }

    [Serializable]
    public struct HitReactionProfile
    {
        public HitReactionType reactionType;
        [Min(0f)] public float horizontalImpulse;
        [Min(0f)] public float verticalImpulse;
        [Min(0f)] public float torqueImpulse;
        [Min(0.05f)] public float recoverySeconds;
        [Min(0f)] public float gravityScale;

        public string DisplayName
        {
            get
            {
                switch (reactionType)
                {
                    case HitReactionType.Launch:
                        return "击飞";
                    case HitReactionType.Knockdown:
                        return "击倒";
                    default:
                        return "踉跄";
                }
            }
        }

        public HitReactionProfile Sanitized()
        {
            HitReactionProfile result = this;
            result.horizontalImpulse = Mathf.Max(0f, result.horizontalImpulse);
            result.verticalImpulse = Mathf.Max(0f, result.verticalImpulse);
            result.torqueImpulse = Mathf.Max(0f, result.torqueImpulse);
            result.recoverySeconds = Mathf.Max(0.05f, result.recoverySeconds);
            result.gravityScale = Mathf.Max(0f, result.gravityScale);
            return result;
        }

        public HitReactionProfile ApplyProjectileImpact(ProjectileImpactProfile projectileImpact)
        {
            HitReactionProfile result = Sanitized();
            ProjectileImpactProfile impact = projectileImpact.Sanitized();

            result.horizontalImpulse *= impact.forceMultiplier;
            result.verticalImpulse *= impact.forceMultiplier * impact.liftMultiplier;
            result.torqueImpulse *= impact.forceMultiplier * impact.torqueMultiplier;
            result.recoverySeconds *= impact.durationMultiplier;

            if (result.reactionType == HitReactionType.Launch && !impact.allowLaunch)
            {
                result.reactionType = HitReactionType.Knockdown;
                result.verticalImpulse *= 0.55f;
                result.recoverySeconds = Mathf.Min(result.recoverySeconds, 1.05f);
            }

            return result.Sanitized();
        }

        public HitReactionProfile ScaleImpulse(float multiplier)
        {
            HitReactionProfile result = this;
            float safeMultiplier = Mathf.Max(0f, multiplier);
            result.horizontalImpulse *= safeMultiplier;
            result.verticalImpulse *= safeMultiplier;
            result.torqueImpulse *= safeMultiplier;
            return result.Sanitized();
        }
    }

    public static class BattleHitReactionRules
    {
        public static HitReactionProfile ForZone(HitZoneType zoneType)
        {
            switch (zoneType)
            {
                case HitZoneType.Head:
                    return new HitReactionProfile
                    {
                        reactionType = HitReactionType.Launch,
                        horizontalImpulse = 3.4f,
                        verticalImpulse = 5.2f,
                        torqueImpulse = 3.0f,
                        recoverySeconds = 1.25f,
                        gravityScale = 1.1f,
                    };
                case HitZoneType.Leg:
                    return new HitReactionProfile
                    {
                        reactionType = HitReactionType.Stagger,
                        horizontalImpulse = 1.0f,
                        verticalImpulse = 0.9f,
                        torqueImpulse = 0.45f,
                        recoverySeconds = 0.5f,
                        gravityScale = 1.25f,
                    };
                case HitZoneType.Arm:
                    return new HitReactionProfile
                    {
                        reactionType = HitReactionType.Stagger,
                        horizontalImpulse = 1.35f,
                        verticalImpulse = 1.15f,
                        torqueImpulse = 0.7f,
                        recoverySeconds = 0.58f,
                        gravityScale = 1.2f,
                    };
                default:
                    return new HitReactionProfile
                    {
                        reactionType = HitReactionType.Knockdown,
                        horizontalImpulse = 2.2f,
                        verticalImpulse = 3.0f,
                        torqueImpulse = 1.8f,
                        recoverySeconds = 0.9f,
                        gravityScale = 1.15f,
                    };
            }
        }

        public static HitReactionProfile Resolve(
            HitZoneType zoneType,
            ProjectileImpactProfile projectileImpact)
        {
            return ForZone(zoneType).ApplyProjectileImpact(projectileImpact);
        }

        public static string GetDescription(HitReactionType reactionType)
        {
            switch (reactionType)
            {
                case HitReactionType.Launch:
                    return "击飞";
                case HitReactionType.Knockdown:
                    return "击倒";
                default:
                    return "踉跄";
            }
        }
    }
}
