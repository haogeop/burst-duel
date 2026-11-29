using System;
using UnityEngine;

namespace BurstDuel.Battle
{
    public enum BattleItemType
    {
        HealPill,
        PowerArrow,
        GuardCharm,
    }

    public enum PrototypeUpgradeType
    {
        Attack,
        Health,
    }

    public enum ProgressServiceMode
    {
        LocalJson,
        LocalJsonWithHttpSync,
    }

    public enum ProgressApiTransport
    {
        UnityWebRequest,
        DouyinCloudCallContainer,
    }

    public enum RewardedAdServiceMode
    {
        EditorMock,
        DouyinRewardedVideo,
    }

    [Serializable]
    public sealed class CombatantBattleConfig
    {
        public string combatantId = "combatant";
        public int maxHealth = 100;
        public float projectileSpeedMultiplier = 1f;
        public Vector3 spawnPosition;
    }

    [Serializable]
    public sealed class ProjectileBattleConfig
    {
        public int baseDamage = 20;
        public float lifeSeconds = 8f;
        public float powerArrowDamageMultiplier = 1.6f;
        public float helperDamageMultiplier = 0.45f;
        public ProjectileImpactProfile normalImpact = ProjectileImpactProfile.Standard;
        public ProjectileImpactProfile powerArrowImpact = new ProjectileImpactProfile
        {
            forceMultiplier = 1.18f,
            liftMultiplier = 1.08f,
            torqueMultiplier = 1.05f,
            durationMultiplier = 1.05f,
            allowLaunch = true,
        };
    }

    [Serializable]
    public sealed class BattleItemConfig
    {
        public BattleItemType itemType;
        public string displayName = "道具";
        public int usesPerBattle = 1;
        public int healAmount;
        public float damageMultiplier = 1f;
        public int shieldValue;
    }

    [Serializable]
    public sealed class HelperBattleConfig
    {
        public bool enabled = true;
        public string displayName = "纸人";
        public int triggerEveryPlayerTurns = 3;
        public float projectileSpeedMultiplier = 0.88f;
        public ProjectileImpactProfile impact = new ProjectileImpactProfile
        {
            forceMultiplier = 0.68f,
            liftMultiplier = 0.72f,
            torqueMultiplier = 0.65f,
            durationMultiplier = 0.78f,
            allowLaunch = true,
        };
    }

    [Serializable]
    public sealed class SkillBattleConfig
    {
        public bool enabled = true;
        public string displayName = "爆裂箭";
        public int maxEnergy = 100;
        public int startingEnergy = 35;
        public int energyPerPlayerTurn = 20;
        public int energyOnHit = 25;
        public int energyOnDamaged = 15;
        public float damageMultiplier = 1.85f;
        public float projectileSpeedMultiplier = 0.92f;
        public float hitRadius = 0.34f;
        public float visualScaleMultiplier = 1.35f;
        public ProjectileImpactProfile impact = new ProjectileImpactProfile
        {
            forceMultiplier = 1.45f,
            liftMultiplier = 1.3f,
            torqueMultiplier = 1.2f,
            durationMultiplier = 1.15f,
            allowLaunch = true,
        };
    }

    [Serializable]
    public sealed class AiBattleConfig
    {
        public float turnDelay = 0.8f;
        [Range(0f, 1f)] public float hitChance = 0.58f;
        public Vector2 hitOffsetMin = new Vector2(-0.22f, -0.18f);
        public Vector2 hitOffsetMax = new Vector2(0.22f, 0.26f);
        public Vector2 missHorizontalOffset = new Vector2(0.9f, 1.85f);
        public Vector2 missVerticalOffset = new Vector2(-0.85f, 0.95f);
        public Vector2 flightTimeRange = new Vector2(1.2f, 1.55f);
    }

    [Serializable]
    public sealed class BattleRewardConfig
    {
        public int winCoins = 80;
        public int loseCoins = 25;
        public int winMaterials = 2;
        public int loseMaterials = 1;
    }

    [Serializable]
    public sealed class StageEnemyConfig
    {
        public string enemyId = "bandit_blade";
        public string displayName = "山贼刀客";
        public string weaponName = "飞斧";
        public string skillName = "劈山斧";
        public int firstStage = 1;
        public bool boss;
        public Color bodyColor = new Color(0.55f, 0.18f, 0.16f);
        public Color accentColor = new Color(0.16f, 0.28f, 0.24f);
        public Color weaponColor = new Color(0.72f, 0.6f, 0.34f);
        public float healthMultiplier = 1f;
        public float damageMultiplier = 1f;
        public float projectileSpeedMultiplier = 1f;
        public float aiHitChanceBonus;
        public int shieldValue;
        public int bossSkillEveryEnemyTurns;
        public float bossSkillDamageMultiplier = 1.35f;
        public float bossSkillHitRadius = 0.22f;
        public float bossSkillVisualScale = 1.2f;
        public ProjectileImpactProfile impact = ProjectileImpactProfile.Standard;
        public ProjectileImpactProfile bossSkillImpact = new ProjectileImpactProfile
        {
            forceMultiplier = 1.22f,
            liftMultiplier = 1.14f,
            torqueMultiplier = 1.1f,
            durationMultiplier = 1.05f,
            allowLaunch = true,
        };
    }

    public enum TerrainObstacleMode
    {
        DecorativeOnly,
        ValidatedGameplay,
    }

    [Serializable]
    public sealed class StageTerrainConfig
    {
        public string terrainId = "mountain_night";
        public string displayName = "云岭夜色";
        public int firstStage = 1;
        public Color skyColor = new Color(0.05f, 0.12f, 0.18f);
        public Color farMountainColor = new Color(0.06f, 0.2f, 0.27f);
        public Color nearMountainColor = new Color(0.08f, 0.32f, 0.34f);
        public Color groundColor = new Color(0.05f, 0.15f, 0.17f);
        public Color platformColor = new Color(0.12f, 0.28f, 0.24f);
        public Color mistColor = new Color(0.45f, 0.82f, 0.7f, 0.18f);
        public Color accentColor = new Color(1f, 0.83f, 0.42f);
        public TerrainObstacleMode obstacleMode = TerrainObstacleMode.DecorativeOnly;
    }

    [Serializable]
    public sealed class BattleTerrainProfileConfig
    {
        public float startX = -32f;
        public float endX = 32f;
        public float baseCharacterY = -2.0f;
        public float minCharacterY = -3.4f;
        public float maxCharacterY = -0.6f;
        public float surfaceOffset = -0.14f;
        public float bottomY = -5.6f;
        [Range(17, 97)] public int sampleCount = 65;
        [Range(0.05f, 1.2f)] public float randomAmplitude = 1.15f;
        [Range(0.1f, 0.9f)] public float smoothing = 0.5f;
    }

    [Serializable]
    public sealed class StageWindConfig
    {
        public string windId = "calm";
        public string displayName = "静风";
        public int firstStage = 1;
        public Vector2 acceleration = Vector2.zero;
    }

    public enum StageBonusZoneMovementMode
    {
        Random,
        Fixed,
        Horizontal,
    }

    [Serializable]
    public sealed class StageBonusZoneConfig
    {
        public string zoneId = "bonus_x2";
        public string displayName = "聚气区 x2";
        public int firstStage = 3;
        public bool randomizePlacement = true;
        [Range(0.05f, 0.95f)] public Vector2 horizontalPositionRange = new Vector2(0.34f, 0.66f);
        public Vector2 verticalPositionRange = new Vector2(0.8f, 2.25f);
        public StageBonusZoneMovementMode movementMode = StageBonusZoneMovementMode.Random;
        public float movementDistance = 0.75f;
        public float movementSpeed = 1.1f;
        public Vector2 size = new Vector2(0.65f, 2.4f);
        [Min(2)] public int spreadCount = 2;
        public Color zoneColor = new Color(0.32f, 0.9f, 0.95f, 0.32f);
    }

    [Serializable]
    public sealed class StageProgressionConfig
    {
        public int bossEveryStages = 5;
        public float healthGrowthPerStage = 0.09f;
        public float damageGrowthPerStage = 0.055f;
        public float projectileSpeedGrowthPerStage = 0.018f;
        public float aiHitGrowthPerStage = 0.015f;
        [Range(0f, 1f)] public float maxAiHitChance = 0.82f;
        public int winCoinPerStage = 8;
        public int winMaterialEveryStages = 3;
        public int bossBonusCoins = 60;
        public int bossBonusMaterials = 2;
        public StageTerrainConfig[] terrainRules =
        {
            new StageTerrainConfig
            {
                terrainId = "lilong_street",
                displayName = "弄堂街市",
                firstStage = 1,
                skyColor = BurstPalette.Sky,
                farMountainColor = BurstPalette.RooftopFar,
                nearMountainColor = BurstPalette.FacadeGreen,
                groundColor = BurstPalette.Ground,
                platformColor = BurstPalette.Platform,
                mistColor = BurstPalette.Fog,
                accentColor = BurstPalette.Lantern,
                obstacleMode = TerrainObstacleMode.DecorativeOnly,
            },
            new StageTerrainConfig
            {
                terrainId = "lilong_dawn",
                displayName = "晨雾弄堂",
                firstStage = 3,
                skyColor = BurstPalette.Hex("BEC7CC"),
                farMountainColor = BurstPalette.Hex("A3AEB8"),
                nearMountainColor = BurstPalette.Hex("8D9A83"),
                groundColor = BurstPalette.Hex("A8AAAA"),
                platformColor = BurstPalette.Hex("969898"),
                mistColor = BurstPalette.Hex("D2D6D8", 0.5f),
                accentColor = BurstPalette.Hex("E0A05A"),
                obstacleMode = TerrainObstacleMode.DecorativeOnly,
            },
            new StageTerrainConfig
            {
                terrainId = "lilong_dusk",
                displayName = "暮色街市",
                firstStage = 8,
                skyColor = BurstPalette.Hex("9FA8B2"),
                farMountainColor = BurstPalette.Hex("8794A0"),
                nearMountainColor = BurstPalette.Hex("9AA69B"),
                groundColor = BurstPalette.Hex("989A9C"),
                platformColor = BurstPalette.Hex("87898B"),
                mistColor = BurstPalette.Hex("C8CBCE", 0.45f),
                accentColor = BurstPalette.Lantern,
                obstacleMode = TerrainObstacleMode.DecorativeOnly,
            },
            new StageTerrainConfig
            {
                terrainId = "lilong_rain",
                displayName = "雨夜后巷",
                firstStage = 12,
                skyColor = BurstPalette.Hex("6E7A88"),
                farMountainColor = BurstPalette.Hex("5C6874"),
                nearMountainColor = BurstPalette.Hex("5F6A70"),
                groundColor = BurstPalette.Hex("6A6C70"),
                platformColor = BurstPalette.Hex("5C5E62"),
                mistColor = BurstPalette.Hex("8A939C", 0.4f),
                accentColor = BurstPalette.Hex("C98446"),
                obstacleMode = TerrainObstacleMode.DecorativeOnly,
            },
            new StageTerrainConfig
            {
                terrainId = "lilong_noon",
                displayName = "正午晒场",
                firstStage = 16,
                skyColor = BurstPalette.Hex("C3CBD0"),
                farMountainColor = BurstPalette.Hex("AAB5BC"),
                nearMountainColor = BurstPalette.Hex("B3B79E"),
                groundColor = BurstPalette.Hex("B2B4B2"),
                platformColor = BurstPalette.Hex("A0A2A2"),
                mistColor = BurstPalette.Hex("DDE0E1", 0.45f),
                accentColor = BurstPalette.Hex("E8AE63"),
                obstacleMode = TerrainObstacleMode.DecorativeOnly,
            },
            new StageTerrainConfig
            {
                terrainId = "lilong_alley",
                displayName = "深处窄巷",
                firstStage = 20,
                skyColor = BurstPalette.Hex("7C8794"),
                farMountainColor = BurstPalette.Hex("67717C"),
                nearMountainColor = BurstPalette.Hex("6B7466"),
                groundColor = BurstPalette.Hex("74767A"),
                platformColor = BurstPalette.Hex("66686C"),
                mistColor = BurstPalette.Hex("99A0A6", 0.42f),
                accentColor = BurstPalette.Hex("C97C42"),
                obstacleMode = TerrainObstacleMode.DecorativeOnly,
            },
        };
        public StageWindConfig[] windRules =
        {
            new StageWindConfig
            {
                windId = "calm",
                displayName = "静风",
                firstStage = 1,
                acceleration = Vector2.zero,
            },
            new StageWindConfig
            {
                windId = "east_push",
                displayName = "东向风",
                firstStage = 3,
                acceleration = new Vector2(1.1f, 0f),
            },
            new StageWindConfig
            {
                windId = "west_push",
                displayName = "西向风",
                firstStage = 7,
                acceleration = new Vector2(-1.35f, 0f),
            },
            new StageWindConfig
            {
                windId = "valley_crosswind",
                displayName = "山谷侧风",
                firstStage = 12,
                acceleration = new Vector2(0.65f, 0.18f),
            },
            new StageWindConfig
            {
                windId = "turbulent_wind",
                displayName = "乱流",
                firstStage = 17,
                acceleration = new Vector2(-0.9f, -0.08f),
            },
            new StageWindConfig
            {
                windId = "demon_wind",
                displayName = "妖风",
                firstStage = 20,
                acceleration = new Vector2(-1.8f, 0.32f),
            },
        };
        public StageBonusZoneConfig[] bonusZoneRules =
        {
            new StageBonusZoneConfig
            {
                zoneId = "bonus_x2",
                displayName = "聚气区 x2",
                firstStage = 3,
                randomizePlacement = true,
                horizontalPositionRange = new Vector2(0.34f, 0.66f),
                verticalPositionRange = new Vector2(0.8f, 2.25f),
                movementMode = StageBonusZoneMovementMode.Random,
                movementDistance = 0.75f,
                movementSpeed = 1.1f,
                size = new Vector2(0.65f, 2.4f),
                spreadCount = 2,
                zoneColor = new Color(0.32f, 0.9f, 0.95f, 0.32f),
            },
            new StageBonusZoneConfig
            {
                zoneId = "bonus_x3",
                displayName = "破势区 x3",
                firstStage = 7,
                randomizePlacement = true,
                horizontalPositionRange = new Vector2(0.3f, 0.7f),
                verticalPositionRange = new Vector2(0.95f, 2.35f),
                movementMode = StageBonusZoneMovementMode.Random,
                movementDistance = 0.9f,
                movementSpeed = 1.25f,
                size = new Vector2(0.58f, 2.15f),
                spreadCount = 3,
                zoneColor = new Color(1f, 0.76f, 0.26f, 0.34f),
            },
            new StageBonusZoneConfig
            {
                zoneId = "bonus_x5",
                displayName = "焚天区 x5",
                firstStage = 12,
                randomizePlacement = true,
                horizontalPositionRange = new Vector2(0.38f, 0.62f),
                verticalPositionRange = new Vector2(0.85f, 2.1f),
                movementMode = StageBonusZoneMovementMode.Random,
                movementDistance = 0.65f,
                movementSpeed = 1.4f,
                size = new Vector2(0.5f, 1.9f),
                spreadCount = 5,
                zoneColor = new Color(1f, 0.32f, 0.16f, 0.36f),
            },
            new StageBonusZoneConfig
            {
                zoneId = "bonus_demon_x5",
                displayName = "妖火区 x5",
                firstStage = 20,
                randomizePlacement = true,
                horizontalPositionRange = new Vector2(0.42f, 0.58f),
                verticalPositionRange = new Vector2(1.05f, 2.45f),
                movementMode = StageBonusZoneMovementMode.Random,
                movementDistance = 0.85f,
                movementSpeed = 1.55f,
                size = new Vector2(0.46f, 1.75f),
                spreadCount = 5,
                zoneColor = new Color(0.78f, 0.42f, 1f, 0.38f),
            },
        };

        public StageEnemyConfig[] enemies =
        {
            new StageEnemyConfig
            {
                enemyId = "bandit_blade",
                displayName = "山贼刀客",
                weaponName = "飞斧",
                skillName = "劈山斧",
                firstStage = 1,
                bodyColor = BurstPalette.EnemyBody,
                accentColor = BurstPalette.EnemyTrim,
                weaponColor = BurstPalette.Weapon,
            },
            new StageEnemyConfig
            {
                enemyId = "wooden_automaton",
                displayName = "机关傀儡",
                weaponName = "连弩机关",
                skillName = "机关连发",
                firstStage = 5,
                boss = true,
                bodyColor = BurstPalette.Hex("6B5A46"),
                accentColor = BurstPalette.Hex("8A7350"),
                weaponColor = BurstPalette.Hex("C07C42"),
                healthMultiplier = 1.28f,
                damageMultiplier = 1.12f,
                aiHitChanceBonus = 0.04f,
                shieldValue = 18,
                bossSkillEveryEnemyTurns = 2,
                bossSkillDamageMultiplier = 1.18f,
                bossSkillHitRadius = 0.2f,
                bossSkillVisualScale = 1.18f,
            },
            new StageEnemyConfig
            {
                enemyId = "mechanic_crossbow",
                displayName = "机关弩手",
                weaponName = "机关弩",
                skillName = "连弩点射",
                firstStage = 6,
                bodyColor = BurstPalette.Hex("4A4238"),
                accentColor = BurstPalette.Hex("6A6154"),
                weaponColor = BurstPalette.Hex("B0A88E"),
                aiHitChanceBonus = 0.02f,
            },
            new StageEnemyConfig
            {
                enemyId = "flame_taoist",
                displayName = "赤焰道士",
                weaponName = "火符",
                skillName = "赤焰符阵",
                firstStage = 10,
                boss = true,
                bodyColor = BurstPalette.Hex("8C6B4A"),
                accentColor = BurstPalette.Hex("A8825A"),
                weaponColor = BurstPalette.Hex("9AA4A8"),
                healthMultiplier = 1.38f,
                damageMultiplier = 1.22f,
                projectileSpeedMultiplier = 1.04f,
                aiHitChanceBonus = 0.06f,
                shieldValue = 24,
                bossSkillEveryEnemyTurns = 2,
                bossSkillDamageMultiplier = 1.32f,
                bossSkillHitRadius = 0.26f,
                bossSkillVisualScale = 1.28f,
            },
            new StageEnemyConfig
            {
                enemyId = "talisman_wanderer",
                displayName = "符箓散修",
                weaponName = "纸符",
                skillName = "符火",
                firstStage = 11,
                bodyColor = BurstPalette.Hex("3E4A44"),
                accentColor = BurstPalette.Hex("5A6A60"),
                weaponColor = BurstPalette.Hex("C98A4A"),
                projectileSpeedMultiplier = 1.03f,
                aiHitChanceBonus = 0.03f,
            },
            new StageEnemyConfig
            {
                enemyId = "black_armor_general",
                displayName = "黑甲女将",
                weaponName = "破阵枪",
                skillName = "破军投枪",
                firstStage = 15,
                boss = true,
                bodyColor = BurstPalette.Hex("5A3A38"),
                accentColor = BurstPalette.Hex("7A5048"),
                weaponColor = BurstPalette.Hex("D08A5A"),
                healthMultiplier = 1.5f,
                damageMultiplier = 1.36f,
                projectileSpeedMultiplier = 1.08f,
                aiHitChanceBonus = 0.08f,
                shieldValue = 34,
                bossSkillEveryEnemyTurns = 2,
                bossSkillDamageMultiplier = 1.48f,
                bossSkillHitRadius = 0.2f,
                bossSkillVisualScale = 1.32f,
            },
            new StageEnemyConfig
            {
                enemyId = "black_armor_scout",
                displayName = "黑甲斥候",
                weaponName = "短枪",
                skillName = "急投",
                firstStage = 16,
                bodyColor = BurstPalette.Hex("33383F"),
                accentColor = BurstPalette.Hex("4A5058"),
                weaponColor = BurstPalette.Hex("A8B0B4"),
                damageMultiplier = 1.06f,
                projectileSpeedMultiplier = 1.05f,
            },
            new StageEnemyConfig
            {
                enemyId = "mountain_sea_king",
                displayName = "山海妖王",
                weaponName = "妖弓",
                skillName = "妖风箭",
                firstStage = 20,
                boss = true,
                bodyColor = BurstPalette.Hex("2C3238"),
                accentColor = BurstPalette.Hex("3E444C"),
                weaponColor = BurstPalette.Hex("8E9698"),
                healthMultiplier = 1.68f,
                damageMultiplier = 1.48f,
                projectileSpeedMultiplier = 1.12f,
                aiHitChanceBonus = 0.1f,
                shieldValue = 45,
                bossSkillEveryEnemyTurns = 2,
                bossSkillDamageMultiplier = 1.58f,
                bossSkillHitRadius = 0.32f,
                bossSkillVisualScale = 1.4f,
            },
            new StageEnemyConfig
            {
                enemyId = "demon_wind_archer",
                displayName = "妖风射手",
                weaponName = "骨箭",
                skillName = "妖风",
                firstStage = 21,
                bodyColor = BurstPalette.Hex("463C30"),
                accentColor = BurstPalette.Hex("5E5240"),
                weaponColor = BurstPalette.Hex("C2A268"),
                aiHitChanceBonus = 0.04f,
                projectileSpeedMultiplier = 1.06f,
            },
        };

    }

    public readonly struct ResolvedStage
    {
        public ResolvedStage(
            int stageNumber,
            StageEnemyConfig enemyConfig,
            int enemyMaxHealth,
            float enemyDamageMultiplier,
            float enemyProjectileSpeedMultiplier,
            float enemyHitChance,
            int enemyShieldValue,
            StageWindConfig windConfig,
            Vector2 windAcceleration,
            StageTerrainConfig terrainConfig,
            StageBonusZoneConfig bonusZoneConfig)
        {
            StageNumber = stageNumber;
            EnemyConfig = enemyConfig;
            EnemyMaxHealth = enemyMaxHealth;
            EnemyDamageMultiplier = enemyDamageMultiplier;
            EnemyProjectileSpeedMultiplier = enemyProjectileSpeedMultiplier;
            EnemyHitChance = enemyHitChance;
            EnemyShieldValue = enemyShieldValue;
            WindConfig = windConfig;
            WindAcceleration = windAcceleration;
            TerrainConfig = terrainConfig;
            BonusZoneConfig = bonusZoneConfig;
        }

        public int StageNumber { get; }
        public StageEnemyConfig EnemyConfig { get; }
        public int EnemyMaxHealth { get; }
        public float EnemyDamageMultiplier { get; }
        public float EnemyProjectileSpeedMultiplier { get; }
        public float EnemyHitChance { get; }
        public int EnemyShieldValue { get; }
        public StageWindConfig WindConfig { get; }
        public Vector2 WindAcceleration { get; }
        public StageTerrainConfig TerrainConfig { get; }
        public StageBonusZoneConfig BonusZoneConfig { get; }
        public bool IsBoss => EnemyConfig != null && EnemyConfig.boss;
        public string EnemyName => string.IsNullOrWhiteSpace(EnemyConfig?.displayName) ? "敌方" : EnemyConfig.displayName;
        public string WeaponName => string.IsNullOrWhiteSpace(EnemyConfig?.weaponName) ? "武器" : EnemyConfig.weaponName;
        public string SkillName => string.IsNullOrWhiteSpace(EnemyConfig?.skillName) ? "技能" : EnemyConfig.skillName;
        public string WindName => string.IsNullOrWhiteSpace(WindConfig?.displayName) ? "静风" : WindConfig.displayName;
        public string TerrainName => string.IsNullOrWhiteSpace(TerrainConfig?.displayName) ? "默认地形" : TerrainConfig.displayName;
        public string BonusZoneName => string.IsNullOrWhiteSpace(BonusZoneConfig?.displayName) ? "无" : BonusZoneConfig.displayName;
    }

    [Serializable]
    public sealed class ProgressServiceConfig
    {
        public ProgressServiceMode mode = ProgressServiceMode.LocalJson;
        public ProgressApiTransport transport = ProgressApiTransport.UnityWebRequest;
        public string apiBaseUrl = "http://127.0.0.1:8080/api";
        public string apiPathPrefix = "/api";
        public string douyinCloudEnvId = string.Empty;
        public string douyinCloudServiceId = "burst-duel-game-api";
        public string debugOpenId = "local-player-1";
        public bool forceDouyinLogin;
        public float timeoutSeconds = 5f;
    }

    [Serializable]
    public sealed class RewardedAdServiceConfig
    {
        public RewardedAdServiceMode mode = RewardedAdServiceMode.EditorMock;
        public string rewardedVideoAdUnitId = string.Empty;
        public string placementId = "prototype-home";
        public float editorMockDelaySeconds = 0.35f;
        public float timeoutSeconds = 20f;
    }

    public readonly struct BattleRewardResult
    {
        public BattleRewardResult(int coins, int materials)
        {
            Coins = coins;
            Materials = materials;
        }

        public int Coins { get; }
        public int Materials { get; }
    }

    public sealed class BattleItemRuntime
    {
        public BattleItemRuntime(BattleItemConfig config, int usesRemaining)
        {
            Config = config;
            UsesRemaining = Mathf.Max(0, usesRemaining);
        }

        public BattleItemConfig Config { get; }
        public BattleItemType ItemType => Config.itemType;
        public string DisplayName => Config.displayName;
        public int UsesRemaining { get; private set; }
        public bool HasUses => UsesRemaining > 0;

        public void Consume()
        {
            UsesRemaining = Mathf.Max(0, UsesRemaining - 1);
        }

        public void Reset()
        {
            UsesRemaining = Mathf.Max(0, Config.usesPerBattle);
        }

        public void SetUsesRemaining(int value)
        {
            UsesRemaining = Mathf.Max(0, value);
        }
    }

    [Serializable]
    public sealed class PrototypePlayerProgress
    {
        public int coins = 120;
        public int materials = 4;
        public int currentStage = 1;
        public int bestStage = 1;
        public int stageAttempts;
        public int attackLevel = 1;
        public int healthLevel = 1;
        public int healPillCount = 1;
        public int powerArrowCount = 1;
        public int guardCharmCount = 1;

        public int GetItemCount(BattleItemType itemType)
        {
            return itemType switch
            {
                BattleItemType.HealPill => healPillCount,
                BattleItemType.PowerArrow => powerArrowCount,
                BattleItemType.GuardCharm => guardCharmCount,
                _ => 0,
            };
        }

        public void SetItemCount(BattleItemType itemType, int count)
        {
            int safeCount = Mathf.Max(0, count);
            switch (itemType)
            {
                case BattleItemType.HealPill:
                    healPillCount = safeCount;
                    break;
                case BattleItemType.PowerArrow:
                    powerArrowCount = safeCount;
                    break;
                case BattleItemType.GuardCharm:
                    guardCharmCount = safeCount;
                    break;
            }
        }

        public bool ConsumeItem(BattleItemType itemType)
        {
            int count = GetItemCount(itemType);
            if (count <= 0) return false;

            SetItemCount(itemType, count - 1);
            return true;
        }

        public void AddAdItemBundle()
        {
            healPillCount++;
            powerArrowCount++;
            guardCharmCount++;
        }

        public void AddReward(BattleRewardResult reward)
        {
            coins += Mathf.Max(0, reward.Coins);
            materials += Mathf.Max(0, reward.Materials);
        }

        public void RecordStageAttempt()
        {
            stageAttempts = Mathf.Max(0, stageAttempts) + 1;
            currentStage = Mathf.Max(1, currentStage);
            bestStage = Mathf.Max(bestStage, currentStage);
        }

        public void AdvanceStage()
        {
            currentStage = Mathf.Max(1, currentStage) + 1;
            bestStage = Mathf.Max(bestStage, currentStage);
        }

        public int GetUpgradeLevel(PrototypeUpgradeType upgradeType)
        {
            return upgradeType switch
            {
                PrototypeUpgradeType.Attack => attackLevel,
                PrototypeUpgradeType.Health => healthLevel,
                _ => 1,
            };
        }

        public void IncreaseUpgradeLevel(PrototypeUpgradeType upgradeType)
        {
            switch (upgradeType)
            {
                case PrototypeUpgradeType.Attack:
                    attackLevel++;
                    break;
                case PrototypeUpgradeType.Health:
                    healthLevel++;
                    break;
            }
        }

        public PrototypePlayerProgress Clone()
        {
            return new PrototypePlayerProgress
            {
                coins = coins,
                materials = materials,
                currentStage = currentStage,
                bestStage = bestStage,
                stageAttempts = stageAttempts,
                attackLevel = attackLevel,
                healthLevel = healthLevel,
                healPillCount = healPillCount,
                powerArrowCount = powerArrowCount,
                guardCharmCount = guardCharmCount,
            };
        }
    }

    [Serializable]
    public sealed class UpgradeCostConfig
    {
        public int baseCoins = 60;
        public int coinsPerLevel = 35;
        public int baseMaterials = 1;
        public int materialsPerLevel = 1;

        public int GetCoinCost(int currentLevel)
        {
            return baseCoins + Mathf.Max(0, currentLevel - 1) * coinsPerLevel;
        }

        public int GetMaterialCost(int currentLevel)
        {
            return baseMaterials + Mathf.Max(0, currentLevel - 1) * materialsPerLevel;
        }
    }

    public sealed class BattlePrototypeConfig : ScriptableObject
    {
        public CombatantBattleConfig player = new CombatantBattleConfig
        {
            combatantId = "player",
            maxHealth = 100,
            projectileSpeedMultiplier = 1f,
            spawnPosition = new Vector3(-8.2f, -2f, 0f),
        };

        public CombatantBattleConfig enemy = new CombatantBattleConfig
        {
            combatantId = "enemy",
            maxHealth = 100,
            projectileSpeedMultiplier = 0.96f,
            spawnPosition = new Vector3(8.2f, -2f, 0f),
        };

        public ProjectileBattleConfig projectile = new ProjectileBattleConfig();
        public AiBattleConfig ai = new AiBattleConfig();
        public HelperBattleConfig helper = new HelperBattleConfig();
        public SkillBattleConfig skill = new SkillBattleConfig();
        public BattleRewardConfig rewards = new BattleRewardConfig();
        public StageProgressionConfig stageProgression = new StageProgressionConfig();
        public BattleTerrainProfileConfig terrainProfile = new BattleTerrainProfileConfig();
        public ProgressServiceConfig progressService = new ProgressServiceConfig();
        public RewardedAdServiceConfig rewardedAd = new RewardedAdServiceConfig();
        public PrototypePlayerProgress startingProgress = new PrototypePlayerProgress();
        public UpgradeCostConfig attackUpgradeCost = new UpgradeCostConfig();
        public UpgradeCostConfig healthUpgradeCost = new UpgradeCostConfig { baseCoins = 55, coinsPerLevel = 32 };
        public int healthPerLevel = 18;

        public BattleItemConfig[] items =
        {
            new BattleItemConfig
            {
                itemType = BattleItemType.HealPill,
                displayName = "回血丹",
                usesPerBattle = 1,
                healAmount = 30,
            },
            new BattleItemConfig
            {
                itemType = BattleItemType.PowerArrow,
                displayName = "强力箭",
                usesPerBattle = 1,
                damageMultiplier = 1.6f,
            },
            new BattleItemConfig
            {
                itemType = BattleItemType.GuardCharm,
                displayName = "护身符",
                usesPerBattle = 1,
                shieldValue = 35,
            },
        };

        public static BattlePrototypeConfig CreateDefault()
        {
            BattlePrototypeConfig config = CreateInstance<BattlePrototypeConfig>();
            config.hideFlags = HideFlags.HideAndDontSave;
            return config;
        }

        public BattleRewardResult CreateReward(bool playerWon)
        {
            return playerWon
                ? new BattleRewardResult(rewards.winCoins, rewards.winMaterials)
                : new BattleRewardResult(rewards.loseCoins, rewards.loseMaterials);
        }

        public BattleRewardResult CreateReward(bool playerWon, int stageNumber)
        {
            if (!playerWon)
            {
                int loseStageBonus = Mathf.Max(0, stageNumber - 1) / 4;
                return new BattleRewardResult(
                    rewards.loseCoins + loseStageBonus * 2,
                    rewards.loseMaterials);
            }

            ResolvedStage stage = ResolveStage(stageNumber);
            StageProgressionConfig progression = stageProgression ?? new StageProgressionConfig();
            int safeStage = Mathf.Max(1, stageNumber);
            int coinBonus = Mathf.Max(0, safeStage - 1) * Mathf.Max(0, progression.winCoinPerStage);
            int materialBonus = progression.winMaterialEveryStages <= 0
                ? 0
                : Mathf.Max(0, safeStage - 1) / progression.winMaterialEveryStages;

            if (stage.IsBoss)
            {
                coinBonus += Mathf.Max(0, progression.bossBonusCoins);
                materialBonus += Mathf.Max(0, progression.bossBonusMaterials);
            }

            return new BattleRewardResult(
                rewards.winCoins + coinBonus,
                rewards.winMaterials + materialBonus);
        }

        public ResolvedStage ResolveStage(int stageNumber)
        {
            StageProgressionConfig progression = stageProgression ?? new StageProgressionConfig();
            int safeStage = Mathf.Max(1, stageNumber);
            StageEnemyConfig enemyConfig = GetEnemyConfigForStage(safeStage);
            float stageIndex = Mathf.Max(0, safeStage - 1);
            float healthMultiplier = 1f + stageIndex * Mathf.Max(0f, progression.healthGrowthPerStage);
            float damageMultiplier = 1f + stageIndex * Mathf.Max(0f, progression.damageGrowthPerStage);
            float speedMultiplier = 1f + stageIndex * Mathf.Max(0f, progression.projectileSpeedGrowthPerStage);

            if (enemyConfig != null)
            {
                healthMultiplier *= Mathf.Max(0.1f, enemyConfig.healthMultiplier);
                damageMultiplier *= Mathf.Max(0.1f, enemyConfig.damageMultiplier);
                speedMultiplier *= Mathf.Max(0.1f, enemyConfig.projectileSpeedMultiplier);
            }

            float baseHitChance = ai == null ? 0.58f : ai.hitChance;
            float hitBonus = enemyConfig == null ? 0f : enemyConfig.aiHitChanceBonus;
            float maxHitChance = progression.maxAiHitChance <= 0f ? 0.82f : progression.maxAiHitChance;
            float hitChance = Mathf.Clamp(
                baseHitChance + stageIndex * Mathf.Max(0f, progression.aiHitGrowthPerStage) + hitBonus,
                0.05f,
                Mathf.Clamp(maxHitChance, 0.05f, 0.95f));

            int enemyHealth = Mathf.RoundToInt(Mathf.Max(1, enemy.maxHealth) * healthMultiplier);
            int shield = enemyConfig == null ? 0 : Mathf.Max(0, enemyConfig.shieldValue);
            StageWindConfig windConfig = GetWindConfigForStage(safeStage);
            Vector2 windAcceleration = windConfig == null ? Vector2.zero : windConfig.acceleration;
            StageTerrainConfig terrainConfig = GetTerrainConfigForStage(safeStage);
            StageBonusZoneConfig bonusZoneConfig = GetBonusZoneForStage(safeStage);

            return new ResolvedStage(
                safeStage,
                enemyConfig,
                enemyHealth,
                damageMultiplier,
                speedMultiplier,
                hitChance,
                shield,
                windConfig,
                windAcceleration,
                terrainConfig,
                bonusZoneConfig);
        }

        private StageEnemyConfig GetEnemyConfigForStage(int stageNumber)
        {
            StageProgressionConfig progression = stageProgression ?? new StageProgressionConfig();
            if (progression.enemies == null || progression.enemies.Length == 0)
            {
                return new StageEnemyConfig();
            }

            StageEnemyConfig picked = null;
            int pickedStage = int.MinValue;

            for (int i = 0; i < progression.enemies.Length; i++)
            {
                StageEnemyConfig candidate = progression.enemies[i];
                if (candidate == null) continue;

                int candidateStage = Mathf.Max(1, candidate.firstStage);
                if (candidateStage > stageNumber || candidateStage < pickedStage) continue;

                picked = candidate;
                pickedStage = candidateStage;
            }

            return picked ?? progression.enemies[0];
        }

        private StageWindConfig GetWindConfigForStage(int stageNumber)
        {
            StageProgressionConfig progression = stageProgression ?? new StageProgressionConfig();
            if (progression.windRules == null || progression.windRules.Length == 0)
            {
                return new StageWindConfig();
            }

            StageWindConfig picked = null;
            int pickedStage = int.MinValue;

            for (int i = 0; i < progression.windRules.Length; i++)
            {
                StageWindConfig candidate = progression.windRules[i];
                if (candidate == null) continue;

                int candidateStage = Mathf.Max(1, candidate.firstStage);
                if (candidateStage > stageNumber || candidateStage < pickedStage) continue;

                picked = candidate;
                pickedStage = candidateStage;
            }

            return picked ?? progression.windRules[0];
        }

        private StageTerrainConfig GetTerrainConfigForStage(int stageNumber)
        {
            StageProgressionConfig progression = stageProgression ?? new StageProgressionConfig();
            if (progression.terrainRules == null || progression.terrainRules.Length == 0)
            {
                return new StageTerrainConfig();
            }

            StageTerrainConfig picked = null;
            int pickedStage = int.MinValue;

            for (int i = 0; i < progression.terrainRules.Length; i++)
            {
                StageTerrainConfig candidate = progression.terrainRules[i];
                if (candidate == null) continue;

                int candidateStage = Mathf.Max(1, candidate.firstStage);
                if (candidateStage > stageNumber || candidateStage < pickedStage) continue;

                picked = candidate;
                pickedStage = candidateStage;
            }

            return picked ?? progression.terrainRules[0];
        }

        private StageBonusZoneConfig GetBonusZoneForStage(int stageNumber)
        {
            StageProgressionConfig progression = stageProgression ?? new StageProgressionConfig();
            if (progression.bonusZoneRules == null || progression.bonusZoneRules.Length == 0)
            {
                return null;
            }

            StageBonusZoneConfig picked = null;
            int pickedStage = int.MinValue;

            for (int i = 0; i < progression.bonusZoneRules.Length; i++)
            {
                StageBonusZoneConfig candidate = progression.bonusZoneRules[i];
                if (candidate == null) continue;

                int candidateStage = Mathf.Max(1, candidate.firstStage);
                if (candidateStage > stageNumber || candidateStage < pickedStage) continue;

                picked = candidate;
                pickedStage = candidateStage;
            }

            return picked;
        }

        public UpgradeCostConfig GetUpgradeCostConfig(PrototypeUpgradeType upgradeType)
        {
            return upgradeType switch
            {
                PrototypeUpgradeType.Attack => attackUpgradeCost,
                PrototypeUpgradeType.Health => healthUpgradeCost,
                _ => attackUpgradeCost,
            };
        }
    }
}
