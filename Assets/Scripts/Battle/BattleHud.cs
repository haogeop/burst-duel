using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BurstDuel.Battle
{
    [Serializable]
    public sealed class UpgradeRow
    {
        public PrototypeUpgradeType upgradeType;
        public TMP_Text labelText;
        public TMP_Text costText;
        public Button button;
    }

    /// <summary>
    /// uGUI-driven battle HUD. All visuals are serialized references built by
    /// the PrototypeSceneBuilder (BattleHud.prefab), so the layout can be edited
    /// in the Editor instead of IMGUI code.
    /// Public API is unchanged — TurnBattleController talks to it exactly as before.
    /// </summary>
    public sealed class BattleHud : MonoBehaviour
    {
        public event Action StartBattleRequested;
        public event Action RetryRequested;
        public event Action HomeRequested;
        public event Action PauseRequested;
        public event Action ResumeRequested;
        public event Action<PrototypeUpgradeType> UpgradeRequested;
        public event Action AdRewardRequested;
        public event Action<BattleItemType> ItemRequested;
        public event Action HelperRequested;
        public event Action SkillRequested;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public event Action<int> DebugStageJumpRequested;
#endif

        [Header("Home Panel")]
        [SerializeField] private GameObject homePanel;
        [SerializeField] private TMP_Text homeResourceText;
        [SerializeField] private TMP_Text homeStageInfoText;
        [SerializeField] private TMP_Text homeInventoryText;
        [SerializeField] private Button adRewardButton;
        [SerializeField] private TMP_Text adRewardButtonText;
        [SerializeField] private Button startBattleButton;
        [SerializeField] private UpgradeRow[] upgradeRows = new UpgradeRow[0];
        [SerializeField] private Image previewBodyImage;
        [SerializeField] private Image previewHeadImage;
        [SerializeField] private Image previewHatImage;
        [SerializeField] private Image previewArmImage;
        [SerializeField] private Image previewBowImage;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [Header("Debug Tools (editor/development only)")]
        [SerializeField] private GameObject debugPanel;
        [SerializeField] private TMP_InputField debugStageInput;
        [SerializeField] private TMP_Text debugStatusText;
        [SerializeField] private Button debugJumpButton;
        private string debugStageInputText = "11";
        private string debugStageStatusText = string.Empty;
#endif

        [Header("Battle Panel")]
        [SerializeField] private GameObject battlePanel;
        [SerializeField] private TMP_Text playerHealthLabelText;
        [SerializeField] private Image playerHealthFill;
        [SerializeField] private TMP_Text playerHealthValueText;
        [SerializeField] private TMP_Text enemyHealthLabelText;
        [SerializeField] private Image enemyHealthFill;
        [SerializeField] private TMP_Text enemyHealthValueText;
        [SerializeField] private TMP_Text battleStatusText;
        [SerializeField] private TMP_Text battleStageInfoText;
        [SerializeField] private GameObject aimInfoPanel;
        [SerializeField] private TMP_Text aimInfoText;
        [SerializeField] private TMP_Text tipText;
        [SerializeField] private TMP_Text buffText;
        [SerializeField] private RectTransform itemBarRoot;
        [SerializeField] private Button itemButtonTemplate;
        [SerializeField] private Button helperButton;
        [SerializeField] private TMP_Text helperButtonText;
        [SerializeField] private Button skillButton;
        [SerializeField] private TMP_Text skillButtonText;
        [SerializeField] private RectTransform opponentIndicator;
        [SerializeField] private TMP_Text opponentIndicatorText;
        [SerializeField] private Button pauseButton;

        [Header("Aim Power Gauge")]
        [SerializeField] private GameObject powerGaugeRoot;
        [SerializeField] private Image powerGaugeFill;
        [SerializeField] private Image powerGaugeDragHint;

        [Header("Turn Indicator")]
        [SerializeField] private GameObject playerTurnBadge;
        [SerializeField] private GameObject enemyTurnBadge;
        [SerializeField] private TMP_Text turnBannerText;
        [SerializeField] private Image hitFlashOverlay;

        [Header("Pause")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRetryButton;
        [SerializeField] private Button pauseHomeButton;

        [Header("Settlement")]
        [SerializeField] private GameObject settlementPanel;
        [SerializeField] private TMP_Text settlementTitleText;
        [SerializeField] private TMP_Text settlementDetailText;
        [SerializeField] private TMP_Text settlementRewardText;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button homeButton;

        private Combatant player;
        private Combatant enemy;
        private Camera battleCamera;
        private BattlePrototypeConfig config;
        private PrototypePlayerProgress progress;
        private readonly List<BattleItemRuntime> itemStates = new List<BattleItemRuntime>();
        private readonly List<Button> itemButtons = new List<Button>();
        private string statusText = "我方回合";
        private string helperStatusText = "帮手 待命";
        private float aimAngle;
        private int aimPower;
        private float aimSpeed;
        private float currentPowerGauge;
        private bool powerGaugeVisible;
        private bool playerTurnActive;
        private int shotsTakenThisSession;
        private string aimModeText = string.Empty;
        private Coroutine hitFlashRoutine;
        private int shieldValue;
        private bool powerShotArmed;
        private bool itemsEnabled;
        private bool helperReady;
        private bool skillReady;
        private int skillEnergy;
        private int skillEnergyMax = 100;
        private string skillName = "绝技";
        private int stageNumber = 1;
        private string stageEnemyName = "敌方";
        private string stageEnemyWeapon = "武器";
        private string stageEnemySkill = "技能";
        private string stageWindName = "静风";
        private string stageTerrainName = "默认地形";
        private float stageWindStrength;
        private bool stageEnemyIsBoss;
        private bool adRewardInProgress;
        private bool hasAimData;
        private string adRewardStatusText = "看广告可领取一组一次性道具";
        private bool homeVisible = true;
        private bool settlementVisible;
        private bool pauseVisible;
        private bool settlementPlayerWon;
        private BattleRewardResult settlementReward;
        private int settlementStageNumber = 1;
        private int settlementNextStageNumber = 1;
        private bool itemBarDirty;

        public void Bind(Combatant playerCombatant, Combatant enemyCombatant, Camera camera, BattlePrototypeConfig battleConfig)
        {
            if (player != null)
            {
                player.Damaged -= HandleDamaged;
            }

            if (enemy != null)
            {
                enemy.Damaged -= HandleDamaged;
            }

            player = playerCombatant;
            enemy = enemyCombatant;
            battleCamera = camera;
            config = battleConfig;

            player.Damaged += HandleDamaged;
            enemy.Damaged += HandleDamaged;
        }

        public void SetProgress(PrototypePlayerProgress playerProgress)
        {
            progress = playerProgress;
        }

        public void ShowHome(PrototypePlayerProgress playerProgress)
        {
            progress = playerProgress;
            homeVisible = true;
            settlementVisible = false;
            hasAimData = false;
            itemsEnabled = false;
            ApplyPanelVisibility();
        }

        public void HideHome()
        {
            homeVisible = false;
            ApplyPanelVisibility();
        }

        public void SetItems(IReadOnlyList<BattleItemRuntime> items)
        {
            itemStates.Clear();
            if (items == null) return;

            for (int i = 0; i < items.Count; i++)
            {
                itemStates.Add(items[i]);
            }

            itemBarDirty = true;
        }

        public void SetItemsEnabled(bool enabled)
        {
            itemsEnabled = enabled;
        }

        public void SetPowerShotArmed(bool armed)
        {
            powerShotArmed = armed;
        }

        public void SetShieldValue(int value)
        {
            shieldValue = Mathf.Max(0, value);
        }

        public void SetHelperStatus(string text)
        {
            helperStatusText = text;
        }

        public void SetHelperReady(bool ready)
        {
            helperReady = ready;
        }

        public void SetSkillState(int energy, int maxEnergy, bool ready, string displayName)
        {
            skillEnergyMax = Mathf.Max(1, maxEnergy);
            skillEnergy = Mathf.Clamp(energy, 0, skillEnergyMax);
            skillReady = ready;
            skillName = string.IsNullOrWhiteSpace(displayName) ? "绝技" : displayName;
        }

        public void SetStageInfo(
            int stage,
            string enemyName,
            string weaponName,
            string skillNameText,
            string windName,
            Vector2 windAcceleration,
            string terrainName,
            bool isBoss)
        {
            stageNumber = Mathf.Max(1, stage);
            stageEnemyName = string.IsNullOrWhiteSpace(enemyName) ? "敌方" : enemyName;
            stageEnemyWeapon = string.IsNullOrWhiteSpace(weaponName) ? "武器" : weaponName;
            stageEnemySkill = string.IsNullOrWhiteSpace(skillNameText) ? "技能" : skillNameText;
            stageWindName = string.IsNullOrWhiteSpace(windName) ? "静风" : windName;
            stageTerrainName = string.IsNullOrWhiteSpace(terrainName) ? "默认地形" : terrainName;
            stageWindStrength = windAcceleration.magnitude;
            stageEnemyIsBoss = isBoss;
        }

        public void SetAdRewardInProgress(bool inProgress)
        {
            adRewardInProgress = inProgress;
        }

        public void SetAdRewardStatus(string text)
        {
            adRewardStatusText = string.IsNullOrWhiteSpace(text)
                ? "看广告可领取一组一次性道具"
                : text;
        }

        public void SetStatus(string text)
        {
            statusText = text;
            hasAimData = false;
        }

        public void SetAimingData(float angleDegrees, float normalizedPower, float speed)
        {
            aimAngle = angleDegrees;
            aimPower = Mathf.RoundToInt(Mathf.Clamp01(normalizedPower) * 100f);
            aimSpeed = speed;
            statusText = "瞄准中";
            hasAimData = true;
        }

        /// <summary>
        /// Drives the always-visible power bar under the aim readout. The numbers
        /// stay for precision players, but the bar gives an immediate read on how
        /// hard the shot is without forcing number-to-visual translation.
        /// </summary>
        public void SetPowerGauge(float power01, bool visible)
        {
            currentPowerGauge = Mathf.Clamp01(power01);
            powerGaugeVisible = visible;
        }

        /// <summary>
        /// Shows whose turn it is. The active side gets a breathing highlight so
        /// the player never has to guess whether their drag will register.
        /// </summary>
        public void SetTurnIndicator(bool isPlayerTurn, string bannerText)
        {
            playerTurnActive = isPlayerTurn;

            if (playerTurnBadge != null)
            {
                playerTurnBadge.SetActive(isPlayerTurn);
            }

            if (enemyTurnBadge != null)
            {
                enemyTurnBadge.SetActive(!isPlayerTurn);
            }

            if (turnBannerText != null && !string.IsNullOrEmpty(bannerText))
            {
                turnBannerText.text = bannerText;
            }
        }

        /// <summary>
        /// Shows a persistent banner while the player is in a special aiming mode
        /// (helper shot / skill shot). Without this the mode is easy to forget,
        /// and players don't realise they still need to drag to fire.
        /// </summary>
        public void SetAimModeHint(string modeText)
        {
            bool active = !string.IsNullOrEmpty(modeText);
            aimModeText = active ? modeText : string.Empty;

            if (turnBannerText != null && active)
            {
                turnBannerText.text = modeText;
            }
            else if (turnBannerText != null && !playerTurnActive)
            {
                turnBannerText.text = "对手行动中…";
            }
        }

        /// <summary>
        /// Brief full-screen flash on impact. Sells the hit far better than extra
        /// particles alone.
        /// </summary>
        public void PlayHitFlash(float strength01)
        {
            if (hitFlashOverlay == null) return;

            if (hitFlashRoutine != null)
            {
                StopCoroutine(hitFlashRoutine);
            }

            hitFlashRoutine = StartCoroutine(RunHitFlash(Mathf.Clamp01(strength01)));
        }

        private IEnumerator RunHitFlash(float strength01)
        {
            float peakAlpha = Mathf.Lerp(0.18f, 0.42f, strength01);
            const float duration = 0.16f;

            Color color = hitFlashOverlay.color;
            color.a = peakAlpha;
            hitFlashOverlay.color = color;
            hitFlashOverlay.enabled = true;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                color.a = peakAlpha * (1f - elapsed / duration);
                hitFlashOverlay.color = color;
                yield return null;
            }

            color.a = 0f;
            hitFlashOverlay.color = color;
            hitFlashOverlay.enabled = false;
            hitFlashRoutine = null;
        }

        public void ShowSettlement(bool playerWon, BattleRewardResult reward, int completedStage, int nextStage)
        {
            settlementVisible = true;
            settlementPlayerWon = playerWon;
            settlementReward = reward;
            settlementStageNumber = Mathf.Max(1, completedStage);
            settlementNextStageNumber = Mathf.Max(1, nextStage);
            hasAimData = false;
            statusText = playerWon ? "胜利" : "失败";
            itemsEnabled = false;
            ApplyPanelVisibility();
        }

        public void HideSettlement()
        {
            settlementVisible = false;
            ApplyPanelVisibility();
        }

        public void ShowPause()
        {
            if (homeVisible || settlementVisible) return;

            pauseVisible = true;
            ApplyPanelVisibility();
        }

        public void HidePause()
        {
            pauseVisible = false;
            ApplyPanelVisibility();
        }

        /// <summary>
        /// True when the screen position is covered by an interactive HUD region
        /// (home overlay, settlement panel, or the item bar) so aiming must ignore it.
        /// </summary>
        public bool BlocksAimAt(Vector2 screenPosition)
        {
            if (homeVisible || settlementVisible || pauseVisible) return true;

            if (itemBarRoot == null) return false;

            Vector3[] corners = new Vector3[4];
            itemBarRoot.GetWorldCorners(corners);
            Rect controlsRect = new Rect(
                corners[0].x,
                corners[0].y,
                corners[2].x - corners[0].x,
                corners[2].y - corners[0].y);
            return controlsRect.Contains(screenPosition);
        }

        private void OnEnable()
        {
            if (startBattleButton != null)
            {
                startBattleButton.onClick.AddListener(HandleStartBattleClicked);
            }

            if (adRewardButton != null)
            {
                adRewardButton.onClick.AddListener(HandleAdRewardClicked);
            }

            if (retryButton != null)
            {
                retryButton.onClick.AddListener(HandleRetryClicked);
            }

            if (homeButton != null)
            {
                homeButton.onClick.AddListener(HandleHomeClicked);
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(HandlePauseClicked);
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(HandleResumeClicked);
            }

            if (pauseRetryButton != null)
            {
                pauseRetryButton.onClick.AddListener(HandlePauseRetryClicked);
            }

            if (pauseHomeButton != null)
            {
                pauseHomeButton.onClick.AddListener(HandlePauseHomeClicked);
            }

            if (helperButton != null)
            {
                helperButton.onClick.AddListener(HandleHelperClicked);
            }

            if (skillButton != null)
            {
                skillButton.onClick.AddListener(HandleSkillClicked);
            }

            if (upgradeRows != null)
            {
                for (int i = 0; i < upgradeRows.Length; i++)
                {
                    UpgradeRow row = upgradeRows[i];
                    if (row?.button == null) continue;

                    PrototypeUpgradeType capturedType = row.upgradeType;
                    row.button.onClick.AddListener(() => UpgradeRequested?.Invoke(capturedType));
                }
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (debugJumpButton != null)
            {
                debugJumpButton.onClick.AddListener(HandleDebugJumpClicked);
            }
#endif
        }

        private void OnDisable()
        {
            if (startBattleButton != null)
            {
                startBattleButton.onClick.RemoveListener(HandleStartBattleClicked);
            }

            if (adRewardButton != null)
            {
                adRewardButton.onClick.RemoveListener(HandleAdRewardClicked);
            }

            if (retryButton != null)
            {
                retryButton.onClick.RemoveListener(HandleRetryClicked);
            }

            if (homeButton != null)
            {
                homeButton.onClick.RemoveListener(HandleHomeClicked);
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(HandlePauseClicked);
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(HandleResumeClicked);
            }

            if (pauseRetryButton != null)
            {
                pauseRetryButton.onClick.RemoveListener(HandlePauseRetryClicked);
            }

            if (pauseHomeButton != null)
            {
                pauseHomeButton.onClick.RemoveListener(HandlePauseHomeClicked);
            }

            if (helperButton != null)
            {
                helperButton.onClick.RemoveListener(HandleHelperClicked);
            }

            if (skillButton != null)
            {
                skillButton.onClick.RemoveListener(HandleSkillClicked);
            }

            if (upgradeRows != null)
            {
                for (int i = 0; i < upgradeRows.Length; i++)
                {
                    UpgradeRow row = upgradeRows[i];
                    if (row?.button == null) continue;

                    row.button.onClick.RemoveAllListeners();
                }
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (debugJumpButton != null)
            {
                debugJumpButton.onClick.RemoveListener(HandleDebugJumpClicked);
            }
#endif
        }

        private void OnDestroy()
        {
            if (player != null)
            {
                player.Damaged -= HandleDamaged;
            }

            if (enemy != null)
            {
                enemy.Damaged -= HandleDamaged;
            }
        }

        private void Update()
        {
            if (itemBarDirty)
            {
                RebuildItemBar();
                itemBarDirty = false;
            }

            if (homeVisible)
            {
                RefreshHome();
                return;
            }

            if (player == null || enemy == null) return;

            RefreshHealthBars();
            RefreshBattleTexts();
            RefreshItemBarInteractivity();
            RefreshOpponentIndicator();
        }

        private void ApplyPanelVisibility()
        {
            if (homePanel != null)
            {
                homePanel.SetActive(homeVisible && !settlementVisible);
            }

            if (battlePanel != null)
            {
                battlePanel.SetActive(!homeVisible);
            }

            if (settlementPanel != null)
            {
                settlementPanel.SetActive(settlementVisible);
            }

            if (pausePanel != null)
            {
                pausePanel.SetActive(pauseVisible);
            }
        }

        private void RefreshHome()
        {
            if (homeResourceText != null && progress != null)
            {
                homeResourceText.text = $"铜钱 {progress.coins}    材料 {progress.materials}";
            }

            if (homeStageInfoText != null)
            {
                string bossText = stageEnemyIsBoss ? "Boss 关" : "普通关";
                string windText = stageWindStrength > 0.01f
                    ? $"风场：{stageWindName} {stageWindStrength:0.0}"
                    : $"风场：{stageWindName}";
                int bestStage = progress != null ? Mathf.Max(progress.bestStage, progress.currentStage) : 1;
                homeStageInfoText.text =
                    $"当前：第 {stageNumber} 关  {bossText}\n" +
                    $"对手：{stageEnemyName}    武器：{stageEnemyWeapon}\n" +
                    $"技能：{stageEnemySkill}    {windText}\n" +
                    $"地貌：{stageTerrainName}  随机坡地  最高关：{bestStage}";
            }

            if (homeInventoryText != null && progress != null)
            {
                homeInventoryText.text =
                    $"回血丹 x{progress.healPillCount}    强力箭 x{progress.powerArrowCount}    护身符 x{progress.guardCharmCount}";
            }

            if (adRewardButtonText != null)
            {
                adRewardButtonText.text = adRewardInProgress ? "广告加载中" : "看广告领道具";
            }

            if (adRewardButton != null)
            {
                adRewardButton.interactable = !adRewardInProgress;
            }

            if (upgradeRows != null && progress != null && config != null)
            {
                for (int i = 0; i < upgradeRows.Length; i++)
                {
                    UpgradeRow row = upgradeRows[i];
                    if (row == null) continue;

                    int level = progress.GetUpgradeLevel(row.upgradeType);
                    UpgradeCostConfig costConfig = config.GetUpgradeCostConfig(row.upgradeType);
                    int coinCost = costConfig.GetCoinCost(level);
                    int materialCost = costConfig.GetMaterialCost(level);
                    string rowLabel = row.upgradeType == PrototypeUpgradeType.Attack ? "攻击等级" : "生命等级";

                    if (row.labelText != null)
                    {
                        row.labelText.text = $"{rowLabel} Lv.{level}";
                    }

                    if (row.costText != null)
                    {
                        row.costText.text = $"{coinCost}铜钱/{materialCost}材料";
                    }

                    if (row.button != null)
                    {
                        row.button.interactable = progress.coins >= coinCost && progress.materials >= materialCost;
                    }
                }
            }

            ApplyPreviewPalette();
        }

        private void ApplyPreviewPalette()
        {
            if (previewBodyImage != null)
            {
                previewBodyImage.color = new Color(0.82f, 0.2f, 0.15f, 1f);
            }

            if (previewHeadImage != null)
            {
                previewHeadImage.color = new Color(1f, 0.76f, 0.52f, 1f);
            }

            if (previewHatImage != null)
            {
                previewHatImage.color = new Color(0.08f, 0.29f, 0.25f, 1f);
            }

            if (previewArmImage != null)
            {
                previewArmImage.color = new Color(1f, 0.86f, 0.4f, 1f);
            }

            if (previewBowImage != null)
            {
                previewBowImage.color = new Color(0.95f, 0.72f, 0.24f, 1f);
            }
        }

        private void RefreshHealthBars()
        {
            RefreshHealthBlock(playerHealthFill, playerHealthValueText, player, playerHealthLabelText, "我方");
            RefreshHealthBlock(enemyHealthFill, enemyHealthValueText, enemy, enemyHealthLabelText, "敌方");
        }

        private void RefreshHealthBlock(Image fill, TMP_Text valueText, Combatant combatant, TMP_Text labelText, string label)
        {
            if (combatant == null) return;

            float health01 = combatant.MaxHealth <= 0 ? 0f : (float)combatant.Health / combatant.MaxHealth;

            if (fill != null)
            {
                fill.fillAmount = health01;
                fill.color = Color.Lerp(new Color(0.86f, 0.16f, 0.12f), new Color(0.2f, 0.82f, 0.45f), health01);
            }

            if (valueText != null)
            {
                valueText.text = $"{combatant.Health}/{combatant.MaxHealth}";
            }

            if (labelText != null)
            {
                labelText.text = label;
            }
        }

        private void RefreshBattleTexts()
        {
            if (battleStatusText != null)
            {
                battleStatusText.text = statusText;
            }

            if (battleStageInfoText != null)
            {
                string bossText = stageEnemyIsBoss ? "Boss" : "普通";
                battleStageInfoText.text = $"第 {stageNumber} 关  {bossText}：{stageEnemyName}  |  随机坡地  风：{stageWindName}";
            }

            if (aimInfoPanel != null)
            {
                aimInfoPanel.SetActive(hasAimData);
            }

            if (aimInfoText != null && hasAimData)
            {
                aimInfoText.text = $"角度 {aimAngle:0}°    力度 {aimPower}%    速度 {aimSpeed:0.0}";
            }

            RefreshPowerGauge();

            if (buffText != null)
            {
                string powerText = powerShotArmed ? "强力箭 已装填" : "强力箭 未装填";
                string shieldText = shieldValue > 0 ? $"护盾 {shieldValue}" : "护盾 无";
                string skillText = HasSkillButton
                    ? $"{skillName} {skillEnergy}/{skillEnergyMax}"
                    : "绝技 无";
                buffText.text = $"{powerText}  |  {shieldText}  |  {helperStatusText}  |  {skillText}";
            }

            if (skillButtonText != null)
            {
                skillButtonText.text = skillReady
                    ? skillName
                    : $"{skillName} {Mathf.RoundToInt((float)skillEnergy / Mathf.Max(1, skillEnergyMax) * 100f)}%";
            }
        }

        private void RefreshPowerGauge()
        {
            if (powerGaugeRoot != null)
            {
                powerGaugeRoot.SetActive(powerGaugeVisible);
            }

            if (powerGaugeFill != null)
            {
                powerGaugeFill.fillAmount = currentPowerGauge;
                // Cool when weak, hot when strong — same cue the trajectory line uses.
                powerGaugeFill.color = Color.Lerp(
                    new Color(0.45f, 0.78f, 1f, 1f),
                    new Color(1f, 0.42f, 0.28f, 1f),
                    currentPowerGauge);
            }

            if (powerGaugeDragHint != null)
            {
                // The "pull back" coaching line stays up through the first couple of
                // shots, then gets out of the way once the gesture is understood.
                bool stillLearning = shotsTakenThisSession < 3;
                float hintAlpha = (powerGaugeVisible || stillLearning) ? 1f : 0f;
                hintAlpha *= 1f - Mathf.Clamp01(currentPowerGauge * 2.2f);

                Color hintColor = powerGaugeDragHint.color;
                hintColor.a = Mathf.Clamp01(hintAlpha);
                powerGaugeDragHint.color = hintColor;
                powerGaugeDragHint.enabled = hintColor.a > 0.01f;
            }
        }

        /// <summary>
        /// Counts committed shots so the tutorial hint can retire itself.
        /// </summary>
        public void NotifyShotFired()
        {
            shotsTakenThisSession++;
        }

        private void RebuildItemBar()        {
            if (itemBarRoot == null || itemButtonTemplate == null) return;

            for (int i = 0; i < itemButtons.Count; i++)
            {
                if (itemButtons[i] != null)
                {
                    Destroy(itemButtons[i].gameObject);
                }
            }

            itemButtons.Clear();

            for (int i = 0; i < itemStates.Count; i++)
            {
                BattleItemRuntime item = itemStates[i];
                Button button = Instantiate(itemButtonTemplate, itemBarRoot);
                button.name = $"Item Button {item.ItemType}";
                button.gameObject.SetActive(true);

                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = $"{item.DisplayName} x{item.UsesRemaining}";
                }

                BattleItemType capturedType = item.ItemType;
                button.onClick.AddListener(() => ItemRequested?.Invoke(capturedType));
                itemButtons.Add(button);
            }
        }

        private void RefreshItemBarInteractivity()
        {
            for (int i = 0; i < itemButtons.Count && i < itemStates.Count; i++)
            {
                if (itemButtons[i] == null) continue;

                BattleItemRuntime item = itemStates[i];
                itemButtons[i].interactable = itemsEnabled && item.HasUses;
            }

            if (helperButton != null)
            {
                helperButton.interactable = itemsEnabled && helperReady;
            }

            if (skillButton != null)
            {
                skillButton.interactable = itemsEnabled && skillReady;
            }
        }

        private void RefreshOpponentIndicator()
        {
            if (opponentIndicator == null || battleCamera == null || enemy == null || player == null) return;

            Vector3 markerWorldPosition = enemy.LaunchPoint.position;
            Vector3 markerScreenPosition = battleCamera.WorldToScreenPoint(markerWorldPosition);
            float distance = Mathf.Abs(enemy.transform.position.x - player.transform.position.x);

            float screenWidth = Mathf.Max(1f, Screen.width);
            float screenHeight = Mathf.Max(1f, Screen.height);
            float marginX = screenWidth * 0.14f;
            float marginY = screenHeight * 0.18f;

            bool onScreen = markerScreenPosition.z > 0f
                && markerScreenPosition.x > marginX
                && markerScreenPosition.x < screenWidth - marginX
                && markerScreenPosition.y > marginY
                && markerScreenPosition.y < screenHeight - marginY;

            // Only show the pointer when the opponent is off-screen.
            opponentIndicator.gameObject.SetActive(!onScreen);
            if (onScreen) return;

            // Direction from the screen centre toward the opponent's screen position.
            Vector2 screenCenter = new Vector2(screenWidth * 0.5f, screenHeight * 0.5f);
            Vector2 direction = new Vector2(
                markerScreenPosition.x - screenCenter.x,
                markerScreenPosition.y - screenCenter.y);
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = Vector2.right;
            }

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            if (opponentIndicatorText != null)
            {
                opponentIndicatorText.text = $"{GetDirectionArrow(angle)} 敌方 {distance:0.0}m";
            }

            // Clamp the pointer to the screen edge so it stays fully visible.
            float indicatorHalfWidth = opponentIndicator.sizeDelta.x * 0.5f;
            float indicatorHalfHeight = opponentIndicator.sizeDelta.y * 0.5f;
            float clampedX = Mathf.Clamp(
                markerScreenPosition.x,
                indicatorHalfWidth + 8f,
                screenWidth - indicatorHalfWidth - 8f);
            float clampedY = Mathf.Clamp(
                markerScreenPosition.y,
                indicatorHalfHeight + 8f,
                screenHeight - indicatorHalfHeight - 8f);

            opponentIndicator.position = new Vector3(clampedX, clampedY, 0f);
        }

        private static string GetDirectionArrow(float angleDegrees)
        {
            // Normalize to [0, 360).
            float angle = angleDegrees % 360f;
            if (angle < 0f) angle += 360f;

            // 8-way arrow, right = 0°, counter-clockwise positive.
            if (angle >= 337.5f || angle < 22.5f) return "\u2192"; // →
            if (angle < 67.5f) return "\u2197";                    // ↗
            if (angle < 112.5f) return "\u2191";                   // ↑
            if (angle < 157.5f) return "\u2196";                   // ↖
            if (angle < 202.5f) return "\u2190";                   // ←
            if (angle < 247.5f) return "\u2199";                   // ↙
            if (angle < 292.5f) return "\u2193";                   // ↓
            return "\u2198";                                       // ↘
        }

        private void HandleDamaged(Combatant combatant, int damage)
        {
            string target = combatant == player ? "我方" : "敌方";
            statusText = $"{target} -{damage}";
        }

        private void HandleStartBattleClicked()
        {
            StartBattleRequested?.Invoke();
        }

        private void HandleAdRewardClicked()
        {
            AdRewardRequested?.Invoke();
        }

        private void HandleRetryClicked()
        {
            RetryRequested?.Invoke();
        }

        private void HandleHomeClicked()
        {
            HomeRequested?.Invoke();
        }

        private void HandlePauseClicked()
        {
            PauseRequested?.Invoke();
        }

        private void HandleResumeClicked()
        {
            ResumeRequested?.Invoke();
        }

        private void HandlePauseRetryClicked()
        {
            RetryRequested?.Invoke();
        }

        private void HandlePauseHomeClicked()
        {
            HomeRequested?.Invoke();
        }

        private void HandleHelperClicked()
        {
            HelperRequested?.Invoke();
        }

        private void HandleSkillClicked()
        {
            SkillRequested?.Invoke();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void HandleDebugJumpClicked()
        {
            if (debugStageInput != null)
            {
                debugStageInputText = debugStageInput.text;
            }

            if (BattleStageDebugTools.TryParseTargetStage(debugStageInputText, out int targetStage))
            {
                debugStageInputText = targetStage.ToString();
                debugStageStatusText = $"已切到 {targetStage}";
                if (debugStageInput != null)
                {
                    debugStageInput.text = debugStageInputText;
                }

                if (debugStatusText != null)
                {
                    debugStatusText.text = debugStageStatusText;
                }

                DebugStageJumpRequested?.Invoke(targetStage);
            }
            else
            {
                debugStageStatusText = "输入数字";
                if (debugStatusText != null)
                {
                    debugStatusText.text = debugStageStatusText;
                }
            }
        }
#endif

        private bool HasSkillButton => config?.skill != null && config.skill.enabled;
    }
}
