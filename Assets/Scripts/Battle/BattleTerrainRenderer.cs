using System.Collections.Generic;
using UnityEngine;

namespace BurstDuel.Battle
{
    public sealed class BattleTerrainRenderer : MonoBehaviour
    {
        [Header("Art Assets (optional, falls back to procedural)")]
        [SerializeField] private Sprite squareSpriteAsset;
        [SerializeField] private Sprite circleSpriteAsset;

        private Sprite squareSprite;
        private Sprite circleSprite;
        private readonly List<GameObject> themeDecorations = new List<GameObject>();
        private Transform sceneRoot;
        private StageTerrainConfig currentTerrain;
        private GameObject proceduralTerrainObject;
        private MeshFilter terrainMeshFilter;
        private MeshRenderer terrainMeshRenderer;
        private LineRenderer terrainEdgeRenderer;
        private EdgeCollider2D terrainSurfaceCollider;
        private BattleTerrainSurface terrainSurface;
        private Mesh terrainMesh;

        public void Bind(Transform root)
        {
            sceneRoot = root;
        }

        public void ConfigureAssets(Sprite square, Sprite circle)
        {
            squareSpriteAsset = square;
            circleSpriteAsset = circle;
        }

        public void Apply(StageTerrainConfig terrain)
        {
            if (sceneRoot == null || terrain == null) return;

            currentTerrain = terrain;
            TerrainVisualPart[] parts = sceneRoot.GetComponentsInChildren<TerrainVisualPart>(true);
            if (parts.Length > 0)
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    SpriteRenderer renderer = parts[i].GetComponent<SpriteRenderer>();
                    if (renderer == null) continue;

                    switch (parts[i].Kind)
                    {
                        case TerrainPartKind.Sky:
                            renderer.color = terrain.skyColor;
                            break;
                        case TerrainPartKind.MountainFar:
                            renderer.color = terrain.farMountainColor;
                            break;
                        case TerrainPartKind.MountainNear:
                            renderer.color = terrain.nearMountainColor;
                            break;
                        case TerrainPartKind.Mist:
                            renderer.color = terrain.mistColor;
                            break;
                        case TerrainPartKind.Platform:
                            renderer.color = terrain.platformColor;
                            break;
                        case TerrainPartKind.Ground:
                            renderer.color = terrain.groundColor;
                            break;
                        case TerrainPartKind.Accent:
                            renderer.color = terrain.accentColor;
                            break;
                    }
                }
            }
            else
            {
                // Legacy fallback for environments without markers: name-based matching.
                SpriteRenderer[] renderers = sceneRoot.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    SpriteRenderer renderer = renderers[i];
                    string lowerName = renderer.gameObject.name.ToLowerInvariant();

                    if (lowerName == "sky")
                    {
                        renderer.color = terrain.skyColor;
                    }
                    else if (lowerName.Contains("back mountain far"))
                    {
                        renderer.color = terrain.farMountainColor;
                    }
                    else if (lowerName.Contains("back mountain"))
                    {
                        renderer.color = terrain.nearMountainColor;
                    }
                    else if (lowerName.Contains("front mist"))
                    {
                        renderer.color = terrain.mistColor;
                    }
                    else if (lowerName.Contains("platform"))
                    {
                        renderer.color = terrain.platformColor;
                    }
                    else if (lowerName == "prototype ground")
                    {
                        renderer.color = terrain.groundColor;
                    }
                    else if (lowerName.Contains("moon") || lowerName.Contains("lantern"))
                    {
                        renderer.color = terrain.accentColor;
                    }
                }
            }

            ApplyTerrainColors();
            RebuildThemeDecorations(terrain);
        }

        public void ApplyProfile(BattleTerrainProfile profile, Combatant player, Combatant enemy)
        {
            if (sceneRoot == null || profile == null) return;

            SetLegacyGroundVisible(false);
            EnsureProceduralTerrain();
            BuildProceduralTerrain(profile);

            if (player != null)
            {
                player.SetTerrainProfile(profile);
                Vector3 position = player.transform.position;
                position.y = profile.SampleCharacterY(position.x);
                player.PlaceAt(position);
            }

            if (enemy != null)
            {
                enemy.SetTerrainProfile(profile);
                Vector3 position = enemy.transform.position;
                position.y = profile.SampleCharacterY(position.x);
                enemy.PlaceAt(position);
            }
        }

        private void EnsureProceduralTerrain()
        {
            if (proceduralTerrainObject != null) return;

            proceduralTerrainObject = new GameObject("Procedural Continuous Terrain");
            proceduralTerrainObject.transform.SetParent(sceneRoot);
            proceduralTerrainObject.transform.localPosition = Vector3.zero;
            proceduralTerrainObject.transform.localRotation = Quaternion.identity;
            proceduralTerrainObject.transform.localScale = Vector3.one;

            terrainMeshFilter = proceduralTerrainObject.AddComponent<MeshFilter>();
            terrainMeshRenderer = proceduralTerrainObject.AddComponent<MeshRenderer>();
            terrainEdgeRenderer = proceduralTerrainObject.AddComponent<LineRenderer>();
            terrainSurfaceCollider = proceduralTerrainObject.AddComponent<EdgeCollider2D>();
            terrainSurface = proceduralTerrainObject.AddComponent<BattleTerrainSurface>();
            terrainEdgeRenderer.useWorldSpace = false;
            terrainEdgeRenderer.loop = false;
            terrainEdgeRenderer.widthMultiplier = 0.1f;
            terrainEdgeRenderer.numCapVertices = 4;
            terrainEdgeRenderer.sortingOrder = 3;
            terrainSurfaceCollider.isTrigger = false;

            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                Material terrainMaterial = new Material(spriteShader)
                {
                    name = "Procedural Terrain Material",
                };
                terrainMeshRenderer.sharedMaterial = terrainMaterial;

                Material edgeMaterial = new Material(spriteShader)
                {
                    name = "Procedural Terrain Edge Material",
                };
                terrainEdgeRenderer.sharedMaterial = edgeMaterial;
            }

            terrainMesh = new Mesh
            {
                name = "Procedural Continuous Terrain Mesh",
            };
            terrainMesh.MarkDynamic();
            terrainMeshFilter.sharedMesh = terrainMesh;
        }

        private void BuildProceduralTerrain(BattleTerrainProfile profile)
        {
            if (terrainMesh == null || terrainMeshFilter == null || terrainEdgeRenderer == null) return;

            int sampleCount = Mathf.Max(2, profile.SampleCount);
            Vector3[] vertices = new Vector3[sampleCount * 2];
            Vector3[] edgePoints = new Vector3[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                Vector2 top = profile.GetSamplePoint(i);
                vertices[i] = ToTerrainLocalPoint(top);
                vertices[sampleCount + i] = ToTerrainLocalPoint(new Vector2(top.x, profile.BottomY));
                edgePoints[i] = vertices[i];
            }

            int[] triangles = new int[(sampleCount - 1) * 6];
            int triangleIndex = 0;
            for (int i = 0; i < sampleCount - 1; i++)
            {
                int next = i + 1;
                triangles[triangleIndex++] = i;
                triangles[triangleIndex++] = next;
                triangles[triangleIndex++] = sampleCount + next;
                triangles[triangleIndex++] = i;
                triangles[triangleIndex++] = sampleCount + next;
                triangles[triangleIndex++] = sampleCount + i;
            }

            terrainMesh.Clear();
            terrainMesh.vertices = vertices;
            terrainMesh.triangles = triangles;
            terrainMesh.RecalculateBounds();
            terrainMeshFilter.sharedMesh = terrainMesh;

            terrainEdgeRenderer.positionCount = sampleCount;
            terrainEdgeRenderer.SetPositions(edgePoints);

            Vector2[] surfacePoints = BattleTerrainCollisionGeometry.BuildSurfacePoints(profile);
            for (int i = 0; i < surfacePoints.Length; i++)
            {
                surfacePoints[i] = ToTerrainLocalPoint(surfacePoints[i]);
            }

            terrainSurfaceCollider.points = surfacePoints;
            terrainSurface.Configure(profile);
            ApplyTerrainColors();
        }

        private Vector2 ToTerrainLocalPoint(Vector2 worldPoint)
        {
            Vector3 localPoint = proceduralTerrainObject.transform.InverseTransformPoint(
                new Vector3(worldPoint.x, worldPoint.y, sceneRoot.position.z));
            return new Vector2(localPoint.x, localPoint.y);
        }

        private void ApplyTerrainColors()
        {
            if (currentTerrain == null) return;

            if (terrainMeshRenderer != null && terrainMeshRenderer.sharedMaterial != null)
            {
                terrainMeshRenderer.sharedMaterial.color = currentTerrain.groundColor;
            }

            if (terrainEdgeRenderer != null && terrainEdgeRenderer.sharedMaterial != null)
            {
                terrainEdgeRenderer.sharedMaterial.color = currentTerrain.platformColor;
                terrainEdgeRenderer.startColor = currentTerrain.platformColor;
                terrainEdgeRenderer.endColor = currentTerrain.platformColor;
            }
        }

        private void SetLegacyGroundVisible(bool visible)
        {
            SetChildVisible("Left Platform", visible);
            SetChildVisible("Right Platform", visible);
            SetChildVisible("Prototype Ground", visible);
        }

        private void SetChildVisible(string childName, bool visible)
        {
            Transform child = sceneRoot == null ? null : sceneRoot.Find(childName);
            if (child != null)
            {
                child.gameObject.SetActive(visible);
            }
        }

        private void RebuildThemeDecorations(StageTerrainConfig terrain)
        {
            ClearThemeDecorations();

            if (sceneRoot == null || terrain == null) return;

            switch (terrain.terrainId)
            {
                case "bamboo_sea":
                    BuildBambooSea(terrain);
                    break;
                case "ancient_city":
                    BuildAncientCity(terrain);
                    break;
                case "flame_valley":
                    BuildFlameValley(terrain);
                    break;
                case "frost_river":
                    BuildFrostRiver(terrain);
                    break;
                case "demon_ridge":
                    BuildDemonRidge(terrain);
                    break;
                default:
                    BuildMountainNight(terrain);
                    break;
            }
        }

        private void BuildMountainNight(StageTerrainConfig terrain)
        {
            Color starColor = new Color(1f, 0.9f, 0.5f, 0.78f);
            float[] positions = { -13.5f, -6.5f, -1.2f, 4.2f, 12.2f };
            for (int i = 0; i < positions.Length; i++)
            {
                CreateDecoration(
                    $"Night Star {i}",
                    GetCircleSprite(),
                    new Vector2(0.08f + i % 2 * 0.04f, 0.08f + i % 2 * 0.04f),
                    new Vector3(positions[i], 2.6f - i % 2 * 0.55f, 0f),
                    starColor,
                    -4);
            }
        }

        private void BuildBambooSea(StageTerrainConfig terrain)
        {
            Color stalkColor = Color.Lerp(terrain.nearMountainColor, new Color(0.08f, 0.2f, 0.12f), 0.35f);
            Color leafColor = Color.Lerp(terrain.accentColor, new Color(0.24f, 0.72f, 0.3f), 0.55f);
            float[] positions = { -14f, -11f, -7.7f, -4.2f, 0.2f, 4.1f, 7.4f, 11f, 14f };

            for (int i = 0; i < positions.Length; i++)
            {
                float height = 3.2f + (i % 3) * 0.45f;
                float x = positions[i];
                CreateDecoration(
                    $"Bamboo Stalk {i}",
                    GetSquareSprite(),
                    new Vector2(0.16f, height),
                    new Vector3(x, -0.38f + height * 0.5f, 0f),
                    stalkColor,
                    -4);

                CreateDecoration(
                    $"Bamboo Leaf Left {i}",
                    GetSquareSprite(),
                    new Vector2(0.62f, 0.1f),
                    new Vector3(x - 0.18f, height * 0.28f + 0.12f, -0.02f),
                    leafColor,
                    -3,
                    -20f);

                CreateDecoration(
                    $"Bamboo Leaf Right {i}",
                    GetSquareSprite(),
                    new Vector2(0.62f, 0.1f),
                    new Vector3(x + 0.18f, height * 0.56f + 0.12f, -0.02f),
                    leafColor,
                    -3,
                    20f);
            }
        }

        private void BuildAncientCity(StageTerrainConfig terrain)
        {
            Color cityColor = Color.Lerp(terrain.nearMountainColor, new Color(0.16f, 0.08f, 0.12f), 0.45f);
            Color windowColor = Color.Lerp(terrain.accentColor, Color.white, 0.15f);
            float[] positions = { -12f, -7f, -2f, 3f, 8f, 13f };
            float[] heights = { 1.8f, 2.35f, 1.55f, 2.7f, 2.05f, 1.7f };

            for (int i = 0; i < positions.Length; i++)
            {
                float height = heights[i];
                float x = positions[i];
                CreateDecoration(
                    $"Ancient City Tower {i}",
                    GetSquareSprite(),
                    new Vector2(1.25f, height),
                    new Vector3(x, -1.35f + height * 0.5f, 0f),
                    cityColor,
                    -4);
                CreateDecoration(
                    $"Ancient City Roof {i}",
                    GetSquareSprite(),
                    new Vector2(1.55f, 0.12f),
                    new Vector3(x, -1.35f + height + 0.06f, -0.02f),
                    terrain.platformColor,
                    -3);
                CreateDecoration(
                    $"Ancient City Window {i}",
                    GetSquareSprite(),
                    new Vector2(0.14f, 0.25f),
                    new Vector3(x, -1.35f + height * 0.62f, -0.04f),
                    windowColor,
                    -2);
            }
        }

        private void BuildFlameValley(StageTerrainConfig terrain)
        {
            Color emberColor = new Color(1f, 0.27f, 0.08f, 0.46f);
            Color glowColor = Color.Lerp(terrain.accentColor, new Color(1f, 0.92f, 0.35f), 0.35f);
            for (int i = 0; i < 7; i++)
            {
                float x = -13.5f + i * 4.5f;
                float height = 0.8f + (i % 3) * 0.42f;
                CreateDecoration(
                    $"Flame Valley Ridge {i}",
                    GetSquareSprite(),
                    new Vector2(1.5f, height),
                    new Vector3(x, -1.68f + height * 0.5f, 0f),
                    terrain.nearMountainColor,
                    -4,
                    (i % 2 == 0 ? -1f : 1f) * 8f);
                CreateDecoration(
                    $"Flame Valley Ember {i}",
                    GetCircleSprite(),
                    new Vector2(0.18f + (i % 2) * 0.08f, 0.18f + (i % 2) * 0.08f),
                    new Vector3(x + 0.28f, -0.8f + height, -0.04f),
                    i % 2 == 0 ? emberColor : glowColor,
                    -2);
            }
        }

        private void BuildFrostRiver(StageTerrainConfig terrain)
        {
            Color riverColor = new Color(0.5f, 0.82f, 0.95f, 0.4f);
            CreateDecoration(
                "Frost River Surface",
                GetSquareSprite(),
                new Vector2(64f, 0.5f),
                new Vector3(0f, -1.86f, 0f),
                riverColor,
                -3);

            for (int i = 0; i < 8; i++)
            {
                float x = -14f + i * 4f;
                float height = 0.48f + (i % 3) * 0.18f;
                CreateDecoration(
                    $"Frost Ice {i}",
                    GetSquareSprite(),
                    new Vector2(0.5f, height),
                    new Vector3(x, -1.48f + height * 0.5f, -0.04f),
                    Color.Lerp(terrain.accentColor, Color.white, 0.35f),
                    -2,
                    (i % 2 == 0 ? -1f : 1f) * 12f);
            }
        }

        private void BuildDemonRidge(StageTerrainConfig terrain)
        {
            Color mistColor = new Color(0.68f, 0.32f, 0.92f, 0.2f);
            Color wispColor = Color.Lerp(terrain.accentColor, new Color(0.96f, 0.5f, 1f), 0.35f);
            for (int i = 0; i < 8; i++)
            {
                float x = -14f + i * 4f;
                float y = -0.8f + (i % 3) * 0.65f;
                CreateDecoration(
                    $"Demon Mist {i}",
                    GetCircleSprite(),
                    new Vector2(1.7f, 0.55f + (i % 2) * 0.22f),
                    new Vector3(x, y, 0f),
                    mistColor,
                    -3);
                CreateDecoration(
                    $"Demon Wisp {i}",
                    GetSquareSprite(),
                    new Vector2(0.09f, 1.25f),
                    new Vector3(x + 0.35f, y + 0.5f, -0.04f),
                    wispColor,
                    -2,
                    (i % 2 == 0 ? -1f : 1f) * 22f);
            }
        }

        private SpriteRenderer CreateDecoration(
            string name,
            Sprite sprite,
            Vector2 size,
            Vector3 localPosition,
            Color color,
            int sortingOrder,
            float rotation = 0f)
        {
            GameObject decoration = new GameObject(name);
            decoration.transform.SetParent(sceneRoot);
            decoration.transform.localPosition = localPosition;
            decoration.transform.localScale = new Vector3(size.x, size.y, 1f);
            decoration.transform.localRotation = Quaternion.Euler(0f, 0f, rotation);

            SpriteRenderer renderer = decoration.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            themeDecorations.Add(decoration);
            return renderer;
        }

        private void ClearThemeDecorations()
        {
            for (int i = 0; i < themeDecorations.Count; i++)
            {
                GameObject decoration = themeDecorations[i];
                if (decoration == null) continue;

                if (Application.isPlaying)
                {
                    Destroy(decoration);
                }
                else
                {
                    DestroyImmediate(decoration);
                }
            }

            themeDecorations.Clear();
        }

        private Sprite GetSquareSprite()
        {
            if (squareSpriteAsset != null) return squareSpriteAsset;
            if (squareSprite != null) return squareSprite;

            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            squareSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                1f);
            return squareSprite;
        }

        private Sprite GetCircleSprite()
        {
            if (circleSpriteAsset != null) return circleSpriteAsset;
            if (circleSprite != null) return circleSprite;

            const int textureSize = 32;
            Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(textureSize * 0.5f, textureSize * 0.5f);
            float radius = textureSize * 0.5f;

            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float distance = Vector2.Distance(
                        new Vector2(x + 0.5f, y + 0.5f),
                        center);
                    float alpha = distance <= radius ? 1f : 0f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            circleSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, textureSize, textureSize),
                new Vector2(0.5f, 0.5f),
                textureSize);
            return circleSprite;
        }
    }
}
