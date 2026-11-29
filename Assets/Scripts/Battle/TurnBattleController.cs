using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BurstDuel.Battle
{
    public sealed class TurnBattleController : MonoBehaviour
    {
        [SerializeField] private Combatant player;
        [SerializeField] private Combatant enemy;
        [SerializeField] private Transform helperLaunchPoint;
        [SerializeField] private AimController aimController;
        [SerializeField] private TrajectoryPreview trajectoryPreview;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private BattleHud battleHud;
        [SerializeField] private BattleCameraController cameraController;
        [SerializeField] private BattleVfxController vfxController;
        [SerializeField] private BattleTerrainRenderer terrainRenderer;
        [SerializeField] private BattleBonusZoneRenderer bonusZoneRenderer;
        [SerializeField] private BattlePrototypeConfig battleConfig;

        private readonly List<Projectile> activeProjectiles = new List<Projectile>();
        private readonly List<BattleItemRuntime> itemStates = new List<BattleItemRuntime>();
        private IProgressService progressService;
        private HttpProgressSyncService progressSyncService;
        private IRewardedAdService rewardedAdService;
        private PrototypePlayerProgress progress;
        private Combatant activeCombatant;
        private bool battleActive;
        private bool waitingForProjectile;
        private bool matchEnded;
        private bool subscribed;
        private bool powerShotArmed;
        // Last computed draw strength (0..1), replayed on release so the throw
        // follow-through matches how hard the shot actually was.
        private float lastAimPower;
        private bool helperReady;
        private bool helperAimMode;
        private bool skillAimMode;
        private bool adRewardInProgress;
        private bool isPaused;
        private int playerShieldValue;
        private int enemyShieldValue;
        private int playerTurnsStarted;
        private int enemyTurnsStarted;
        private int skillEnergy;
        private ResolvedStage currentStage;
        private BattleTerrainProfile currentTerrainProfile;
        private int currentTerrainSeed;

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            if (!subscribed) return;

            aimController.AimChanged -= HandleAimChanged;
            aimController.LaunchRequested -= HandleLaunchRequested;
            aimController.DragStarted -= HandleDragStarted;
            aimController.DragEnded -= HandleDragEnded;
            player.Defeated -= HandleDefeated;
            enemy.Defeated -= HandleDefeated;

            aimController.InputBlocker = null;

            if (battleHud != null)
            {
                battleHud.StartBattleRequested -= StartNewMatch;
                battleHud.RetryRequested -= StartNewMatch;
                battleHud.HomeRequested -= ReturnHome;
                battleHud.PauseRequested -= PauseGame;
                battleHud.ResumeRequested -= ResumeGame;
                battleHud.UpgradeRequested -= HandleUpgradeRequested;
                battleHud.AdRewardRequested -= HandleAdRewardRequested;
                battleHud.ItemRequested -= HandleItemRequested;
                battleHud.HelperRequested -= HandleHelperRequested;
                battleHud.SkillRequested -= HandleSkillRequested;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                battleHud.DebugStageJumpRequested -= HandleDebugStageJumpRequested;
#endif
            }

            subscribed = false;
            ResumeTimeScale();
        }

        public void Configure(
            Combatant playerCombatant,
            Combatant enemyCombatant,
            Transform helperLaunch,
            AimController aim,
            TrajectoryPreview preview,
            Projectile projectile,
            BattleHud hud,
            BattleCameraController cameraRig,
            BattlePrototypeConfig config)
        {
            player = playerCombatant;
            enemy = enemyCombatant;
            helperLaunchPoint = helperLaunch;
            aimController = aim;
            trajectoryPreview = preview;
            projectilePrefab = projectile;
            battleHud = hud;
            cameraController = cameraRig;
            battleConfig = config != null ? config : BattlePrototypeConfig.CreateDefault();
            if (vfxController == null)
            {
                vfxController = GetComponent<BattleVfxController>();
            }
            if (terrainRenderer == null)
            {
                terrainRenderer = GetComponent<BattleTerrainRenderer>();
            }
            if (bonusZoneRenderer == null)
            {
                bonusZoneRenderer = GetComponent<BattleBonusZoneRenderer>();
            }
            progressService = new LocalJsonProgressService();
            progressSyncService = new HttpProgressSyncService(battleConfig.progressService);
            rewardedAdService = RewardedAdServiceFactory.Create(battleConfig.rewardedAd);
            progress = progressService.LoadProgress(battleConfig.startingProgress);

            aimController.InputBlocker = battleHud.BlocksAimAt;
            BuildItemStatesFromProgress();
            battleHud.SetItems(itemStates);
            battleHud.SetProgress(progress);
            ApplyProgressStats();
            ApplyStagePreview();
            SyncHudState();
            TrySubscribe();
        }

        private void TrySubscribe()
        {
            if (subscribed || aimController == null || player == null || enemy == null || battleHud == null) return;

            aimController.AimChanged += HandleAimChanged;
            aimController.LaunchRequested += HandleLaunchRequested;
            aimController.DragStarted += HandleDragStarted;
            aimController.DragEnded += HandleDragEnded;
            player.Defeated += HandleDefeated;
            enemy.Defeated += HandleDefeated;
            battleHud.StartBattleRequested += StartNewMatch;
            battleHud.RetryRequested += StartNewMatch;
            battleHud.HomeRequested += ReturnHome;
            battleHud.PauseRequested += PauseGame;
            battleHud.ResumeRequested += ResumeGame;
            battleHud.UpgradeRequested += HandleUpgradeRequested;
            battleHud.AdRewardRequested += HandleAdRewardRequested;
            battleHud.ItemRequested += HandleItemRequested;
            battleHud.HelperRequested += HandleHelperRequested;
            battleHud.SkillRequested += HandleSkillRequested;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            battleHud.DebugStageJumpRequested += HandleDebugStageJumpRequested;
#endif
            subscribed = true;
        }

        private void Start()
        {
            battleActive = false;
            matchEnded = true;
            ApplyProgressStats();
            ApplyStagePreview();
            battleHud.ShowHome(progress);

            if (progressSyncService != null && progressSyncService.IsEnabled)
            {
                StartCoroutine(LoadCloudProgress());
            }
        }

        private IEnumerator LoadCloudProgress()
        {
            PrototypePlayerProgress cloudProgress = null;
            bool loaded = false;

            yield return progressSyncService.LoadProgress(
                progress,
                (result, success, _) =>
                {
                    cloudProgress = result;
                    loaded = success;
                });

            if (!loaded || cloudProgress == null || battleActive) yield break;

            progress = cloudProgress;
            progressService.SaveProgress(progress);
            RefreshProgressDrivenState();
            battleHud.ShowHome(progress);
        }

        private void HandleAimChanged(Vector2 direction, float speed)
        {
            if (!battleActive || activeCombatant != player || waitingForProjectile || matchEnded) return;

            float power = Mathf.InverseLerp(aimController.MinLaunchSpeed, aimController.MaxLaunchSpeed, speed);
            lastAimPower = power;
            Vector2 origin = GetCurrentPlayerShotOrigin();
            Vector2 velocity = ApplyCurrentPlayerShotSpeed(direction * speed);
            float angle = Mathf.Atan2(velocity.y, Mathf.Max(0.001f, Mathf.Abs(velocity.x))) * Mathf.Rad2Deg;

            trajectoryPreview.Show(
                origin,
                velocity,
                currentStage.WindAcceleration,
                currentTerrainProfile,
                power);

            // Mirror the drag as a physical bow-draw so the shot reads as effort,
            // not just a number readout. The player faces right (+1).
            player.SetAimPose(true, power, 1f);

            battleHud.SetAimingData(angle, power, velocity.magnitude);
            battleHud.SetPowerGauge(power, true);
            battleHud.SetAimModeHint(string.Empty);
        }

        /// <summary>
        /// Fires the moment the player presses down on the field. Gives immediate
        /// "you're loading a shot" feedback (ready pose + power bar) so the slingshot
        /// pull-back gesture never feels unresponsive.
        /// </summary>
        private void HandleDragStarted(Vector2 worldPosition)
        {
            if (!battleActive || activeCombatant != player || waitingForProjectile || matchEnded)
            {
                return;
            }

            // A light ready-pose: the fighter starts leaning into the draw.
            player.SetAimPose(true, 0f, 1f);
            battleHud.SetPowerGauge(0f, true);
        }

        private void HandleDragEnded()
        {
            if (matchEnded) return;

            battleHud.SetPowerGauge(0f, false);
        }

        private void HandleLaunchRequested(Vector2 velocity)
        {
            if (!battleActive || activeCombatant != player || waitingForProjectile || matchEnded) return;

            trajectoryPreview.Hide();
            player.SetAimPose(false, 0f, 1f);
            // The player fires a cannon (意大利炮), so use the recoil animation
            // instead of the bow follow-through.
            player.PlayRecoilAnimation(lastAimPower);
            battleHud.SetPowerGauge(0f, false);

            if (helperAimMode)
            {
                helperAimMode = false;
                helperReady = false;
                SyncHudState();
                Fire(
                    player,
                    GetHelperShotOrigin(),
                    ApplyHelperShotSpeed(velocity),
                    GetAttackMultiplier() * battleConfig.projectile.helperDamageMultiplier,
                    false,
                    $"{battleConfig.helper.displayName}出手",
                    0f,
                    1f,
                    battleConfig.helper.impact);
                return;
            }

            if (skillAimMode)
            {
                skillAimMode = false;
                skillEnergy = 0;
                SkillBattleConfig skill = battleConfig.skill;
                SyncHudState();
                Fire(
                    player,
                    player.LaunchPoint.position,
                    player.ApplyProjectileStats(velocity) * Mathf.Max(0.1f, skill.projectileSpeedMultiplier),
                    GetAttackMultiplier() * Mathf.Max(0.1f, skill.damageMultiplier),
                    true,
                    $"{skill.displayName}出手",
                    Mathf.Max(0.01f, skill.hitRadius),
                    Mathf.Max(0.2f, skill.visualScaleMultiplier),
                    skill.impact);
                return;
            }

            bool usePowerShot = powerShotArmed;
            float damageMultiplier = GetAttackMultiplier() * (usePowerShot ? GetPowerArrowMultiplier() : 1f);
            powerShotArmed = false;
            SyncHudState();

            Fire(
                player,
                player.LaunchPoint.position,
                player.ApplyProjectileStats(velocity),
                damageMultiplier,
                true,
                usePowerShot ? "意大利炮开火" : "我方开炮",
                0f,
                1f,
                usePowerShot
                    ? battleConfig.projectile.powerArrowImpact
                    : battleConfig.projectile.normalImpact);
        }

        private void Fire(
            Combatant shooter,
            Vector2 origin,
            Vector2 velocity,
            float damageMultiplier,
            bool advanceTurn,
            string statusText,
            float hitRadius = 0f,
            float visualScaleMultiplier = 1f,
            ProjectileImpactProfile impactProfile = default)
        {
            waitingForProjectile = true;
            battleHud.SetItemsEnabled(false);
            battleHud.SetStatus(statusText);
            battleHud.NotifyShotFired();

            // The player's cannon throws a muzzle flash and smoke at the barrel tip.
            // The shell leaves from the muzzle, not the generic launch point.
            Vector2 spawnOrigin = origin;
            if (shooter == player)
            {
                Vector2 muzzlePosition = player.MuzzleWorldPoint != null
                    ? player.MuzzleWorldPoint.position
                    : origin;
                Vector2 shotDirection = velocity.sqrMagnitude > 0.001f
                    ? velocity.normalized
                    : Vector2.right;
                vfxController?.PlayMuzzleFlash(muzzlePosition, shotDirection);
                spawnOrigin = muzzlePosition;
            }

            Projectile projectile = Instantiate(projectilePrefab, spawnOrigin, Quaternion.identity);
            activeProjectiles.Add(projectile);
            projectile.Launch(
                shooter,
                velocity,
                HandleProjectileHit,
                damageMultiplier,
                hitRadius,
                visualScaleMultiplier,
                currentStage.WindAcceleration,
                HandleBonusZoneEntered,
                HandleTerrainHit,
                impactProfile);

            if (cameraController != null)
            {
                cameraController.TrackProjectile(
                    projectile.transform,
                    player.transform.position.x,
                    enemy.transform.position.x);
            }

            if (advanceTurn)
            {
                StartCoroutine(ResolveTurnAfterProjectiles());
                return;
            }

            StartCoroutine(ResolveHelperShotAfterDelay(2.0f, projectile));
        }

        private void HandleBonusZoneEntered(Projectile projectile, BattleBonusZone zone)
        {
            if (zone == null || battleHud == null) return;

            int spreadCount = Mathf.Clamp(zone.SpreadCount, 2, 5);
            Vector2 baseVelocity = projectile == null ? Vector2.zero : projectile.Velocity;
            if (projectile != null && baseVelocity.sqrMagnitude > 0.01f)
            {
                float spreadArc = GetSpreadArcDegrees(spreadCount);
                float centerIndex = (spreadCount - 1) * 0.5f;
                int sourceIndex = (spreadCount - 1) / 2;

                for (int i = 0; i < spreadCount; i++)
                {
                    float angleOffset = (i - centerIndex) * spreadArc / Mathf.Max(1f, spreadCount - 1);
                    Vector2 spreadVelocity = RotateVelocity(baseVelocity, angleOffset);

                    if (i == sourceIndex)
                    {
                        projectile.SetVelocity(spreadVelocity);
                        continue;
                    }

                    Projectile spreadProjectile = Instantiate(
                        projectilePrefab,
                        projectile.transform.position,
                        Quaternion.identity);
                    activeProjectiles.Add(spreadProjectile);
                    spreadProjectile.Launch(
                        projectile.Owner,
                        spreadVelocity,
                        HandleProjectileHit,
                        projectile.ShotDamageMultiplier,
                        projectile.ShotHitRadius,
                        projectile.VisualScaleMultiplier,
                        projectile.WindAcceleration,
                        HandleBonusZoneEntered,
                        HandleTerrainHit,
                        projectile.ImpactProfile);
                    spreadProjectile.CopySpreadStateFrom(projectile);
                }
            }

            vfxController?.PlayBonusZoneBurst(zone.transform.position, spreadCount);
            cameraController?.Shake(0.025f, 0.08f);
            battleHud.SetStatus($"{zone.DisplayName}触发，本次子弹扩散 x{spreadCount}");
        }

        private void HandleTerrainHit(Projectile projectile, Vector2 impactPosition)
        {
            activeProjectiles.Remove(projectile);

            vfxController?.PlayGroundImpact(impactPosition, GetTerrainNormal(impactPosition));
            cameraController?.Shake(0.055f, 0.12f);

            if (cameraController != null)
            {
                cameraController.StopTracking();
            }

            battleHud?.SetStatus("投射物撞击地面");
        }

        private void HandleProjectileHit(Projectile projectile, HitZone hitZone)
        {
            activeProjectiles.Remove(projectile);

            int damage = projectile.CalculateDamage(hitZone);
            int absorbed = 0;

            string shieldText = string.Empty;
            if (hitZone.Owner == player && playerShieldValue > 0)
            {
                absorbed = Mathf.Min(playerShieldValue, damage);
                playerShieldValue -= absorbed;
                damage -= absorbed;
                shieldText = "护身符";
            }
            else if (hitZone.Owner == enemy && enemyShieldValue > 0)
            {
                absorbed = Mathf.Min(enemyShieldValue, damage);
                enemyShieldValue -= absorbed;
                damage -= absorbed;
                shieldText = "敌方护盾";
            }

            if (damage > 0)
            {
                hitZone.Owner.ApplyDamage(damage);
            }

            HitReactionProfile reaction = hitZone.ResolveReaction(projectile.ImpactProfile);
            float reactionScale = absorbed <= 0
                ? 1f
                : damage > 0
                    ? 0.72f
                    : 0.24f;
            reaction = reaction.ScaleImpulse(reactionScale);
            Vector2 fallbackDirection = Vector2.right;
            if (projectile.Owner != null)
            {
                fallbackDirection = hitZone.Owner.transform.position
                    - projectile.Owner.transform.position;
            }
            Vector2 impactDirection = projectile.Velocity.sqrMagnitude > 0.01f
                ? projectile.Velocity.normalized
                : fallbackDirection.normalized;
            hitZone.Owner.ApplyHitReaction(reaction, impactDirection);

            vfxController?.PlayHitImpact(
                hitZone.transform.position,
                hitZone.ZoneType == HitZoneType.Head,
                absorbed > 0,
                reaction.reactionType);

            // Impact feel: a few frames of hitstop plus a screen flash makes the
            // blow land instead of sliding past. Head hits and launches hit harder.
            float impactStrength = hitZone.ZoneType == HitZoneType.Head ? 1f : 0.6f;
            if (reaction.reactionType == HitReactionType.Launch)
            {
                impactStrength = 1f;
            }
            else if (reaction.reactionType == HitReactionType.Stagger)
            {
                impactStrength *= 0.7f;
            }

            battleHud.PlayHitFlash(impactStrength);
            if (!isPaused)
            {
                StartCoroutine(PlayHitStop(impactStrength));
            }

            float shakeAmplitude = reaction.reactionType == HitReactionType.Launch
                ? 0.1f
                : reaction.reactionType == HitReactionType.Knockdown
                    ? 0.075f
                    : 0.05f;
            float shakeDuration = reaction.reactionType == HitReactionType.Launch
                ? 0.16f
                : reaction.reactionType == HitReactionType.Knockdown
                    ? 0.13f
                    : 0.1f;

            // Head hits and launches shake noticeably harder.
            if (hitZone.ZoneType == HitZoneType.Head)
            {
                shakeAmplitude *= 1.35f;
                shakeDuration *= 1.2f;
            }

            cameraController?.Shake(
                shakeAmplitude,
                shakeDuration);

            if (projectile.Owner == player && hitZone.Owner == enemy)
            {
                AddSkillEnergy(battleConfig.skill.energyOnHit);
            }
            else if (hitZone.Owner == player)
            {
                AddSkillEnergy(battleConfig.skill.energyOnDamaged);
            }

            SyncHudState();

            if (matchEnded) return;

            if (absorbed > 0 && damage <= 0)
            {
                string absorbedSpreadText = projectile.SpreadCount > 1
                    ? $"（扩散 x{projectile.SpreadCount}）"
                    : string.Empty;
                battleHud.SetStatus($"{shieldText}抵挡 {absorbed}{absorbedSpreadText}");
                return;
            }

            string prefix = absorbed > 0 ? $"{shieldText}抵挡 {absorbed}，" : string.Empty;
            string spreadText = projectile.SpreadCount > 1
                ? $"（扩散 x{projectile.SpreadCount}）"
                : string.Empty;
            battleHud.SetStatus(
                $"{prefix}{GetZoneName(hitZone.ZoneType)}命中 -{damage}，{reaction.DisplayName}{spreadText}");
        }

        /// <summary>
        /// Freezes scaled time for a few frames on impact. This is the classic
        /// "hitstop" trick: the brief stall makes the strike feel like it has
        /// weight. Uses unscaled waits so it works even while timeScale is 0,
        /// and always restores the previous scale so a pause can't get stuck.
        /// </summary>
        private IEnumerator PlayHitStop(float strength01)
        {
            float duration = Mathf.Lerp(0.045f, 0.1f, Mathf.Clamp01(strength01));
            float previousScale = Time.timeScale;
            Time.timeScale = 0f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            // Only restore if nothing else (e.g. the pause menu) took over.
            if (!isPaused)
            {
                Time.timeScale = previousScale > 0f ? previousScale : 1f;
            }
        }

        private IEnumerator ResolveTurnAfterProjectiles()
        {
            // Wait until every projectile from this shot has finished flying (hit an
            // enemy, hit the ground, or timed out). We poll rather than rely on a
            // fixed timer so a long high-arc throw isn't cut off mid-flight.
            const float projectilesTimeout = 9f;
            const float pollInterval = 0.05f;
            float waited = 0f;
            while (ActiveProjectilesRemain() && waited < projectilesTimeout)
            {
                yield return new WaitForSeconds(pollInterval);
                waited += pollInterval;
            }

            waitingForProjectile = false;

            if (cameraController != null)
            {
                cameraController.StopTracking();
            }

            ClearActiveProjectiles();

            if (matchEnded || player.IsDefeated || enemy.IsDefeated) yield break;

            // Let the impact/ground effect fully play out, then a short beat before
            // handing the turn over. Ground impact runs ~0.94s, so 1.1s covers it
            // plus a natural pause.
            yield return new WaitForSeconds(1.1f);

            if (matchEnded || player.IsDefeated || enemy.IsDefeated) yield break;

            BeginTurn(activeCombatant == player ? enemy : player);

            if (activeCombatant == enemy)
            {
                yield return new WaitForSeconds(battleConfig.ai.turnDelay);
                if (!matchEnded)
                {
                    FireEnemyShot();
                }
            }
        }

        private IEnumerator ResolveHelperShotAfterDelay(float delay, Projectile projectile)
        {
            yield return new WaitForSeconds(delay);
            waitingForProjectile = false;

            if (cameraController != null)
            {
                cameraController.StopTracking();
                cameraController.FocusOn(player, BattleCameraFocusAnchor.LeftLower);
            }

            ClearActiveProjectiles();

            if (matchEnded || player.IsDefeated || enemy.IsDefeated) yield break;

            battleHud.SetStatus("我方回合");
            SyncHudState();
        }

        private void HandleDefeated(Combatant defeated)
        {
            matchEnded = true;
            battleActive = false;
            ResumeTimeScale();
            StopAllCoroutines();
            trajectoryPreview.Hide();
            waitingForProjectile = false;
            helperAimMode = false;
            skillAimMode = false;

            if (cameraController != null)
            {
                cameraController.StopTracking();
            }

            bool playerWon = defeated == enemy;
            int completedStage = Mathf.Max(1, progress.currentStage);
            BattleRewardResult reward = battleConfig.CreateReward(playerWon, completedStage);
            progress.AddReward(reward);
            if (playerWon)
            {
                progress.AdvanceStage();
            }
            SaveProgress();
            battleHud.SetProgress(progress);
            battleHud.ShowSettlement(playerWon, reward, completedStage, progress.currentStage);
            SyncHudState();
            Debug.Log($"{defeated.CombatantId} defeated");
        }

        private void BeginTurn(Combatant combatant)
        {
            activeCombatant = combatant;
            bool isPlayerTurn = combatant == player;

            if (cameraController != null)
            {
                BattleCameraFocusAnchor anchor = isPlayerTurn
                    ? BattleCameraFocusAnchor.LeftLower
                    : BattleCameraFocusAnchor.RightLower;
                cameraController.FocusOn(combatant, anchor);
                cameraController.PlayTurnTransition();
            }

            battleHud.SetStatus(isPlayerTurn ? "我方回合" : "敌方回合");
            battleHud.SetTurnIndicator(
                isPlayerTurn,
                isPlayerTurn ? "你的回合" : $"{currentStage.EnemyName} 正在瞄准…");
            battleHud.SetPowerGauge(0f, false);
            player.SetAimPose(false, 0f, 1f);
            enemy.SetAimPose(false, 0f, -1f);

            if (combatant == player)
            {
                playerTurnsStarted++;
                bool skillBecameReady = AddSkillEnergy(battleConfig.skill.energyPerPlayerTurn);
                if (ShouldReadyHelper())
                {
                    helperReady = true;
                    battleHud.SetStatus($"{battleConfig.helper.displayName}可以助攻");
                }
                else if (skillBecameReady)
                {
                    battleHud.SetStatus($"{battleConfig.skill.displayName}已就绪");
                }
            }
            else
            {
                enemyTurnsStarted++;
            }

            SyncHudState();
        }

        private Vector2 GetTerrainNormal(Vector2 position)
        {
            if (currentTerrainProfile == null)
            {
                return Vector2.up;
            }

            const float sampleDistance = 0.08f;
            float leftY = currentTerrainProfile.SampleSurfaceY(position.x - sampleDistance);
            float rightY = currentTerrainProfile.SampleSurfaceY(position.x + sampleDistance);
            float slope = (rightY - leftY) / (sampleDistance * 2f);
            return new Vector2(-slope, 1f).normalized;
        }

        private Vector2 GenerateAiVelocity()
        {
            AiBattleConfig ai = battleConfig.ai;
            Vector2 target = player.transform.position + new Vector3(0f, 0.9f, 0f);
            bool shouldHit = Random.value <= currentStage.EnemyHitChance;

            if (shouldHit)
            {
                target += new Vector2(
                    Random.Range(ai.hitOffsetMin.x, ai.hitOffsetMax.x),
                    Random.Range(ai.hitOffsetMin.y, ai.hitOffsetMax.y));
            }
            else
            {
                float missDirection = Random.value < 0.5f ? -1f : 1f;
                target += new Vector2(
                    Random.Range(ai.missHorizontalOffset.x, ai.missHorizontalOffset.y) * missDirection,
                    Random.Range(ai.missVerticalOffset.x, ai.missVerticalOffset.y));
            }

            float flightTime = Random.Range(ai.flightTimeRange.x, ai.flightTimeRange.y);
            Vector2 baseVelocity = GenerateBallisticVelocity(
                enemy.LaunchPoint.position,
                target,
                flightTime,
                currentStage.WindAcceleration);
            return enemy.ApplyProjectileStats(baseVelocity);
        }

        private void FireEnemyShot()
        {
            StageEnemyConfig stageEnemy = currentStage.EnemyConfig;
            bool useBossSkill = ShouldUseEnemyBossSkill(stageEnemy);
            float damageMultiplier = currentStage.EnemyDamageMultiplier;
            float hitRadius = 0f;
            float visualScale = 1f;
            ProjectileImpactProfile impactProfile = stageEnemy != null
                ? stageEnemy.impact
                : ProjectileImpactProfile.Standard;
            string status = $"{currentStage.EnemyName}出手";

            if (useBossSkill)
            {
                damageMultiplier *= Mathf.Max(0.1f, stageEnemy.bossSkillDamageMultiplier);
                hitRadius = Mathf.Max(0.01f, stageEnemy.bossSkillHitRadius);
                visualScale = Mathf.Max(0.2f, stageEnemy.bossSkillVisualScale);
                impactProfile = stageEnemy.bossSkillImpact;
                status = $"{currentStage.EnemyName}施放{currentStage.SkillName}";
            }

            // Telegraph before the throw so the wait carries information instead
            // of dead air: the enemy visibly draws back and the intended arc shows.
            StartCoroutine(PlayEnemyTelegraphThenFire(
                damageMultiplier,
                status,
                hitRadius,
                visualScale,
                impactProfile));
        }

        private IEnumerator PlayEnemyTelegraphThenFire(
            float damageMultiplier,
            string status,
            float hitRadius,
            float visualScale,
            ProjectileImpactProfile impactProfile)
        {
            Vector2 origin = enemy.LaunchPoint.position;
            Vector2 velocity = GenerateAiVelocity();

            // Hold the tell for a beat, showing where the shot is going.
            const float telegraphSeconds = 0.42f;
            battleHud.SetStatus($"{currentStage.EnemyName}正在瞄准…");
            enemy.SetAimPose(true, 1f, -1f);
            trajectoryPreview.Show(
                origin,
                velocity,
                currentStage.WindAcceleration,
                currentTerrainProfile,
                1f);

            float elapsed = 0f;
            while (elapsed < telegraphSeconds)
            {
                if (matchEnded || isPaused)
                {
                    trajectoryPreview.Hide();
                    enemy.SetAimPose(false, 0f, -1f);
                    yield break;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            trajectoryPreview.Hide();
            enemy.SetAimPose(false, 0f, -1f);
            enemy.PlayThrowAnimation(1f);

            if (matchEnded) yield break;

            Fire(
                enemy,
                origin,
                velocity,
                damageMultiplier,
                true,
                status,
                hitRadius,
                visualScale,
                impactProfile);
        }

        private bool ShouldUseEnemyBossSkill(StageEnemyConfig stageEnemy)
        {
            return stageEnemy != null
                && stageEnemy.boss
                && stageEnemy.bossSkillEveryEnemyTurns > 0
                && enemyTurnsStarted > 0
                && enemyTurnsStarted % stageEnemy.bossSkillEveryEnemyTurns == 0;
        }

        private void HandleItemRequested(BattleItemType itemType)
        {
            if (!CanUseItems()) return;

            BattleItemRuntime item = FindItem(itemType);
            if (item == null || !item.HasUses || progress.GetItemCount(itemType) <= 0) return;

            switch (itemType)
            {
                case BattleItemType.HealPill:
                    UseHealPill(item);
                    break;
                case BattleItemType.PowerArrow:
                    UsePowerArrow(item);
                    break;
                case BattleItemType.GuardCharm:
                    UseGuardCharm(item);
                    break;
            }

            SyncHudState();
        }

        private void UseHealPill(BattleItemRuntime item)
        {
            int healed = player.Heal(GetHealAmount(item));
            if (healed <= 0)
            {
                battleHud.SetStatus("生命已满");
                return;
            }

            ConsumeItem(item);
            battleHud.SetStatus($"回血 +{healed}");
        }

        private void UsePowerArrow(BattleItemRuntime item)
        {
            if (powerShotArmed)
            {
                battleHud.SetStatus("强力箭已装填");
                return;
            }

            ConsumeItem(item);
            powerShotArmed = true;
            battleHud.SetStatus("强力箭已装填");
        }

        private void UseGuardCharm(BattleItemRuntime item)
        {
            if (playerShieldValue > 0)
            {
                battleHud.SetStatus("护身符仍生效");
                return;
            }

            ConsumeItem(item);
            playerShieldValue = GetShieldValue(item);
            battleHud.SetStatus($"护身符 +{playerShieldValue}");
        }

        private void HandleHelperRequested()
        {
            if (!CanUseItems() || !helperReady) return;

            helperAimMode = true;
            battleHud.SetStatus($"{battleConfig.helper.displayName}瞄准中");
            battleHud.SetAimModeHint($"拖拽瞄准 · {battleConfig.helper.displayName}助攻");
            SyncHudState();

            if (cameraController != null)
            {
                cameraController.FocusOn(player, BattleCameraFocusAnchor.LeftLower);
            }
        }

        private void HandleSkillRequested()
        {
            if (!CanUseItems() || !IsSkillReady()) return;

            skillAimMode = true;
            powerShotArmed = false;
            battleHud.SetStatus($"{battleConfig.skill.displayName}瞄准中");
            battleHud.SetAimModeHint($"拖拽瞄准 · 释放{battleConfig.skill.displayName}");
            SyncHudState();

            if (cameraController != null)
            {
                cameraController.FocusOn(player, BattleCameraFocusAnchor.LeftLower);
            }
        }

        private void HandleUpgradeRequested(PrototypeUpgradeType upgradeType)
        {
            UpgradeCostConfig costConfig = battleConfig.GetUpgradeCostConfig(upgradeType);
            int level = progress.GetUpgradeLevel(upgradeType);
            int coinCost = costConfig.GetCoinCost(level);
            int materialCost = costConfig.GetMaterialCost(level);

            if (progress.coins < coinCost || progress.materials < materialCost) return;

            progress.coins -= coinCost;
            progress.materials -= materialCost;
            progress.IncreaseUpgradeLevel(upgradeType);
            SaveProgress();
            ApplyProgressStats();
            battleHud.SetProgress(progress);
        }

        private void HandleAdRewardRequested()
        {
            if (adRewardInProgress) return;
            StartCoroutine(HandleRewardedAdFlow());
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void HandleDebugStageJumpRequested(int targetStage)
        {
            if (progress == null || battleActive) return;

            int safeStage = BattleStageDebugTools.NormalizeTargetStage(targetStage);
            progress.currentStage = safeStage;
            progress.bestStage = Mathf.Max(progress.bestStage, safeStage);
            progressService?.SaveProgress(progress);
            RefreshProgressDrivenState();
            battleHud.ShowHome(progress);

            if (cameraController != null)
            {
                cameraController.StopTracking();
                cameraController.FocusOn(player, BattleCameraFocusAnchor.LeftLower);
            }
        }
#endif

        private IEnumerator HandleRewardedAdFlow()
        {
            adRewardInProgress = true;
            battleHud.SetAdRewardInProgress(true);
            battleHud.SetAdRewardStatus("广告加载中，请稍候");

            RewardedAdResult adResult = RewardedAdResult.Failed("广告未完成");
            yield return rewardedAdService.ShowRewardedVideo(result => adResult = result);

            if (!adResult.Completed)
            {
                adRewardInProgress = false;
                battleHud.SetAdRewardInProgress(false);
                battleHud.SetAdRewardStatus(string.IsNullOrEmpty(adResult.Message) ? "广告未完成，未发放奖励" : adResult.Message);
                yield break;
            }

            if (progressSyncService != null && progressSyncService.IsEnabled)
            {
                yield return ClaimCloudAdReward();
            }
            else
            {
                GrantLocalAdReward();
            }

            adRewardInProgress = false;
            battleHud.SetAdRewardInProgress(false);
        }

        private IEnumerator ClaimCloudAdReward()
        {
            PrototypePlayerProgress claimedProgress = null;
            bool claimed = false;
            string error = string.Empty;

            yield return progressSyncService.ClaimAdReward(
                battleConfig.rewardedAd.placementId,
                (result, success, message) =>
                {
                    claimedProgress = result;
                    claimed = success;
                    error = message;
                });

            if (!claimed || claimedProgress == null)
            {
                battleHud.SetAdRewardStatus(string.IsNullOrEmpty(error) ? "奖励发放失败，请稍后重试" : error);
                yield break;
            }

            progress = claimedProgress;
            progressService.SaveProgress(progress);
            RefreshProgressDrivenState();
            battleHud.SetAdRewardStatus("已领取：回血丹、强力箭、护身符各 1");
        }

        private void GrantLocalAdReward()
        {
            progress.AddAdItemBundle();
            SaveProgress();
            RefreshProgressDrivenState();
            battleHud.SetAdRewardStatus("已领取：回血丹、强力箭、护身符各 1");
        }

        private void StartNewMatch()
        {
            ResumeTimeScale();
            StopAllCoroutines();
            ClearActiveProjectiles();
            ApplyProgressStats();
            ApplyStageForCurrentProgress(true, true);
            BuildItemStatesFromProgress();
            battleHud.SetItems(itemStates);
            progress.RecordStageAttempt();
            SaveProgress();
            player.ResetHealth();
            enemy.ResetHealth();
            battleActive = true;
            matchEnded = false;
            waitingForProjectile = false;
            powerShotArmed = false;
            helperReady = false;
            helperAimMode = false;
            skillAimMode = false;
            playerShieldValue = 0;
            enemyShieldValue = currentStage.EnemyShieldValue;
            playerTurnsStarted = 0;
            enemyTurnsStarted = 0;
            skillEnergy = battleConfig.skill.enabled
                ? Mathf.Clamp(battleConfig.skill.startingEnergy, 0, GetSkillEnergyMax())
                : 0;
            trajectoryPreview.Hide();
            battleHud.HideHome();
            battleHud.HideSettlement();

            if (cameraController != null)
            {
                cameraController.StopTracking();
            }

            SyncHudState();
            BeginTurn(player);
        }

        private void ReturnHome()
        {
            ResumeTimeScale();
            StopAllCoroutines();
            ClearActiveProjectiles();
            battleActive = false;
            matchEnded = true;
            waitingForProjectile = false;
            helperAimMode = false;
            skillAimMode = false;
            trajectoryPreview.Hide();
            ApplyStagePreview();
            battleHud.ShowHome(progress);

            if (cameraController != null)
            {
                cameraController.StopTracking();
                cameraController.FocusOn(player, BattleCameraFocusAnchor.LeftLower);
            }
        }

        private void PauseGame()
        {
            if (!battleActive || matchEnded || isPaused) return;

            isPaused = true;
            Time.timeScale = 0f;
            battleHud.ShowPause();
        }

        private void ResumeGame()
        {
            if (!isPaused) return;

            isPaused = false;
            Time.timeScale = 1f;
            battleHud.HidePause();
        }

        private void ResumeTimeScale()
        {
            isPaused = false;
            if (Mathf.Abs(Time.timeScale - 1f) > 0.0001f)
            {
                Time.timeScale = 1f;
            }
            battleHud?.HidePause();
        }

        private void RefreshProgressDrivenState()
        {
            ApplyProgressStats();
            ApplyStagePreview();
            BuildItemStatesFromProgress();
            battleHud.SetItems(itemStates);
            battleHud.SetProgress(progress);
            SyncHudState();
        }

        private void BuildItemStatesFromProgress()
        {
            itemStates.Clear();
            if (battleConfig.items == null) return;

            for (int i = 0; i < battleConfig.items.Length; i++)
            {
                BattleItemConfig itemConfig = battleConfig.items[i];
                if (itemConfig == null) continue;
                itemStates.Add(new BattleItemRuntime(itemConfig, progress.GetItemCount(itemConfig.itemType)));
            }
        }

        private void SyncHudState()
        {
            if (battleHud == null) return;

            battleHud.SetItemsEnabled(CanUseItems());
            battleHud.SetPowerShotArmed(powerShotArmed);
            battleHud.SetShieldValue(playerShieldValue);
            battleHud.SetHelperReady(helperReady && CanUseItems());
            battleHud.SetHelperStatus(GetHelperStatusText());
            battleHud.SetSkillState(skillEnergy, GetSkillEnergyMax(), IsSkillReady() && CanUseItems(), battleConfig.skill.displayName);
            battleHud.SetProgress(progress);
            battleHud.SetStageInfo(
                currentStage.StageNumber,
                currentStage.EnemyName,
                currentStage.WeaponName,
                currentStage.SkillName,
                currentStage.WindName,
                currentStage.WindAcceleration,
                currentStage.TerrainName,
                currentStage.IsBoss);
        }

        private bool CanUseItems()
        {
            return battleActive && activeCombatant == player && !waitingForProjectile && !matchEnded && !helperAimMode && !skillAimMode;
        }

        private BattleItemRuntime FindItem(BattleItemType itemType)
        {
            for (int i = 0; i < itemStates.Count; i++)
            {
                if (itemStates[i].ItemType == itemType)
                {
                    return itemStates[i];
                }
            }

            return null;
        }

        private void ConsumeItem(BattleItemRuntime item)
        {
            item.Consume();
            progress.ConsumeItem(item.ItemType);
            SaveProgress();
            item.SetUsesRemaining(progress.GetItemCount(item.ItemType));
        }

        private void ApplyProgressStats()
        {
            player.SetProjectileSpeedMultiplier(battleConfig.player.projectileSpeedMultiplier);
            player.SetMaxHealth(GetPlayerMaxHealth(), false);
        }

        private void ApplyStagePreview()
        {
            ApplyStageForCurrentProgress(false, false);
        }

        private void ApplyStageForCurrentProgress(bool resetEnemyHealth = true, bool rerollTerrain = false)
        {
            currentStage = battleConfig.ResolveStage(progress.currentStage);
            enemy.SetMaxHealth(currentStage.EnemyMaxHealth, resetEnemyHealth);
            enemy.SetProjectileSpeedMultiplier(
                battleConfig.enemy.projectileSpeedMultiplier * Mathf.Max(0.1f, currentStage.EnemyProjectileSpeedMultiplier));

            StageEnemyConfig stageEnemy = currentStage.EnemyConfig;
            if (stageEnemy != null)
            {
                enemy.ApplyVisualPalette(stageEnemy.bodyColor, stageEnemy.accentColor, stageEnemy.weaponColor);
            }

            if (rerollTerrain || currentTerrainProfile == null)
            {
                currentTerrainSeed = Random.Range(1, int.MaxValue);
                currentTerrainProfile = BattleTerrainProfile.CreateRandom(
                    battleConfig.terrainProfile,
                    currentTerrainSeed);
            }

            terrainRenderer?.Apply(currentStage.TerrainConfig);
            terrainRenderer?.ApplyProfile(currentTerrainProfile, player, enemy);
            AlignHelperToPlayer();
            bonusZoneRenderer?.Apply(currentStage.BonusZoneConfig, player.transform, enemy.transform);

            battleHud?.SetStageInfo(
                currentStage.StageNumber,
                currentStage.EnemyName,
                currentStage.WeaponName,
                currentStage.SkillName,
                currentStage.WindName,
                currentStage.WindAcceleration,
                currentStage.TerrainName,
                currentStage.IsBoss);
        }

        private void AlignHelperToPlayer()
        {
            if (player == null || helperLaunchPoint == null || helperLaunchPoint.parent == null) return;

            helperLaunchPoint.parent.position = player.transform.position + new Vector3(1.25f, -0.08f, 0f);
        }

        private float GetAttackMultiplier()
        {
            return 1f + 0.12f * Mathf.Max(0, progress.attackLevel - 1);
        }

        private float GetPowerArrowMultiplier()
        {
            BattleItemRuntime item = FindItem(BattleItemType.PowerArrow);
            float baseMultiplier = item != null
                ? item.Config.damageMultiplier
                : battleConfig.projectile.powerArrowDamageMultiplier;
            return Mathf.Max(1f, baseMultiplier);
        }

        private int GetHealAmount(BattleItemRuntime item)
        {
            return Mathf.Max(1, item.Config.healAmount);
        }

        private int GetShieldValue(BattleItemRuntime item)
        {
            return Mathf.Max(1, item.Config.shieldValue);
        }

        private int GetPlayerMaxHealth()
        {
            int bonus = Mathf.Max(0, progress.healthLevel - 1) * Mathf.Max(0, battleConfig.healthPerLevel);
            return Mathf.Max(1, battleConfig.player.maxHealth + bonus);
        }

        private bool ShouldReadyHelper()
        {
            if (!battleConfig.helper.enabled || helperReady) return false;

            int interval = Mathf.Max(1, battleConfig.helper.triggerEveryPlayerTurns);
            return playerTurnsStarted > 1 && playerTurnsStarted % interval == 0;
        }

        private bool AddSkillEnergy(int amount)
        {
            if (battleConfig.skill == null || !battleConfig.skill.enabled || amount <= 0) return false;

            int maxEnergy = GetSkillEnergyMax();
            bool wasReady = skillEnergy >= maxEnergy;
            skillEnergy = Mathf.Clamp(skillEnergy + amount, 0, maxEnergy);
            return !wasReady && skillEnergy >= maxEnergy;
        }

        private bool IsSkillReady()
        {
            return battleConfig.skill != null
                && battleConfig.skill.enabled
                && skillEnergy >= GetSkillEnergyMax();
        }

        private int GetSkillEnergyMax()
        {
            return battleConfig.skill == null ? 100 : Mathf.Max(1, battleConfig.skill.maxEnergy);
        }

        private string GetHelperStatusText()
        {
            if (!battleConfig.helper.enabled) return "帮手 无";
            if (helperAimMode) return $"{battleConfig.helper.displayName} 瞄准";
            if (helperReady) return $"{battleConfig.helper.displayName} 就绪";

            int interval = Mathf.Max(1, battleConfig.helper.triggerEveryPlayerTurns);
            int remaining = interval - playerTurnsStarted % interval;
            if (remaining == 0) remaining = interval;
            return $"{battleConfig.helper.displayName} {remaining}回合";
        }

        private Vector2 GetCurrentPlayerShotOrigin()
        {
            return helperAimMode ? GetHelperShotOrigin() : (Vector2)player.LaunchPoint.position;
        }

        private Vector2 GetHelperShotOrigin()
        {
            return helperLaunchPoint != null ? helperLaunchPoint.position : player.LaunchPoint.position;
        }

        private Vector2 ApplyCurrentPlayerShotSpeed(Vector2 velocity)
        {
            if (skillAimMode)
            {
                return player.ApplyProjectileStats(velocity) * Mathf.Max(0.1f, battleConfig.skill.projectileSpeedMultiplier);
            }

            return helperAimMode ? ApplyHelperShotSpeed(velocity) : player.ApplyProjectileStats(velocity);
        }

        private Vector2 ApplyHelperShotSpeed(Vector2 velocity)
        {
            return velocity * Mathf.Max(0.1f, battleConfig.helper.projectileSpeedMultiplier);
        }

        private void SaveProgress()
        {
            progressService?.SaveProgress(progress);

            if (progressSyncService != null && progressSyncService.IsEnabled)
            {
                StartCoroutine(progressSyncService.SaveProgress(progress));
            }
        }

        private void DestroyProjectile(Projectile projectile)
        {
            if (projectile == null) return;

            activeProjectiles.Remove(projectile);
            Destroy(projectile.gameObject);
        }

        private void ClearActiveProjectiles()
        {
            for (int i = activeProjectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = activeProjectiles[i];
                if (projectile != null)
                {
                    Destroy(projectile.gameObject);
                }
            }

            activeProjectiles.Clear();
        }

        private bool ActiveProjectilesRemain()
        {
            // Drop any projectile whose GameObject has already been destroyed
            // (hit, ground impact, out-of-bounds, or lifetime expiry) so the turn
            // resolves as soon as nothing is actually still in flight.
            for (int i = activeProjectiles.Count - 1; i >= 0; i--)
            {
                if (activeProjectiles[i] == null)
                {
                    activeProjectiles.RemoveAt(i);
                }
            }

            return activeProjectiles.Count > 0;
        }

        private static Vector2 GenerateBallisticVelocity(
            Vector2 origin,
            Vector2 target,
            float flightTime,
            Vector2 windAcceleration)
        {
            return BattleBallistics.CalculateVelocity(
                origin,
                target,
                flightTime,
                BattleBallistics.BattleGravity + windAcceleration);
        }

        private static float GetSpreadArcDegrees(int spreadCount)
        {
            return spreadCount switch
            {
                2 => 18f,
                3 => 30f,
                _ => 44f,
            };
        }

        private static Vector2 RotateVelocity(Vector2 velocity, float angleDegrees)
        {
            float angle = angleDegrees * Mathf.Deg2Rad;
            float cosine = Mathf.Cos(angle);
            float sine = Mathf.Sin(angle);
            return new Vector2(
                velocity.x * cosine - velocity.y * sine,
                velocity.x * sine + velocity.y * cosine);
        }

        private static string GetZoneName(HitZoneType zoneType)
        {
            return zoneType switch
            {
                HitZoneType.Head => "头部",
                HitZoneType.Leg => "腿部",
                HitZoneType.Arm => "手臂",
                _ => "身体",
            };
        }
    }
}
