using System;
using System.Collections;
using UnityEngine;

namespace BurstDuel.Battle
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class Combatant : MonoBehaviour
    {
        [SerializeField] private string combatantId = "combatant";
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private float projectileSpeedMultiplier = 1f;
        [SerializeField] private Transform launchPoint;
        [SerializeField] private Vector2 physicsColliderSize = new Vector2(0.78f, 0.28f);
        [SerializeField] private Vector2 physicsColliderOffset = Vector2.zero;
        [SerializeField] private Transform armVisual;
        [SerializeField] private Transform bowVisual;
        [SerializeField] private CombatantRig rig;
        [SerializeField] private Vector2 armRestLocalPosition = new Vector2(0.48f, 0.95f);
        [SerializeField] private Vector2 bowRestLocalPosition = new Vector2(0.78f, 1.02f);
        [SerializeField] private float aimLeanDegrees = 14f;
        [SerializeField] private float armPullDistance = 0.34f;
        [SerializeField] private float bowPullDistance = 0.26f;

        public event Action<Combatant> Defeated;
        public event Action<Combatant, int> Damaged;

        public string CombatantId => combatantId;
        public int MaxHealth => maxHealth;
        public int Health { get; private set; }
        public bool IsDefeated => Health <= 0;
        public float ProjectileSpeedMultiplier => Mathf.Max(0.1f, projectileSpeedMultiplier);
        public Transform LaunchPoint => launchPoint != null ? launchPoint : transform;
        public bool IsReacting { get; private set; }
        public HitReactionType CurrentReactionType { get; private set; } = HitReactionType.Stagger;

        private Rigidbody2D physicsBody;
        private BoxCollider2D physicsCollider;
        private BattleTerrainProfile terrainProfile;
        private Coroutine recoveryRoutine;
        private bool isAiming;
        private float aimPower;
        private float facingSign = 1f;

        private void Awake()
        {
            EnsurePhysicsBody();
            EnsureLaunchPoint();
            EnsureAimVisuals();
            Health = maxHealth;
        }

        /// <summary>
        /// Caches the arm/bow transforms used by the aiming pose. Falls back to a
        /// name lookup so existing prefabs keep working without re-authoring.
        /// </summary>
        private void EnsureAimVisuals()
        {
            if (rig == null)
            {
                rig = GetComponent<CombatantRig>();
            }

            if (armVisual == null)
            {
                armVisual = transform.Find("Arm Visual");
            }

            if (bowVisual == null)
            {
                bowVisual = transform.Find("Bow Visual");
            }

            if (armVisual != null)
            {
                armRestLocalPosition = armVisual.localPosition;
            }

            if (bowVisual != null)
            {
                bowRestLocalPosition = bowVisual.localPosition;
            }
        }

        /// <summary>
        /// Drives the "drawing the bow" pose while the player drags to aim.
        /// <paramref name="power01"/> is 0..1 pull strength; pass <= 0 to relax.
        /// The body leans back and the arm/bow pull toward the player, which reads
        /// as effort at a glance instead of relying on the numeric HUD readout.
        /// </summary>
        public void SetAimPose(bool active, float power01, float facingSign = 1f)
        {
            float safePower = active ? Mathf.Clamp01(power01) : 0f;
            bool unchanged = isAiming == active
                && Mathf.Approximately(aimPower, safePower)
                && Mathf.Approximately(this.facingSign, facingSign >= 0f ? 1f : -1f);

            this.facingSign = facingSign >= 0f ? 1f : -1f;
            if (unchanged) return;

            isAiming = active;
            aimPower = safePower;
            ApplyAimPose();
        }

        private void ApplyAimPose()
        {
            if (transform == null) return;

            // Preferred path: hand the draw off to the articulated rig, which can
            // bend the elbow, crouch the legs and shift the weight properly. The
            // legacy offset-based path below only runs for prefabs built before the
            // rig existed.
            if (rig != null && rig.IsWired)
            {
                rig.SetCharge(isAiming, aimPower, facingSign);
                return;
            }

            if (!isAiming || IsReacting)
            {
                transform.localRotation = Quaternion.identity;
                if (armVisual != null)
                {
                    armVisual.localPosition = armRestLocalPosition;
                }

                if (bowVisual != null)
                {
                    bowVisual.localPosition = bowRestLocalPosition;
                }

                return;
            }

            // Lean away from the shot direction, scaled by how hard we pull.
            transform.localRotation = Quaternion.Euler(0f, 0f, aimLeanDegrees * aimPower * -facingSign);

            if (armVisual != null)
            {
                armVisual.localPosition = armRestLocalPosition
                    + new Vector2(-armPullDistance * aimPower * facingSign, 0f);
            }

            if (bowVisual != null)
            {
                bowVisual.localPosition = bowRestLocalPosition
                    + new Vector2(-bowPullDistance * aimPower * facingSign, 0f);
            }
        }

        /// <summary>
        /// Plays the release follow-through. Separate from <see cref="SetAimPose"/>
        /// so the shot snaps forward instead of snapping back to neutral.
        /// </summary>
        public void PlayThrowAnimation(float power01 = 1f)
        {
            if (rig != null && rig.IsWired)
            {
                rig.PlayThrow(power01);
            }
        }

        /// <summary>
        /// Plays the cannon recoil (body snaps back, cannon slides toward the
        /// body). Used for the player's 意大利炮 instead of the bow throw.
        /// </summary>
        public void PlayRecoilAnimation(float power01 = 1f)
        {
            if (rig != null && rig.IsWired)
            {
                rig.PlayRecoil(power01);
            }
        }

        /// <summary>
        /// The cannon muzzle in world space (falls back to the rig muzzle, then the
        /// launch point). Used for muzzle flash and shell spawn.
        /// </summary>
        public Transform MuzzleWorldPoint
        {
            get
            {
                if (rig != null && rig.IsWired && rig.MuzzlePoint != null)
                {
                    return rig.MuzzlePoint;
                }

                return LaunchPoint;
            }
        }

        /// <summary>
        /// Wires the articulated rig used for aiming / hit / downed poses. Called
        /// by the prefab builder and safe to call repeatedly.
        /// </summary>
        public void SetRig(CombatantRig value)
        {
            rig = value;
        }

        private void EnsureLaunchPoint()
        {
            if (launchPoint != null) return;

            Transform found = transform.Find("Launch Point");
            if (found != null)
            {
                launchPoint = found;
            }
        }

        public void Configure(string id, int health, Transform launch, float speedMultiplier = 1f)
        {
            EnsurePhysicsBody();
            EnsureLaunchPoint();
            combatantId = id;
            maxHealth = Mathf.Max(1, health);
            projectileSpeedMultiplier = Mathf.Max(0.1f, speedMultiplier);
            launchPoint = launch != null ? launch : launchPoint;
            Health = maxHealth;
        }

        public void ResetHealth()
        {
            Health = maxHealth;
        }

        public void SetTerrainProfile(BattleTerrainProfile profile)
        {
            terrainProfile = profile;
        }

        public void PlaceAt(Vector3 position)
        {
            EnsurePhysicsBody();
            ResetPhysicsState();

            Vector3 safePosition = position;
            if (terrainProfile != null)
            {
                safePosition.y = terrainProfile.SampleCharacterY(safePosition.x);
            }

            physicsBody.position = new Vector2(safePosition.x, safePosition.y);
            physicsBody.rotation = 0f;
            transform.position = safePosition;
            transform.rotation = Quaternion.identity;
            isAiming = false;
            ApplyAimPose();
        }

        public void ResetPhysicsState()
        {
            EnsurePhysicsBody();

            if (recoveryRoutine != null)
            {
                StopCoroutine(recoveryRoutine);
                recoveryRoutine = null;
            }

            IsReacting = false;
            CurrentReactionType = HitReactionType.Stagger;
            isAiming = false;
            SetKinematicState();
            if (rig != null && rig.IsWired) rig.ResetToIdle();
            ApplyAimPose();
        }

        public void ApplyHitReaction(HitReactionProfile reaction, Vector2 impactDirection)
        {
            EnsurePhysicsBody();

            HitReactionProfile safeReaction = reaction.Sanitized();
            if (safeReaction.horizontalImpulse <= 0f
                && safeReaction.verticalImpulse <= 0f
                && safeReaction.torqueImpulse <= 0f)
            {
                return;
            }

            if (recoveryRoutine != null)
            {
                StopCoroutine(recoveryRoutine);
            }

            // Getting hit cancels any aiming pose — the fighter reacts, not aims.
            isAiming = false;
            ApplyAimPose();

            IsReacting = true;
            CurrentReactionType = safeReaction.reactionType;
            // Let Unity resolve the airborne motion and slope contact during the reaction.
            physicsBody.bodyType = RigidbodyType2D.Dynamic;
            physicsBody.gravityScale = safeReaction.gravityScale;
            // Freeze rotation: the coroutine owns the "tip over / stand up" angle,
            // while physics only drives position (knockback + launch arc).
            physicsBody.constraints = RigidbodyConstraints2D.FreezeRotation;
            physicsBody.WakeUp();

            Vector2 safeDirection = impactDirection.sqrMagnitude > 0.001f
                ? impactDirection.normalized
                : Vector2.right;
            float horizontalSign = Mathf.Abs(safeDirection.x) > 0.05f
                ? Mathf.Sign(safeDirection.x)
                : 1f;

            // The rig leans away from the impact, so it needs the push direction.
            if (rig != null && rig.IsWired)
            {
                rig.PlayHitReaction(horizontalSign);
            }

            Vector2 impulse = new Vector2(
                horizontalSign * safeReaction.horizontalImpulse,
                safeReaction.verticalImpulse);
            physicsBody.AddForce(impulse, ForceMode2D.Impulse);

            // NOTE: no AddTorque here. A raw angular impulse keeps the character
            // spinning forever ("转圈"), which looks wrong. Instead the character
            // tips over to a fixed lying angle (a clean "摔倒") and stays there
            // until recovery, handled by the coroutine below.

            recoveryRoutine = StartCoroutine(RecoverFromReaction(safeReaction, horizontalSign));
        }

        public void SetMaxHealth(int health, bool resetHealth = true)
        {
            maxHealth = Mathf.Max(1, health);
            if (resetHealth)
            {
                Health = maxHealth;
            }
            else
            {
                Health = Mathf.Clamp(Health, 0, maxHealth);
            }
        }

        public void SetProjectileSpeedMultiplier(float speedMultiplier)
        {
            projectileSpeedMultiplier = Mathf.Max(0.1f, speedMultiplier);
        }

        public void ApplyVisualPalette(Color bodyColor, Color accentColor, Color weaponColor)
        {
            CombatantVisualPart[] parts = GetComponentsInChildren<CombatantVisualPart>(true);
            if (parts.Length > 0)
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    SpriteRenderer renderer = parts[i].GetComponent<SpriteRenderer>();
                    if (renderer == null) continue;

                    switch (parts[i].Kind)
                    {
                        case CombatantPartKind.Body:
                            renderer.color = bodyColor;
                            break;
                        case CombatantPartKind.Weapon:
                            renderer.color = weaponColor;
                            break;
                        case CombatantPartKind.Hat:
                        case CombatantPartKind.Arm:
                            renderer.color = accentColor;
                            break;
                    }
                }

                return;
            }

            // Legacy fallback for prefabs without markers: name-based matching.
            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer renderer = renderers[i];
                string lowerName = renderer.gameObject.name.ToLowerInvariant();

                if (lowerName.Contains("body"))
                {
                    renderer.color = bodyColor;
                }
                else if (lowerName.Contains("bow") || lowerName.Contains("weapon"))
                {
                    renderer.color = weaponColor;
                }
                else if (lowerName.Contains("hat") || lowerName.Contains("arm"))
                {
                    renderer.color = accentColor;
                }
            }
        }

        public void ApplyDamage(int amount)
        {
            if (IsDefeated) return;

            int damage = Mathf.Max(0, amount);
            Health = Mathf.Max(0, Health - damage);
            Damaged?.Invoke(this, damage);

            if (IsDefeated)
            {
                if (rig != null && rig.IsWired) rig.SetDowned(true);
                Defeated?.Invoke(this);
            }
        }

        public int Heal(int amount)
        {
            if (IsDefeated) return 0;

            int previousHealth = Health;
            Health = Mathf.Min(maxHealth, Health + Mathf.Max(0, amount));
            return Health - previousHealth;
        }

        public Vector2 ApplyProjectileStats(Vector2 baseVelocity)
        {
            return baseVelocity * ProjectileSpeedMultiplier;
        }

        private void FixedUpdate()
        {
            if (!IsReacting || terrainProfile == null || physicsBody == null) return;

            float margin = 0.45f;
            Vector2 position = physicsBody.position;
            position.x = Mathf.Clamp(
                position.x,
                terrainProfile.StartX + margin,
                terrainProfile.EndX - margin);

            // Terrain barrier: a knocked-back fighter should not fly up a slope
            // taller than itself. If the ground ahead (in the direction of travel)
            // rises sharply above the character, bleed horizontal velocity so the
            // body is caught by the slope instead of riding over the crest.
            Vector2 velocity = physicsBody.linearVelocity;
            if (Mathf.Abs(velocity.x) > 0.15f)
            {
                float direction = Mathf.Sign(velocity.x);
                float lookAhead = 0.35f;
                float aheadX = position.x + direction * lookAhead;
                float currentSurface = terrainProfile.SampleCharacterY(position.x);
                float aheadSurface = terrainProfile.SampleCharacterY(aheadX);
                // The character (with its small foot collider) can only climb a
                // modest rise; anything taller than this counts as a wall.
                float maxClimb = 0.6f;
                if (aheadSurface - currentSurface > maxClimb
                    && position.y < aheadSurface + 0.4f)
                {
                    velocity.x *= 0.35f;
                    if (Mathf.Abs(velocity.x) < 0.2f)
                    {
                        velocity.x = 0f;
                    }

                    physicsBody.linearVelocity = velocity;
                }
            }

            physicsBody.position = position;
        }

        private IEnumerator RecoverFromReaction(HitReactionProfile reaction, float horizontalSign)
        {
            float recovery = Mathf.Max(0.05f, reaction.recoverySeconds);

            // --- 摔倒（击倒/击飞）：躺倒后停住，而不是一直转圈 ---
            // Tip the character over to a fixed lying angle in the direction of the
            // hit, hold it while down, then stand back up. Only knockdown/launch tip
            // over; a stagger just wobbles and rights itself.
            bool tipsOver = reaction.reactionType == HitReactionType.Knockdown
                || reaction.reactionType == HitReactionType.Launch;

            float tipAngle = 0f;
            if (tipsOver)
            {
                // Lie on the side the hit came from. Clamp so it never over-rotates.
                tipAngle = Mathf.Sign(horizontalSign) >= 0f ? -84f : 84f;
            }

            // Phase 1 — tip over quickly (the "摔倒").
            float tipDuration = tipsOver ? Mathf.Min(0.22f, recovery * 0.5f) : 0.08f;
            float tipStart = Time.time;
            float startAngle = NormalizeAngle(transform.eulerAngles.z);
            while (Time.time - tipStart < tipDuration)
            {
                float t = Mathf.Clamp01((Time.time - tipStart) / tipDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f); // easeOutCubic
                SetReactionRotation(Mathf.LerpAngle(startAngle, tipAngle, eased));
                yield return null;
            }
            SetReactionRotation(tipAngle);

            // Phase 2 — stay down until recovery elapses.
            float downRemaining = Mathf.Max(0f, recovery - tipDuration);
            if (downRemaining > 0f)
            {
                yield return new WaitForSeconds(downRemaining);
            }

            // Phase 3 — stand back up.
            float standDuration = tipsOver ? 0.22f : 0.08f;
            float standStart = Time.time;
            float fromAngle = NormalizeAngle(transform.eulerAngles.z);
            while (Time.time - standStart < standDuration)
            {
                float t = Mathf.Clamp01((Time.time - standStart) / standDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                SetReactionRotation(Mathf.LerpAngle(fromAngle, 0f, eased));
                yield return null;
            }

            IsReacting = false;
            recoveryRoutine = null;
            SetKinematicState();
            if (rig != null && rig.IsWired) rig.ClearReaction();

            Vector2 position = physicsBody.position;
            if (terrainProfile != null)
            {
                float margin = 0.45f;
                position.x = Mathf.Clamp(
                    position.x,
                    terrainProfile.StartX + margin,
                    terrainProfile.EndX - margin);
                position.y = terrainProfile.SampleCharacterY(position.x);
            }

            physicsBody.position = position;
            physicsBody.rotation = 0f;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            transform.rotation = Quaternion.identity;
        }

        /// <summary>
        /// Applies a target rotation while keeping the physics body in sync so the
        /// character visually tips over without fighting the rigidbody solver.
        /// </summary>
        private void SetReactionRotation(float angleDegrees)
        {
            // With FreezeRotation the rigidbody ignores rotation, so drive the
            // transform directly for the visual tip-over / stand-up.
            transform.rotation = Quaternion.Euler(0f, 0f, angleDegrees);
        }

        /// <summary>
        /// Normalizes an angle to [-180, 180] so LerpAngle interpolates along the
        /// shortest arc (avoids spinning the long way around).
        /// </summary>
        private static float NormalizeAngle(float angleDegrees)
        {
            angleDegrees %= 360f;
            if (angleDegrees > 180f) angleDegrees -= 360f;
            if (angleDegrees < -180f) angleDegrees += 360f;
            return angleDegrees;
        }

        private void EnsurePhysicsBody()
        {
            if (physicsBody == null)
            {
                physicsBody = GetComponent<Rigidbody2D>();
            }

            if (physicsCollider == null)
            {
                physicsCollider = GetComponent<BoxCollider2D>();
            }

            if (physicsBody == null || physicsCollider == null) return;

            physicsBody.mass = 1f;
            physicsBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            physicsBody.interpolation = RigidbodyInterpolation2D.Interpolate;
            physicsCollider.isTrigger = false;
            physicsCollider.size = physicsColliderSize;
            physicsCollider.offset = physicsColliderOffset;
            SetKinematicState();
        }

        private void SetKinematicState()
        {
            if (physicsBody == null) return;

            physicsBody.bodyType = RigidbodyType2D.Kinematic;
            physicsBody.gravityScale = 0f;
            physicsBody.constraints = RigidbodyConstraints2D.FreezeRotation;
            physicsBody.linearVelocity = Vector2.zero;
            physicsBody.angularVelocity = 0f;
            physicsBody.WakeUp();
        }
    }
}
