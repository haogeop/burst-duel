using UnityEngine;

namespace BurstDuel.Battle
{
    public sealed class BattlePrototypeBootstrap : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Combatant playerCombatantPrefab;
        [SerializeField] private Combatant enemyCombatantPrefab;
        [SerializeField] private Transform helperPrefab;
        [SerializeField] private BattleHud hudPrefab;

        [Header("Art Assets")]
        [SerializeField] private Material trajectoryLineMaterial;
        [SerializeField] private Material vfxParticleMaterial;
        [SerializeField] private Sprite pulseRingSprite;
        [SerializeField] private Sprite bonusZoneFrameSprite;
        [SerializeField] private Sprite terrainSquareSprite;
        [SerializeField] private Sprite terrainHardCircleSprite;

        [Header("Scene")]
        [SerializeField] private Camera battleCamera;

        [Header("Progress API")]
        [SerializeField] private bool enableHttpProgressSync;
        [SerializeField] private ProgressApiTransport progressApiTransport = ProgressApiTransport.UnityWebRequest;
        [SerializeField] private string progressApiBaseUrl = "http://127.0.0.1:8080/api";
        [SerializeField] private string progressApiPathPrefix = "/api";
        [SerializeField] private string douyinCloudEnvId = string.Empty;
        [SerializeField] private string douyinCloudServiceId = "burst-duel-game-api";
        [SerializeField] private string progressDebugOpenId = "local-player-1";
        [SerializeField] private bool forceDouyinLogin;

        [Header("Rewarded Ad")]
        [SerializeField] private RewardedAdServiceMode rewardedAdMode = RewardedAdServiceMode.EditorMock;
        [SerializeField] private string rewardedVideoAdUnitId = string.Empty;
        [SerializeField] private string rewardedAdPlacementId = "prototype-home";

        [SerializeField] private BattlePrototypeConfig battleConfig;

        private void Awake()
        {
            EnsureConfig();
            EnsureCamera();
            BuildPrototypeBattle();
        }

        private void EnsureConfig()
        {
            if (battleConfig == null)
            {
                battleConfig = BattlePrototypeConfig.CreateDefault();
            }

            battleConfig.progressService.mode = enableHttpProgressSync
                ? ProgressServiceMode.LocalJsonWithHttpSync
                : ProgressServiceMode.LocalJson;
            battleConfig.progressService.transport = progressApiTransport;
            battleConfig.progressService.apiBaseUrl = progressApiBaseUrl;
            battleConfig.progressService.apiPathPrefix = progressApiPathPrefix;
            battleConfig.progressService.douyinCloudEnvId = douyinCloudEnvId;
            battleConfig.progressService.douyinCloudServiceId = douyinCloudServiceId;
            battleConfig.progressService.debugOpenId = progressDebugOpenId;
            battleConfig.progressService.forceDouyinLogin = forceDouyinLogin;
            battleConfig.rewardedAd.mode = rewardedAdMode;
            battleConfig.rewardedAd.rewardedVideoAdUnitId = rewardedVideoAdUnitId;
            battleConfig.rewardedAd.placementId = rewardedAdPlacementId;
        }

        private void EnsureCamera()
        {
            if (battleCamera == null)
            {
                battleCamera = Camera.main;
            }

            if (battleCamera == null)
            {
                GameObject cameraObject = new GameObject("Battle Camera");
                battleCamera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
            }

            battleCamera.orthographic = true;
            battleCamera.orthographicSize = 4.6f;
            battleCamera.transform.position = new Vector3(battleConfig.player.spawnPosition.x, 0.6f, -10f);
            battleCamera.clearFlags = CameraClearFlags.SolidColor;
            battleCamera.backgroundColor = BurstPalette.Sky;
        }

        private void BuildPrototypeBattle()
        {
            if (projectilePrefab == null || playerCombatantPrefab == null || enemyCombatantPrefab == null)
            {
                Debug.LogError("[BattlePrototypeBootstrap] Prefab references missing. Run 'Burst Duel/Build Prototype Assets' first.");
                return;
            }

            GameObject systems = new GameObject("Battle Systems");
            systems.transform.SetParent(transform);

            AimController aimController = systems.AddComponent<AimController>();
            aimController.ConfigureCamera(battleCamera);

            BattleCameraController cameraController = systems.AddComponent<BattleCameraController>();
            cameraController.Configure(battleCamera);

            BattleVfxController vfxController = systems.AddComponent<BattleVfxController>();
            vfxController.Bind(systems.transform);
            vfxController.ConfigureAssets(vfxParticleMaterial, pulseRingSprite);

            BattleTerrainRenderer terrainRenderer = systems.AddComponent<BattleTerrainRenderer>();
            terrainRenderer.Bind(transform);
            terrainRenderer.ConfigureAssets(terrainSquareSprite, terrainHardCircleSprite);

            BattleBonusZoneRenderer bonusZoneRenderer = systems.AddComponent<BattleBonusZoneRenderer>();
            bonusZoneRenderer.Bind(transform);
            bonusZoneRenderer.ConfigureAssets(bonusZoneFrameSprite);

            LineRenderer lineRenderer = systems.AddComponent<LineRenderer>();
            lineRenderer.useWorldSpace = true;
            lineRenderer.widthMultiplier = 0.035f;
            lineRenderer.numCapVertices = 4;
            lineRenderer.material = trajectoryLineMaterial != null
                ? trajectoryLineMaterial
                : new Material(Shader.Find("Sprites/Default"));
            lineRenderer.startColor = new Color(1f, 0.86f, 0.32f, 0.8f);
            lineRenderer.endColor = new Color(1f, 0.86f, 0.32f, 0.2f);
            TrajectoryPreview trajectoryPreview = systems.AddComponent<TrajectoryPreview>();

            Combatant player = SpawnCombatant(playerCombatantPrefab, battleConfig.player);
            Combatant enemy = SpawnCombatant(enemyCombatantPrefab, battleConfig.enemy);
            if (player == null || enemy == null) return;

            Transform helperLaunchPoint = SpawnHelper(player.transform);

            BattleHud battleHud;
            if (hudPrefab != null)
            {
                battleHud = Instantiate(hudPrefab, systems.transform);
            }
            else
            {
                Debug.LogError("[BattlePrototypeBootstrap] HUD prefab missing. Run 'Burst Duel/Build Prototype Assets' first.");
                battleHud = systems.AddComponent<BattleHud>();
            }

            battleHud.Bind(player, enemy, battleCamera, battleConfig);

            TurnBattleController controller = systems.AddComponent<TurnBattleController>();
            controller.Configure(
                player,
                enemy,
                helperLaunchPoint,
                aimController,
                trajectoryPreview,
                projectilePrefab,
                battleHud,
                cameraController,
                battleConfig);
        }

        private Combatant SpawnCombatant(Combatant prefab, CombatantBattleConfig config)
        {
            Combatant combatant = Instantiate(prefab);
            combatant.name = config.combatantId == "player" ? "Player Prototype" : "Enemy Prototype";
            combatant.transform.position = config.spawnPosition;
            combatant.Configure(
                config.combatantId,
                config.maxHealth,
                combatant.LaunchPoint,
                config.projectileSpeedMultiplier);
            return combatant;
        }

        private Transform SpawnHelper(Transform playerRoot)
        {
            if (helperPrefab == null) return null;

            Transform helper = Instantiate(helperPrefab, transform);
            helper.name = "Paper Helper Prototype";
            helper.position = playerRoot.position + new Vector3(1.25f, -0.08f, 0f);

            Transform launchPoint = helper.Find("Helper Launch Point");
            if (launchPoint == null)
            {
                Debug.LogError("[BattlePrototypeBootstrap] Helper prefab is missing the 'Helper Launch Point' child.");
                return null;
            }

            return launchPoint;
        }
    }
}
