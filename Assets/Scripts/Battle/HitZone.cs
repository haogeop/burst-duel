using UnityEngine;

namespace BurstDuel.Battle
{
    public enum HitZoneType
    {
        Body,
        Head,
        Arm,
        Leg,
    }

    public sealed class HitZone : MonoBehaviour
    {
        [SerializeField] private Combatant owner;
        [SerializeField] private HitZoneType zoneType = HitZoneType.Body;
        [SerializeField] private float damageMultiplier = 1f;
        [SerializeField] private HitReactionProfile reactionProfile;

        public Combatant Owner => owner;
        public HitZoneType ZoneType => zoneType;
        public float DamageMultiplier => Mathf.Max(0f, damageMultiplier);
        public HitReactionProfile ReactionProfile
        {
            get
            {
                if (reactionProfile.horizontalImpulse <= 0f
                    && reactionProfile.verticalImpulse <= 0f
                    && reactionProfile.torqueImpulse <= 0f
                    && reactionProfile.recoverySeconds <= 0f)
                {
                    return BattleHitReactionRules.ForZone(zoneType);
                }

                return reactionProfile.Sanitized();
            }
        }

        public void Configure(Combatant zoneOwner, HitZoneType type, float multiplier)
        {
            owner = zoneOwner;
            zoneType = type;
            damageMultiplier = Mathf.Max(0f, multiplier);
            reactionProfile = BattleHitReactionRules.ForZone(type);
        }

        public void Configure(
            Combatant zoneOwner,
            HitZoneType type,
            float multiplier,
            HitReactionProfile customReactionProfile)
        {
            owner = zoneOwner;
            zoneType = type;
            damageMultiplier = Mathf.Max(0f, multiplier);
            reactionProfile = customReactionProfile.Sanitized();
        }

        public HitReactionProfile ResolveReaction(ProjectileImpactProfile projectileImpact)
        {
            return ReactionProfile.ApplyProjectileImpact(projectileImpact);
        }

        private void Reset()
        {
            owner = GetComponentInParent<Combatant>();
            reactionProfile = BattleHitReactionRules.ForZone(zoneType);
        }
    }
}
