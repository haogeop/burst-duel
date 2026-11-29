using System;
using UnityEngine;

namespace BurstDuel.Battle
{
    /// <summary>
    /// Procedural skeletal driver for the placeholder fighters.
    ///
    /// The prefab is authored as a plain Transform hierarchy where every limb
    /// segment's pivot sits on its PROXIMAL joint (shoulder / elbow / hip /
    /// knee). Rotating a parent therefore swings the whole chain the way a real
    /// joint does, which is the standard 2D cutout-animation rig used by games
    /// like Worms and Scorched Earth.
    ///
    /// Everything is driven from code rather than an Animator controller so the
    /// prototype can blend poses continuously (charge amount, throw follow
    /// through, knockback flail) without authoring animation clips per state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CombatantRig : MonoBehaviour
    {
        /// <summary>High level pose the rig blends between.</summary>
        public enum RigPose
        {
            Idle,
            Charging,
            Throwing,
            Recoil,
            Hit,
            Downed,
        }

        [Header("Joints")]
        [SerializeField] private Transform root;
        [SerializeField] private Transform hips;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField] private Transform frontUpperArm;
        [SerializeField] private Transform frontForeArm;
        [SerializeField] private Transform frontHand;
        [SerializeField] private Transform backUpperArm;
        [SerializeField] private Transform backForeArm;
        [SerializeField] private Transform bow;
        [SerializeField] private Transform frontThigh;
        [SerializeField] private Transform frontShin;
        [SerializeField] private Transform frontFoot;
        [SerializeField] private Transform backThigh;
        [SerializeField] private Transform backShin;
        [SerializeField] private Transform backFoot;
        [SerializeField] private Transform cannonMuzzle;

        [Header("Proportions")]
        [Tooltip("Total standing height in world units, used to scale the pose maths.")]
        [SerializeField] private float bodyHeight = 1.85f;

        [Header("Idle")]
        [SerializeField] private float breathSpeed = 1.9f;
        [SerializeField] private float breathAmount = 2.6f;
        [SerializeField] private float idleSwaySpeed = 0.7f;
        [SerializeField] private float idleSwayAmount = 1.8f;
        [SerializeField] private float idleArmSwing = 5f;

        [Header("Charge")]
        [Tooltip("Torso lean at full draw, in degrees away from the shot direction.")]
        [SerializeField] private float chargeLeanDegrees = 15f;
        [Tooltip("How far the draw hand travels toward the face at full draw.")]
        [SerializeField] private float drawHandDistance = 0.26f;
        [Tooltip("Front arm pushes outward at full draw to brace the bow.")]
        [SerializeField] private float bracePushDistance = 0.1f;
        [SerializeField] private float crouchAtFullCharge = 0.055f;

        [Header("Throw")]
        [SerializeField] private float throwFollowThroughDegrees = -16f;
        [SerializeField] private float throwReturnSpeed = 9f;

        [Header("Recoil (cannon)")]
        [Tooltip("How far the whole body snaps back on the cannon firing, in degrees.")]
        [SerializeField] private float recoilLeanDegrees = 10f;
        [Tooltip("How far the cannon/arm slides back toward the body on firing.")]
        [SerializeField] private float recoilSlideDistance = 0.18f;
        [Tooltip("Seconds the recoil pose holds before easing back to idle.")]
        [SerializeField] private float recoilHoldSeconds = 0.12f;

        [Header("Hit")]
        [SerializeField] private float hitTiltDegrees = 26f;
        [SerializeField] private float hitFlailDegrees = 22f;

        [Header("Downed")]
        [SerializeField] private float downedTiltDegrees = 78f;
        [SerializeField] private float downedSink = 0.3f;

        [Header("Smoothing")]
        [SerializeField] private float poseFollowSpeed = 11f;
        [SerializeField] private float idleFollowSpeed = 6f;

        // Cached neutral pose so poses can always blend back to a known base.
        private Vector3 hipsRestLocal;
        private Vector3 rootRestLocal;
        private Vector3 bowRestLocalPosition;
        private float chargeAmount;
        private float facing = 1f;

        private float leanAngle;
        private float headAngle;
        private float frontShoulderAngle;
        private float frontElbowAngle;
        private float backShoulderAngle;
        private float backElbowAngle;
        private float frontHipAngle;
        private float frontKneeAngle;
        private float backHipAngle;
        private float backKneeAngle;
        private float frontAnkleAngle;
        private float backAnkleAngle;

        private float leanTarget;
        private float headTarget;
        private float frontShoulderTarget;
        private float frontElbowTarget;
        private float backShoulderTarget;
        private float backElbowTarget;
        private float frontHipTarget;
        private float frontKneeTarget;
        private float backHipTarget;
        private float backKneeTarget;
        private float frontAnkleTarget;
        private float backAnkleTarget;
        private float sinkTarget;

        private RigPose pose = RigPose.Idle;
        private float throwHoldTimer;
        private float recoilTimer;
        private float bobPhase;
        private bool wired;
        private bool restCaptured;

        /// <summary>True when the hierarchy was found and poses can be applied.</summary>
        public bool IsWired => wired;

        /// <summary>Where projectiles should visually leave from (cannon muzzle, else bow hand).</summary>
        public Transform MuzzlePoint => cannonMuzzle != null ? cannonMuzzle : (frontHand != null ? frontHand : transform);

        private void Awake()
        {
            ResolveJoints();
        }

        /// <summary>
        /// Looks up every joint by name. Uses a path search so it works no matter
        /// how deep the prefab nesting goes, and tolerates a missing limb (older
        /// prefabs) by simply leaving that slot null.
        /// </summary>
        private void ResolveJoints()
        {
            root = root != null ? root : transform.Find("Rig");
            hips = Pick(root, "Hips");
            torso = Pick(hips, "Torso");
            head = Pick(torso, "Head");

            Transform frontArm = Pick(torso, "FrontUpperArm");
            frontUpperArm = frontArm;
            frontForeArm = Pick(frontArm, "FrontForeArm");
            frontHand = Pick(frontForeArm, "FrontHand");
            bow = Pick(frontForeArm, "Bow");

            Transform backArm = Pick(torso, "BackUpperArm");
            backUpperArm = backArm;
            backForeArm = Pick(backArm, "BackForeArm");

            Transform frontLeg = Pick(hips, "FrontThigh");
            frontThigh = frontLeg;
            frontShin = Pick(frontLeg, "FrontShin");
            frontFoot = Pick(frontShin, "FrontFoot");

            Transform backLeg = Pick(hips, "BackThigh");
            backThigh = backLeg;
            backShin = Pick(backLeg, "BackShin");
            backFoot = Pick(backShin, "BackFoot");

            // Cannon muzzle (player only): where the muzzle flash and shell leave
            // from. Optional — falls back to the front hand for bow fighters.
            cannonMuzzle = Pick(frontHand, "Muzzle Point");
            if (cannonMuzzle == null) cannonMuzzle = Pick(frontHand, "Muzzle Tip");

            CaptureRestPose();

            // The rig is only usable if we found the torso and at least one leg.
            wired = torso != null && (frontThigh != null || backThigh != null);
        }

        /// <summary>
        /// Snapshots the authored rest pose once so every pose offset is relative
        /// to the prefab layout instead of hard-coded numbers.
        /// </summary>
        private void CaptureRestPose()
        {
            if (root != null) rootRestLocal = root.localPosition;
            if (hips != null) hipsRestLocal = hips.localPosition;
            if (bow != null) bowRestLocalPosition = bow.localPosition;
            restCaptured = true;
        }

        private static Transform Pick(Transform parent, string childName)
        {
            if (parent == null) return null;
            Transform direct = parent.Find(childName);
            if (direct != null) return direct;

            // Fall back to a recursive name search for deeper nesting.
            Transform[] all = parent.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == childName) return all[i];
            }

            return null;
        }

        /// <summary>
        /// Drives the bow draw. <paramref name="power01"/> is 0..1 draw strength.
        /// Kept signature-compatible with the old Combatant.SetAimPose call sites.
        /// </summary>
        public void SetCharge(bool active, float power01, float facingSign = 1f)
        {
            facing = facingSign >= 0f ? 1f : -1f;
            chargeAmount = active ? Mathf.Clamp01(power01) : 0f;
            if (!active) pose = RigPose.Idle;
            else if (pose != RigPose.Throwing) pose = RigPose.Charging;
            RecomputeTargets();
        }

        /// <summary>Snap forward on release, then relax back to idle.</summary>
        public void PlayThrow(float power01 = 1f)
        {
            pose = RigPose.Throwing;
            chargeAmount = Mathf.Clamp01(power01);
            // Hold the follow-through briefly so the snap is readable, then ease home.
            throwHoldTimer = 0.09f + 0.07f * chargeAmount;
            RecomputeTargets();
        }

        /// <summary>
        /// Cannon recoil: the whole body snaps back against the shot, the cannon
        /// slides toward the body, then everything eases home. Distinct from the
        /// bow throw — a cannon pushes the shooter instead of snapping forward.
        /// </summary>
        public void PlayRecoil(float power01 = 1f)
        {
            pose = RigPose.Recoil;
            chargeAmount = Mathf.Clamp01(power01);
            recoilTimer = recoilHoldSeconds + 0.06f * chargeAmount;
            RecomputeTargets();
        }

        /// <summary>Called by Combatant when a hit reaction starts.</summary>
        public void PlayHitReaction(float directionSign)
        {
            facing = directionSign >= 0f ? 1f : -1f;
            pose = RigPose.Hit;
            RecomputeTargets();
        }

        /// <summary>Called by Combatant when a hit reaction ends and the fighter stands back up.</summary>
        public void ClearReaction()
        {
            pose = RigPose.Idle;
            RecomputeTargets();
        }

        /// <summary>Lying pose for the defeated state.</summary>
        public void SetDowned(bool downed)
        {
            pose = downed ? RigPose.Downed : RigPose.Idle;
            chargeAmount = 0f;
            RecomputeTargets();
        }

        private void Update()
        {
            if (!wired || !restCaptured) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Tick(dt);
        }

        /// <summary>
        /// Advances the rig by <paramref name="dt"/> seconds. Split out from
        /// Update so the pose can also be stepped deterministically (editor
        /// previews, tests) instead of only while the game loop runs.
        /// </summary>
        public void Tick(float dt)
        {
            if (!wired || !restCaptured) return;
            if (dt <= 0f) return;

            if (throwHoldTimer > 0f)
            {
                throwHoldTimer -= dt;
                if (throwHoldTimer <= 0f)
                {
                    pose = RigPose.Idle;
                    chargeAmount = 0f;
                    RecomputeTargets();
                }
            }

            if (recoilTimer > 0f)
            {
                recoilTimer -= dt;
                if (recoilTimer <= 0f)
                {
                    pose = RigPose.Idle;
                    chargeAmount = 0f;
                    RecomputeTargets();
                }
            }

            float speed = pose == RigPose.Idle ? idleFollowSpeed : poseFollowSpeed;
            float t = 1f - Mathf.Exp(-speed * dt);

            leanAngle = Mathf.LerpAngle(leanAngle, leanTarget, t);
            headAngle = Mathf.LerpAngle(headAngle, headTarget, t);
            frontShoulderAngle = Mathf.LerpAngle(frontShoulderAngle, frontShoulderTarget, t);
            frontElbowAngle = Mathf.LerpAngle(frontElbowAngle, frontElbowTarget, t);
            backShoulderAngle = Mathf.LerpAngle(backShoulderAngle, backShoulderTarget, t);
            backElbowAngle = Mathf.LerpAngle(backElbowAngle, backElbowTarget, t);
            frontHipAngle = Mathf.LerpAngle(frontHipAngle, frontHipTarget, t);
            frontKneeAngle = Mathf.LerpAngle(frontKneeAngle, frontKneeTarget, t);
            backHipAngle = Mathf.LerpAngle(backHipAngle, backHipTarget, t);
            backKneeAngle = Mathf.LerpAngle(backKneeAngle, backKneeTarget, t);
            frontAnkleAngle = Mathf.LerpAngle(frontAnkleAngle, frontAnkleTarget, t);
            backAnkleAngle = Mathf.LerpAngle(backAnkleAngle, backAnkleTarget, t);

            ApplyPose(dt);
        }

        /// <summary>
        /// Translates the current pose state into concrete joint angles. Angles are
        /// authored in a right-facing rig space and multiplied by <see cref="facing"/>
        /// so the same numbers mirror correctly for the left-facing enemy.
        /// </summary>
        private void RecomputeTargets()
        {
            float f = facing;
            float u = bodyHeight / 1.85f; // uniform scale so taller fighters bend proportionally

            switch (pose)
            {
                case RigPose.Charging:
                    ApplyChargeTargets(f, u);
                    break;

                case RigPose.Throwing:
                    // Overshoot forward past neutral, arms snapping open.
                    leanTarget = throwFollowThroughDegrees * u * f;
                    headTarget = -6f * u * f;
                    frontShoulderTarget = -34f * u * f;
                    frontElbowTarget = -12f * u * f;
                    backShoulderTarget = 26f * u * f;
                    backElbowTarget = -18f * u * f;
                    frontHipTarget = 9f * u * f;
                    frontKneeTarget = -6f * u * f;
                    backHipTarget = -12f * u * f;
                    backKneeTarget = 16f * u * f;
                    frontAnkleTarget = -3f * u * f;
                    backAnkleTarget = -4f * u * f;
                    sinkTarget = -0.03f * u;
                    break;

                case RigPose.Recoil:
                    // The cannon shoves the body backward: torso snaps back, the
                    // front (cannon) arm tucks toward the body, the rear leg braces.
                    // Mirrors the throw's follow-through but pushes the other way.
                    leanTarget = recoilLeanDegrees * u * f;
                    headTarget = -6f * u * f;
                    frontShoulderTarget = -22f * u * f;
                    frontElbowTarget = 14f * u * f;
                    backShoulderTarget = -18f * u * f;
                    backElbowTarget = 22f * u * f;
                    frontHipTarget = -8f * u * f;
                    frontKneeTarget = 8f * u * f;
                    backHipTarget = 14f * u * f;
                    backKneeTarget = -18f * u * f;
                    frontAnkleTarget = 3f * u * f;
                    backAnkleTarget = 4f * u * f;
                    sinkTarget = -0.04f * u;
                    break;

                case RigPose.Hit:
                    // Lean away from the impact and let the arms trail behind.
                    leanTarget = hitTiltDegrees * u * f;
                    headTarget = hitTiltDegrees * 0.6f * u * f;
                    frontShoulderTarget = hitFlailDegrees * u * f;
                    frontElbowTarget = -hitFlailDegrees * 0.5f * u * f;
                    backShoulderTarget = hitFlailDegrees * 0.8f * u * f;
                    backElbowTarget = -hitFlailDegrees * 0.4f * u * f;
                    frontHipTarget = -16f * u * f;
                    frontKneeTarget = 20f * u * f;
                    backHipTarget = 22f * u * f;
                    backKneeTarget = -14f * u * f;
                    frontAnkleTarget = -10f * u * f;
                    backAnkleTarget = -12f * u * f;
                    sinkTarget = -0.06f * u;
                    break;

                case RigPose.Downed:
                    leanTarget = downedTiltDegrees * f;
                    headTarget = 0f;
                    frontShoulderTarget = 68f * f;
                    frontElbowTarget = -24f * f;
                    backShoulderTarget = 74f * f;
                    backElbowTarget = -30f * f;
                    frontHipTarget = 22f * f;
                    frontKneeTarget = -54f * f;
                    backHipTarget = 16f * f;
                    backKneeTarget = -44f * f;
                    frontAnkleTarget = 26f * f;
                    backAnkleTarget = 22f * f;
                    sinkTarget = -downedSink;
                    break;

                default:
                    leanTarget = 0f;
                    headTarget = 0f;
                    frontShoulderTarget = 0f;
                    frontElbowTarget = 0f;
                    backShoulderTarget = 0f;
                    backElbowTarget = 0f;
                    frontHipTarget = 0f;
                    frontKneeTarget = 0f;
                    backHipTarget = 0f;
                    backKneeTarget = 0f;
                    frontAnkleTarget = 0f;
                    backAnkleTarget = 0f;
                    sinkTarget = 0f;
                    break;
            }
        }

        /// <summary>
        /// The draw pose. Two things sell the effort: the torso leans back in
        /// proportion to the pull, and the draw hand travels toward the face while
        /// the bow arm straightens and braces. The rear leg bends to absorb the
        /// weight shift, which is what stops the whole figure looking like a plank.
        /// </summary>
        private void ApplyChargeTargets(float f, float u)
        {
            float p = chargeAmount;

            leanTarget = chargeLeanDegrees * p * f;
            // Eyes stay level-ish with the shot line instead of tipping with the torso.
            headTarget = -chargeLeanDegrees * 0.55f * p * f;

            // Bow arm: extends toward the target as the draw deepens.
            frontShoulderTarget = -8f * p * f;
            frontElbowTarget = 5f * p * f;

            // Draw arm: pulls back toward the cheek, elbow rising like a real anchor.
            backShoulderTarget = 22f * p * f;
            backElbowTarget = -46f * p * f;

            // Braced stance: front leg forward and straight, rear leg folded.
            frontHipTarget = 12f * p * f;
            frontKneeTarget = -4f * p * f;
            backHipTarget = -16f * p * f;
            backKneeTarget = 26f * p * f;
            frontAnkleTarget = -6f * p * f;
            backAnkleTarget = -8f * p * f;

            sinkTarget = -crouchAtFullCharge * p * u;
        }

        private void ApplyPose(float dt)
        {
            float u = bodyHeight / 1.85f;
            float f = facing;

            // --- Breathing / idle sway -----------------------------------------
            // NOTE: these are ADDITIVE OFFSETS applied on top of the smoothed
            // angles, never written back into the targets. Accumulating into the
            // targets instead makes every idle frame drift further and further.
            float leanApply = leanAngle;
            float frontShoulderApply = frontShoulderAngle;
            float backShoulderApply = backShoulderAngle;
            float headApply = headAngle;

            if (pose == RigPose.Idle)
            {
                bobPhase += dt * breathSpeed;
                float breath = Mathf.Sin(bobPhase);
                float sway = Mathf.Sin(bobPhase * (idleSwaySpeed / Mathf.Max(0.01f, breathSpeed)) + 0.9f);

                // Scaled by how relaxed we are: a charging fighter breathes shallower.
                float relax = 1f - chargeAmount;
                leanApply += sway * idleSwayAmount * 0.35f * relax;
                frontShoulderApply += breath * idleArmSwing * 0.4f * relax;
                backShoulderApply += breath * idleArmSwing * 0.25f * relax;
                headApply += breath * 1.4f * relax;

                // Vertical bob: the whole rig rises and falls a little.
                float bob = breath * 0.012f * relax * u;
                if (root != null) root.localPosition = rootRestLocal + new Vector3(0f, bob, 0f);
            }
            else if (root != null)
            {
                root.localPosition = rootRestLocal;
            }

            // --- Joint rotations ------------------------------------------------
            if (hips != null)
            {
                hips.localRotation = Quaternion.Euler(0f, 0f, leanApply * f);
                hips.localPosition = hipsRestLocal + new Vector3(0f, sinkTarget, 0f);
            }

            if (torso != null) torso.localRotation = Quaternion.Euler(0f, 0f, -leanApply * 0.35f * f);
            if (head != null) head.localRotation = Quaternion.Euler(0f, 0f, headApply * f);

            if (frontUpperArm != null) frontUpperArm.localRotation = Quaternion.Euler(0f, 0f, frontShoulderApply * f);
            if (frontForeArm != null) frontForeArm.localRotation = Quaternion.Euler(0f, 0f, frontElbowAngle * f);
            if (backUpperArm != null) backUpperArm.localRotation = Quaternion.Euler(0f, 0f, backShoulderApply * f);
            if (backForeArm != null) backForeArm.localRotation = Quaternion.Euler(0f, 0f, backElbowAngle * f);

            if (frontThigh != null) frontThigh.localRotation = Quaternion.Euler(0f, 0f, frontHipAngle * f);
            if (frontShin != null) frontShin.localRotation = Quaternion.Euler(0f, 0f, frontKneeAngle * f);
            if (frontFoot != null) frontFoot.localRotation = Quaternion.Euler(0f, 0f, frontAnkleAngle * f);

            if (backThigh != null) backThigh.localRotation = Quaternion.Euler(0f, 0f, backHipAngle * f);
            if (backShin != null) backShin.localRotation = Quaternion.Euler(0f, 0f, backKneeAngle * f);
            if (backFoot != null) backFoot.localRotation = Quaternion.Euler(0f, 0f, backAnkleAngle * f);

            // --- Bow string pull / cannon recoil slide --------------------------
            // The string nock slides toward the draw hand; the cannon slides back
            // toward the body when it fires, then returns to rest.
            if (bow != null)
            {
                float pull;
                if (pose == RigPose.Recoil)
                {
                    pull = recoilSlideDistance * chargeAmount;
                }
                else
                {
                    pull = pose == RigPose.Charging ? chargeAmount : (pose == RigPose.Throwing ? 0.15f : 0f);
                    pull *= drawHandDistance;
                }

                Vector3 rest = bowRestLocalPosition;
                bow.localPosition = rest + new Vector3(-pull * facing, 0f, 0f);
            }
        }

        /// <summary>
        /// Reads a hip and bow position once at startup so poses can offset from
        /// the authored rest pose instead of hard-coding numbers.
        /// </summary>
        private void Start()
        {
            if (!wired) ResolveJoints();
            CaptureRestPose();
        }

        /// <summary>
        /// Snaps the rig straight back to neutral with no blending. Used on
        /// respawn / teleport, where easing from the previous pose would look
        /// wrong and can leave joints stranded mid-rotation.
        /// </summary>
        public void ResetToIdle()
        {
            pose = RigPose.Idle;
            chargeAmount = 0f;
            throwHoldTimer = 0f;
            recoilTimer = 0f;
            bobPhase = 0f;
            RecomputeTargets();

            // Zero both the targets AND the smoothed values, otherwise the next
            // frame lerps from wherever the joints happened to be.
            leanAngle = leanTarget;
            headAngle = headTarget;
            frontShoulderAngle = frontShoulderTarget;
            frontElbowAngle = frontElbowTarget;
            backShoulderAngle = backShoulderTarget;
            backElbowAngle = backElbowTarget;
            frontHipAngle = frontHipTarget;
            frontKneeAngle = frontKneeTarget;
            backHipAngle = backHipTarget;
            backKneeAngle = backKneeTarget;
            frontAnkleAngle = frontAnkleTarget;
            backAnkleAngle = backAnkleTarget;

            if (root != null) root.localPosition = rootRestLocal;
            if (hips != null) hips.localPosition = hipsRestLocal;
            ApplyPose(0f);
        }
    }
}