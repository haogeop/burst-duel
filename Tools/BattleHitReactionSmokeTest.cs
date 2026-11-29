using System;
using BurstDuel.Battle;

public static class BattleHitReactionSmokeTest
{
    public static void Main()
    {
        ProjectileImpactProfile standard = ProjectileImpactProfile.Standard;
        HitReactionProfile head = BattleHitReactionRules.Resolve(HitZoneType.Head, standard);
        HitReactionProfile body = BattleHitReactionRules.Resolve(HitZoneType.Body, standard);
        HitReactionProfile leg = BattleHitReactionRules.Resolve(HitZoneType.Leg, standard);

        if (head.reactionType != HitReactionType.Launch)
        {
            throw new InvalidOperationException("Head hits must launch the target.");
        }

        if (body.reactionType != HitReactionType.Knockdown)
        {
            throw new InvalidOperationException("Body hits must knock the target down.");
        }

        if (leg.reactionType != HitReactionType.Stagger)
        {
            throw new InvalidOperationException("Leg hits must use the light stagger reaction.");
        }

        if (head.verticalImpulse <= body.verticalImpulse
            || body.verticalImpulse <= leg.verticalImpulse)
        {
            throw new InvalidOperationException("Hit reaction lift must rank head > body > leg.");
        }

        ProjectileImpactProfile heavyProjectile = new ProjectileImpactProfile
        {
            forceMultiplier = 1.5f,
            liftMultiplier = 1.25f,
            torqueMultiplier = 1.1f,
            durationMultiplier = 1.2f,
            allowLaunch = true,
        };
        HitReactionProfile heavyHead = BattleHitReactionRules.Resolve(
            HitZoneType.Head,
            heavyProjectile);

        if (heavyHead.verticalImpulse <= head.verticalImpulse
            || heavyHead.torqueImpulse <= head.torqueImpulse
            || heavyHead.recoverySeconds <= head.recoverySeconds)
        {
            throw new InvalidOperationException(
                "Projectile impact profile must modify the physical reaction.");
        }

        ProjectileImpactProfile noLaunchProjectile = new ProjectileImpactProfile
        {
            forceMultiplier = 1f,
            liftMultiplier = 1f,
            torqueMultiplier = 1f,
            durationMultiplier = 1f,
            allowLaunch = false,
        };
        HitReactionProfile groundedHead = BattleHitReactionRules.Resolve(
            HitZoneType.Head,
            noLaunchProjectile);

        if (groundedHead.reactionType == HitReactionType.Launch
            || groundedHead.verticalImpulse >= head.verticalImpulse)
        {
            throw new InvalidOperationException(
                "A projectile that disallows launch must downgrade head reaction.");
        }

        Console.WriteLine("Battle hit reaction smoke test passed.");
    }
}
