using System.Collections.Generic;
using UnityEngine;

namespace BurstDuel.Battle
{
    public sealed class BattleBonusZoneRenderer : MonoBehaviour
    {
        [Header("Art Assets (optional, falls back to procedural)")]
        [SerializeField] private Sprite frameSprite;

        private Sprite rectangleFrameSprite;
        private readonly List<GameObject> activeZones = new List<GameObject>();
        private Transform sceneRoot;

        public void Bind(Transform root)
        {
            sceneRoot = root;
        }

        public void ConfigureAssets(Sprite frameSpriteAsset)
        {
            frameSprite = frameSpriteAsset;
        }

        public void Apply(StageBonusZoneConfig zoneConfig, Transform player, Transform enemy)
        {
            Clear();
            if (sceneRoot == null || zoneConfig == null || player == null || enemy == null) return;

            float horizontalPosition = zoneConfig.randomizePlacement
                ? Random.Range(
                    Mathf.Clamp01(zoneConfig.horizontalPositionRange.x),
                    Mathf.Clamp01(zoneConfig.horizontalPositionRange.y))
                : Mathf.Clamp01((zoneConfig.horizontalPositionRange.x + zoneConfig.horizontalPositionRange.y) * 0.5f);
            float verticalPosition = zoneConfig.randomizePlacement
                ? Random.Range(
                    zoneConfig.verticalPositionRange.x,
                    zoneConfig.verticalPositionRange.y)
                : (zoneConfig.verticalPositionRange.x + zoneConfig.verticalPositionRange.y) * 0.5f;

            StageBonusZoneMovementMode movementMode = zoneConfig.movementMode;
            if (movementMode == StageBonusZoneMovementMode.Random)
            {
                movementMode = Random.value < 0.5f
                    ? StageBonusZoneMovementMode.Fixed
                    : StageBonusZoneMovementMode.Horizontal;
            }

            Vector3 position = Vector3.Lerp(player.position, enemy.position, horizontalPosition);
            position.y = verticalPosition;
            position.z = -0.15f;

            GameObject zoneObject = new GameObject($"Bonus Zone {zoneConfig.displayName}");
            zoneObject.transform.SetParent(sceneRoot);
            zoneObject.transform.position = position;

            BoxCollider2D trigger = zoneObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(
                Mathf.Max(0.25f, zoneConfig.size.x),
                Mathf.Max(0.25f, zoneConfig.size.y));

            BattleBonusZone zone = zoneObject.AddComponent<BattleBonusZone>();
            float safeMovementDistance = GetSafeMovementDistance(zoneConfig, position, player, enemy, movementMode);
            zone.Configure(
                zoneConfig.displayName,
                zoneConfig.spreadCount,
                movementMode,
                position,
                safeMovementDistance,
                zoneConfig.movementSpeed,
                Random.Range(0f, Mathf.PI * 2f));

            GameObject visualObject = new GameObject("Bonus Zone Rectangle");
            visualObject.transform.SetParent(zoneObject.transform);
            visualObject.transform.localScale = new Vector3(
                Mathf.Max(0.25f, zoneConfig.size.x),
                Mathf.Max(0.25f, zoneConfig.size.y),
                1f);

            SpriteRenderer renderer = visualObject.AddComponent<SpriteRenderer>();
            renderer.sprite = GetRectangleFrameSprite();
            renderer.color = zoneConfig.zoneColor;
            renderer.sortingOrder = 7;

            GameObject labelObject = new GameObject("Bonus Zone Multiplier");
            labelObject.transform.SetParent(zoneObject.transform);
            labelObject.transform.localPosition = new Vector3(0f, 0f, -0.05f);

            TextMesh label = labelObject.AddComponent<TextMesh>();
            label.text = $"x{Mathf.Max(2, zoneConfig.spreadCount)}";
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.characterSize = 0.28f;
            label.fontSize = 42;
            label.fontStyle = FontStyle.Bold;
            label.color = Color.white;
            label.GetComponent<Renderer>().sortingOrder = 9;

            activeZones.Add(zoneObject);
        }

        private static float GetSafeMovementDistance(
            StageBonusZoneConfig zoneConfig,
            Vector3 position,
            Transform player,
            Transform enemy,
            StageBonusZoneMovementMode movementMode)
        {
            if (movementMode != StageBonusZoneMovementMode.Horizontal) return 0f;

            float left = Mathf.Min(player.position.x, enemy.position.x)
                + Mathf.Max(0.75f, zoneConfig.size.x);
            float right = Mathf.Max(player.position.x, enemy.position.x)
                - Mathf.Max(0.75f, zoneConfig.size.x);
            float safeDistance = Mathf.Min(position.x - left, right - position.x);
            return Mathf.Clamp(
                Mathf.Min(zoneConfig.movementDistance, safeDistance),
                0f,
                Mathf.Max(0f, zoneConfig.movementDistance));
        }

        private void Clear()
        {
            for (int i = 0; i < activeZones.Count; i++)
            {
                if (activeZones[i] != null)
                {
                    Destroy(activeZones[i]);
                }
            }

            activeZones.Clear();
        }

        private Sprite GetRectangleFrameSprite()
        {
            if (frameSprite != null) return frameSprite;
            if (rectangleFrameSprite != null) return rectangleFrameSprite;

            const int textureSize = 64;
            Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
            texture.name = "Battle Bonus Zone Rectangle Frame";
            texture.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    int distanceToEdge = Mathf.Min(
                        Mathf.Min(x, textureSize - 1 - x),
                        Mathf.Min(y, textureSize - 1 - y));
                    float alpha = distanceToEdge <= 4 ? 1f : 0.035f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            rectangleFrameSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, textureSize, textureSize),
                new Vector2(0.5f, 0.5f),
                textureSize);
            return rectangleFrameSprite;
        }
    }
}
