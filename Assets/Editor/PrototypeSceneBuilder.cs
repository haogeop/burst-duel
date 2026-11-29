using System.Collections.Generic;
using System.IO;
using System.Linq;
using BurstDuel.Battle;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace BurstDuel.EditorTools
{
    /// <summary>
    /// Builds all prototype art assets (textures/materials/prefabs) and the battle scene.
    /// Everything the runtime used to generate procedurally is materialised here as real
    /// assets so it can be previewed and tuned in the Editor.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/BattlePrototype.unity";
        private const string TextureDir = "Assets/Art/Textures";
        private const string MaterialDir = "Assets/Art/Materials";
        private const string FontDir = "Assets/Art/Fonts";
        private const string PrefabDir = "Assets/Prefabs/Battle";
        private const string HudPrefabPath = PrefabDir + "/BattleHud.prefab";
        private const string ChineseFontAssetPath = FontDir + "/ChineseSDF.asset";
        private static readonly Vector2 HudReferenceResolution = new Vector2(1280f, 720f);

        private const string SquareSpritePath = TextureDir + "/square_white.png";
        private const string SoftCircleSpritePath = TextureDir + "/circle_soft.png";
        private const string HardCircleSpritePath = TextureDir + "/circle_hard.png";

        // Li Yunlong cutout part sprites, sliced from the approved concept art
        // (ArtConcept/07, part sheet redraw + Tools/slice_parts.py).
        private const string LiYunlongPartDir = "Assets/Art/Characters/LiYunlong";

        private static string PartPath(string name) => $"{LiYunlongPartDir}/{name}.png";
        private const string PulseRingSpritePath = TextureDir + "/pulse_ring.png";
        private const string BonusFrameSpritePath = TextureDir + "/bonus_frame.png";
        private const string ParticleTexturePath = TextureDir + "/particle_soft.png";

        [MenuItem("Burst Duel/Build Prototype Assets", false, 1)]
        public static void BuildPrototypeAssets()
        {
            ConfigureTextureImporters();
            Sprite square = LoadSprite(SquareSpritePath);
            Sprite softCircle = LoadSprite(SoftCircleSpritePath);
            Sprite hardCircle = LoadSprite(HardCircleSpritePath);
            Sprite pulseRing = LoadSprite(PulseRingSpritePath);
            Sprite bonusFrame = LoadSprite(BonusFrameSpritePath);
            Texture2D particleTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleTexturePath);

            Material lineMaterial = CreateMaterial("line_yellow.mat", "Sprites/Default", null);
            Material trailMaterial = CreateMaterial("trail_yellow.mat", "Sprites/Default", null);
            Material particleMaterial = CreateMaterial("vfx_particle.mat", "Particles/Standard Unlit", particleTexture);

            GameObject projectilePrefab = BuildProjectilePrefab(softCircle, trailMaterial);
            GameObject playerPrefab = BuildCombatantPrefab("Combatant_Player.prefab", square, softCircle, false);
            GameObject enemyPrefab = BuildCombatantPrefab("Combatant_Enemy.prefab", square, softCircle, true);
            GameObject helperPrefab = BuildHelperPrefab(square, softCircle);
            GameObject environmentPrefab = BuildEnvironmentPrefab(square, softCircle);
            GameObject hudPrefab = BuildHudPrefab();

            BuildScene(
                projectilePrefab,
                playerPrefab,
                enemyPrefab,
                helperPrefab,
                environmentPrefab,
                hudPrefab,
                lineMaterial,
                particleMaterial,
                pulseRing,
                bonusFrame,
                square,
                hardCircle);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PrototypeSceneBuilder] Prototype assets + scene rebuilt.");
        }

        /// <summary>
        /// Rebuilds only the runtime prefabs (projectile, combatants, helper,
        /// environment, HUD) without rebuilding the scene. Used when the scene
        /// cannot be recreated (e.g. Play Mode blocks EditorSceneManager.NewScene).
        /// </summary>
        public static void BuildPrefabsOnly()
        {
            ConfigureTextureImporters();
            Sprite square = LoadSprite(SquareSpritePath);
            Sprite softCircle = LoadSprite(SoftCircleSpritePath);
            Sprite hardCircle = LoadSprite(HardCircleSpritePath);

            BuildProjectilePrefab(softCircle, CreateMaterial("trail_yellow.mat", "Sprites/Default", null));
            BuildCombatantPrefab("Combatant_Player.prefab", square, softCircle, false);
            BuildCombatantPrefab("Combatant_Enemy.prefab", square, softCircle, true);
            BuildHelperPrefab(square, softCircle);
            BuildEnvironmentPrefab(square, softCircle);
            BuildHudPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PrototypeSceneBuilder] Prefabs rebuilt (scene untouched).");
        }

        // Kept for backwards compatibility with the old menu entry.
        [MenuItem("Burst Duel/Build Battle Prototype Scene", false, 2)]
        public static void BuildBattlePrototypeScene()
        {
            BuildPrototypeAssets();
        }

        private static void ConfigureTextureImporters()
        {
            SetSpriteImporter(SquareSpritePath, 1f);
            SetSpriteImporter(SoftCircleSpritePath, 64f);
            SetSpriteImporter(HardCircleSpritePath, 32f);
            SetSpriteImporter(PulseRingSpritePath, 64f);
            SetSpriteImporter(BonusFrameSpritePath, 64f);
            SetSpriteImporter(ParticleTexturePath, 32f);
        }

        private static void SetSpriteImporter(string path, float pixelsPerUnit)
        {
            if (!File.Exists(path)) return;

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Material CreateMaterial(string fileName, string shaderName, Texture2D texture)
        {
            Directory.CreateDirectory(MaterialDir);
            string path = MaterialDir + "/" + fileName;

            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            if (texture != null && material.HasProperty("_MainTex"))
            {
                material.SetTexture("_MainTex", texture);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject BuildProjectilePrefab(Sprite ballSprite, Material trailMaterial)
        {
            Directory.CreateDirectory(PrefabDir);
            string path = PrefabDir + "/Projectile.prefab";

            GameObject root = new GameObject("Projectile");
            root.SetActive(false);

            // Cannonball: a round dark iron ball (意大利炮炮弹), not a thin
            // sliver. The round soft-circle sprite reads as a solid shot.
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = ballSprite;
            renderer.color = BurstPalette.LiYunlongCannonball;
            renderer.sortingOrder = 8;
            root.transform.localScale = new Vector3(0.3f, 0.3f, 1f);

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0.46f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.5f;

            TrailRenderer trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.startWidth = 0.28f;
            trail.endWidth = 0.02f;
            trail.material = trailMaterial;
            // Grey-black smoke plume instead of a hot yellow streak.
            trail.startColor = new Color(0.45f, 0.45f, 0.44f, 0.9f);
            trail.endColor = new Color(0.25f, 0.25f, 0.24f, 0f);

            Projectile projectile = root.AddComponent<Projectile>();
            projectile.Configure(20, 8f);

            GameObject saved = SavePrefab(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildCombatantPrefab(
            string fileName,
            Sprite square,
            Sprite circle,
            bool facingLeft)
        {
            Directory.CreateDirectory(PrefabDir);
            string path = PrefabDir + "/" + fileName;
            string rootName = facingLeft ? "Enemy Prototype" : "Player Prototype";

            GameObject root = new GameObject(rootName);
            root.transform.position = facingLeft ? new Vector3(4.5f, 0f, 0f) : new Vector3(-4.5f, 0f, 0f);

            Combatant combatant = root.AddComponent<Combatant>();
            // Combatant 带 [RequireComponent(Rigidbody2D, BoxCollider2D)]，上面一行已自动挂上，直接取
            Rigidbody2D body = root.GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;

            BoxCollider2D physicsCollider = root.GetComponent<BoxCollider2D>();
            physicsCollider.size = new Vector2(0.78f, 0.28f);
            physicsCollider.isTrigger = false;

            float direction = facingLeft ? -1f : 1f;

            // Flat minimalist cartoon palette. The PLAYER is now Li Yunlong
            // (washed-out grey Eighth-Route-Army uniform + red-star cap), the
            // enemy stays cool ink-indigo changshan so the two stay separable.
            bool isPlayer = !facingLeft;
            Color bodyColor = isPlayer ? BurstPalette.LiYunlongUniform : BurstPalette.EnemyBody;
            Color legColor = isPlayer ? BurstPalette.LiYunlongLeggings : BurstPalette.EnemyLegs;
            Color skinColor = BurstPalette.Skin;
            Color hatColor = isPlayer ? BurstPalette.LiYunlongCap : BurstPalette.Hair;
            Color armColor = isPlayer ? BurstPalette.LiYunlongUniformDark : BurstPalette.ChangshanBase;
            Color bowColor = isPlayer ? BurstPalette.LiYunlongCannon : BurstPalette.Weapon;

            Transform launchPoint = CreateChild(root.transform, "Launch Point");
            launchPoint.localPosition = new Vector3(0.25f * direction, 1.55f, 0f);

            // Build the articulated rig. Every limb segment's pivot sits on its
            // proximal joint so rotating a parent swings the whole chain the way a
            // real joint does (standard 2D cutout rig).
            BuildCombatantRigHierarchy(
                root.transform,
                square,
                circle,
                direction,
                bodyColor,
                skinColor,
                hatColor,
                armColor,
                bowColor,
                legColor,
                isPlayer);

            CreateHitZone(root.transform, "Body HitZone", new Vector2(0.85f, 1.05f), new Vector3(0f, 0.66f, 0f), combatant, HitZoneType.Body, 1f);
            if (isPlayer)
            {
                // The cutout head is a big caricature head (~0.9 units tall,
                // neck up to ~2.2), so its hit zone grows and moves up with it.
                CreateHitZone(root.transform, "Head HitZone", new Vector2(1.0f, 1.0f), new Vector3(0f, 1.78f, 0f), combatant, HitZoneType.Head, 1.6f);
            }
            else
            {
                CreateHitZone(root.transform, "Head HitZone", new Vector2(0.62f, 0.62f), new Vector3(0f, 1.45f, 0f), combatant, HitZoneType.Head, 1.6f);
            }
            CreateHitZone(root.transform, "Leg HitZone", new Vector2(0.7f, 0.5f), new Vector3(0f, 0.02f, 0f), combatant, HitZoneType.Leg, 0.8f);

            CombatantRig rig = root.GetComponent<CombatantRig>();
            if (rig == null) rig = root.AddComponent<CombatantRig>();

            combatant.Configure(
                facingLeft ? "enemy" : "player",
                100,
                launchPoint,
                1f);

            combatant.SetRig(rig);

            GameObject saved = SavePrefab(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        /// <summary>
        /// Creates the joint hierarchy used by <see cref="CombatantRig"/>.
        ///
        /// Layout note: each joint GameObject is an empty transform positioned AT
        /// the joint. The visible sprite is a child of that joint, offset by half
        /// the segment length so it extends "outward" from the pivot. Rotating the
        /// joint therefore rotates the segment around its near end.
        ///
        /// Sorting order stands in for depth: the "back" limbs render behind the
        /// torso, the "front" limbs in front, which reads as a 3/4 view without
        /// needing real sprites.
        /// </summary>
        private static void BuildCombatantRigHierarchy(
            Transform parent,
            Sprite square,
            Sprite circle,
            float direction,
            Color bodyColor,
            Color skinColor,
            Color hatColor,
            Color armColor,
            Color bowColor,
            Color legColor,
            bool isPlayer)
        {
            // --- Rig root (whole-body bob) ---------------------------------
            Transform rig = CreateJoint(parent, "Rig", Vector3.zero);

            // --- Hips: the root pivot, sinks when crouching ------------------
            Transform hips = CreateJoint(rig, "Hips", new Vector3(0f, 0.78f, 0f));

            // --- Torso: pivots at the hips, leans back when drawing ---------
            Transform torso = CreateJoint(hips, "Torso", Vector3.zero);
            if (isPlayer)
            {
                // Li Yunlong: pre-drawn army-jacket torso, bottom edge on the hips.
                CreateSpriteSegment(torso, "Torso Visual", LoadSprite(PartPath("Torso")), new Vector2(0f, 0.02f), 3, CombatantPartKind.Body, 0.8f);
            }
            else
            {
                CreateSegment(torso, "Torso Visual", square, new Vector2(0.46f, 0.62f), new Vector2(0f, 0.31f), 3, bodyColor, CombatantPartKind.Body);
            }

            // --- Head: pivots at the neck ----------------------------------
            Transform head = CreateJoint(torso, "Head", new Vector3(0f, 0.58f, 0f));
            if (isPlayer)
            {
                // The head sprite carries the whole caricature face AND the
                // red-star cap, so no separate hat/star segments are needed.
                CreateSpriteSegment(head, "Head Visual", LoadSprite(PartPath("Head")), new Vector2(0f, 0.4f), 4, CombatantPartKind.Head, 0.92f);
            }
            else
            {
                CreateSegment(head, "Head Visual", circle, new Vector2(0.4f, 0.4f), new Vector2(0f, 0.21f), 4, skinColor, CombatantPartKind.Head);
                CreateSegment(head, "Hat Brim", square, new Vector2(0.56f, 0.09f), new Vector2(0f, 0.4f), 5, hatColor, CombatantPartKind.Hat);
            }

            // --- Arms ---------------------------------------------------------
            // The bow arm (front) reaches toward the target; the draw arm (back)
            // pulls to the cheek. Shoulder offset in Z-free sorting order keeps the
            // draw arm behind the torso.
            Transform frontUpperArm = CreateJoint(torso, "FrontUpperArm", new Vector3(0.17f * direction, 0.47f, 0f));
            if (isPlayer)
            {
                CreateSpriteSegment(frontUpperArm, "FrontUpperArm Visual", LoadSprite(PartPath("ArmUpper")), new Vector2(0f, -0.19f), 5, CombatantPartKind.Arm, 0.4f);
            }
            else
            {
                CreateSegment(frontUpperArm, "FrontUpperArm Visual", square, new Vector2(0.15f, 0.42f), new Vector2(0f, -0.21f), 5, armColor, CombatantPartKind.Arm);
            }

            Transform frontForeArm = CreateJoint(frontUpperArm, "FrontForeArm", new Vector3(0.05f * direction, -0.42f, 0f));
            if (isPlayer)
            {
                // Forearm sprite includes the mitten hand at its lower end.
                CreateSpriteSegment(frontForeArm, "FrontForeArm Visual", LoadSprite(PartPath("ArmFore")), new Vector2(0f, -0.18f), 5, CombatantPartKind.Arm, 0.42f);
            }
            else
            {
                CreateSegment(frontForeArm, "FrontForeArm Visual", square, new Vector2(0.13f, 0.4f), new Vector2(0f, -0.2f), 5, armColor, CombatantPartKind.Arm);
            }

            Transform frontHand = CreateJoint(frontForeArm, "FrontHand", new Vector3(0.04f * direction, -0.4f, 0f));
            if (isPlayer)
            {
                // Li Yunlong carries a full field cannon (意大利炮) drawn from the
                // concept art. The cannon sprite points its muzzle up-forward, so
                // the visual child is rotated to aim it at the enemy; the joint
                // stays named "Bow" so CombatantRig's recoil slide still finds it.
                Transform cannon = CreateJoint(frontHand, "Bow", new Vector3(0.26f * direction, -0.2f, 0f));
                GameObject cannonVisual = CreateSpriteSegment(cannon, "Cannon Visual", LoadSprite(PartPath("Cannon")), new Vector2(0.02f, 0.02f), 6, CombatantPartKind.Weapon, 0.55f);
                cannonVisual.transform.localRotation = Quaternion.Euler(0f, 0f, -35f * direction);

                // Muzzle sits at the barrel's far end after the -45° rotation.
                Transform muzzlePoint = CreateJoint(cannon, "Muzzle Point", new Vector3(0.34f * direction, -0.02f, 0f));
                muzzlePoint.gameObject.AddComponent<CombatantVisualPart>().Kind = CombatantPartKind.Weapon;
            }
            else
            {
                // Bow sits in the bow hand, vertical, pivoting at the grip.
                CreateSegment(frontHand, "Bow", square, new Vector2(0.09f, 1.0f), new Vector2(0f, 0.16f), 6, bowColor, CombatantPartKind.Weapon);
            }

            Transform backUpperArm = CreateJoint(torso, "BackUpperArm", new Vector3(0.05f * direction, 0.48f, 0f));
            if (isPlayer)
            {
                CreateSpriteSegment(backUpperArm, "BackUpperArm Visual", LoadSprite(PartPath("ArmUpper")), new Vector2(0f, -0.19f), 2, CombatantPartKind.Arm, 0.4f);
            }
            else
            {
                CreateSegment(backUpperArm, "BackUpperArm Visual", square, new Vector2(0.14f, 0.4f), new Vector2(0f, -0.2f), 2, armColor, CombatantPartKind.Arm);
            }

            Transform backForeArm = CreateJoint(backUpperArm, "BackForeArm", new Vector3(0.06f * direction, -0.4f, 0f));
            if (isPlayer)
            {
                CreateSpriteSegment(backForeArm, "BackForeArm Visual", LoadSprite(PartPath("ArmFore")), new Vector2(0f, -0.18f), 2, CombatantPartKind.Arm, 0.42f);
            }
            else
            {
                CreateSegment(backForeArm, "BackForeArm Visual", square, new Vector2(0.12f, 0.38f), new Vector2(0f, -0.19f), 2, skinColor, CombatantPartKind.Arm);
            }

            // --- Legs ---------------------------------------------------------
            // Stance: front leg forward, back leg braced behind. Thigh pivots at
            // the hip, shin at the knee, foot at the ankle.
            Transform frontThigh = CreateJoint(hips, "FrontThigh", new Vector3(0.09f * direction, -0.03f, 0f));
            if (isPlayer)
            {
                CreateSpriteSegment(frontThigh, "FrontThigh Visual", LoadSprite(PartPath("LegThigh")), new Vector2(0f, -0.16f), 3, CombatantPartKind.None, 0.36f);
            }
            else
            {
                CreateSegment(frontThigh, "FrontThigh Visual", square, new Vector2(0.17f, 0.4f), new Vector2(0f, -0.2f), 3, legColor, CombatantPartKind.None);
            }

            Transform frontShin = CreateJoint(frontThigh, "FrontShin", new Vector3(0.01f * direction, -0.4f, 0f));
            if (isPlayer)
            {
                // Shin sprite includes the wrapped legging and black shoe.
                CreateSpriteSegment(frontShin, "FrontShin Visual", LoadSprite(PartPath("LegShin")), new Vector2(0f, -0.19f), 3, CombatantPartKind.None, 0.42f);
            }
            else
            {
                CreateSegment(frontShin, "FrontShin Visual", square, new Vector2(0.15f, 0.38f), new Vector2(0f, -0.19f), 3, legColor, CombatantPartKind.None);
            }

            Transform frontFoot = CreateJoint(frontShin, "FrontFoot", new Vector3(0f, -0.38f, 0f));
            if (!isPlayer)
            {
                CreateSegment(frontFoot, "FrontFoot Visual", square, new Vector2(0.3f, 0.11f), new Vector2(0.07f * direction, -0.02f), 3, legColor, CombatantPartKind.None);
            }

            Transform backThigh = CreateJoint(hips, "BackThigh", new Vector3(-0.09f * direction, -0.03f, 0f));
            if (isPlayer)
            {
                CreateSpriteSegment(backThigh, "BackThigh Visual", LoadSprite(PartPath("LegThigh")), new Vector2(0f, -0.16f), 1, CombatantPartKind.None, 0.36f);
            }
            else
            {
                CreateSegment(backThigh, "BackThigh Visual", square, new Vector2(0.16f, 0.4f), new Vector2(0f, -0.2f), 1, legColor, CombatantPartKind.None);
            }

            Transform backShin = CreateJoint(backThigh, "BackShin", new Vector3(-0.01f * direction, -0.4f, 0f));
            if (isPlayer)
            {
                CreateSpriteSegment(backShin, "BackShin Visual", LoadSprite(PartPath("LegShin")), new Vector2(0f, -0.19f), 1, CombatantPartKind.None, 0.42f);
            }
            else
            {
                CreateSegment(backShin, "BackShin Visual", square, new Vector2(0.14f, 0.38f), new Vector2(0f, -0.19f), 1, legColor, CombatantPartKind.None);
            }

            Transform backFoot = CreateJoint(backShin, "BackFoot", new Vector3(0f, -0.38f, 0f));
            if (!isPlayer)
            {
                CreateSegment(backFoot, "BackFoot Visual", square, new Vector2(0.28f, 0.1f), new Vector2(0.07f * direction, -0.02f), 1, legColor, CombatantPartKind.None);
            }
        }

        /// <summary>
        /// Creates an empty joint transform. Joints carry no renderer themselves;
        /// the visible segment is a separate child so rotation happens at the pivot.
        /// </summary>
        private static Transform CreateJoint(Transform parent, string name, Vector3 localPosition)
        {
            Transform joint = CreateChild(parent, name).transform;
            joint.localPosition = localPosition;
            joint.localRotation = Quaternion.identity;
            joint.localScale = Vector3.one;
            return joint;
        }

        /// <summary>
        /// Creates one visible limb segment hanging off a joint.
        /// <paramref name="offset"/> is measured along the segment's own axis, so
        /// a downward leg uses a negative value and an upward arm a positive one.
        /// </summary>
        private static void CreateSegment(
            Transform joint,
            string name,
            Sprite sprite,
            Vector2 size,
            Vector2 offset,
            int sortingOrder,
            Color color,
            CombatantPartKind combatantPart)
        {
            GameObject segment = CreateChild(joint, name).gameObject;
            segment.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
            segment.transform.localScale = new Vector3(size.x, size.y, 1f);

            SpriteRenderer renderer = segment.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;

            if (combatantPart != CombatantPartKind.None)
            {
                var marker = segment.AddComponent<CombatantVisualPart>();
                marker.Kind = combatantPart;
            }
        }

        /// <summary>
        /// Places a pre-drawn part sprite (with transparency) on a joint, scaled
        /// to the requested world-space HEIGHT, width derived from the sprite's
        /// aspect ratio so the artwork never distorts. Drawn at full color.
        /// </summary>
        private static GameObject CreateSpriteSegment(
            Transform joint,
            string name,
            Sprite sprite,
            Vector2 offset,
            int sortingOrder,
            CombatantPartKind combatantPart,
            float height)
        {
            GameObject segment = CreateChild(joint, name).gameObject;
            segment.transform.localPosition = new Vector3(offset.x, offset.y, 0f);

            // Rendered size = native sprite size (rect/PPU) * localScale, so the
            // uniform factor that yields the requested height is height/nativeHeight.
            float nativeHeight = sprite.bounds.size.y;
            float scale = height / nativeHeight;
            segment.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer renderer = segment.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.sortingOrder = sortingOrder;

            if (combatantPart != CombatantPartKind.None)
            {
                var marker = segment.AddComponent<CombatantVisualPart>();
                marker.Kind = combatantPart;
            }
            return segment;
        }

        private static GameObject BuildHelperPrefab(Sprite square, Sprite circle)
        {
            Directory.CreateDirectory(PrefabDir);
            string path = PrefabDir + "/PaperHelper.prefab";

            GameObject root = new GameObject("Paper Helper Prototype");

            CreateVisual(root.transform, "Helper Body", square, new Vector2(0.38f, 0.72f), new Vector3(0f, 0.42f, 0f), new Color(0.92f, 0.86f, 0.64f), 3);
            CreateVisual(root.transform, "Helper Head", circle, new Vector2(0.34f, 0.34f), new Vector3(0f, 0.93f, 0f), new Color(0.96f, 0.89f, 0.68f), 4);
            CreateVisual(root.transform, "Helper Talisman", square, new Vector2(0.22f, 0.1f), new Vector3(0f, 0.54f, 0f), new Color(0.84f, 0.12f, 0.1f), 5);
            CreateVisual(root.transform, "Helper Arm", square, new Vector2(0.48f, 0.09f), new Vector3(0.28f, 0.66f, 0f), new Color(0.94f, 0.78f, 0.34f), 5);

            Transform launchPoint = CreateChild(root.transform, "Helper Launch Point");
            launchPoint.localPosition = new Vector3(0.46f, 0.82f, 0f);

            GameObject saved = SavePrefab(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject BuildEnvironmentPrefab(Sprite square, Sprite circle)
        {
            Directory.CreateDirectory(PrefabDir);
            string path = PrefabDir + "/Environment.prefab";

            GameObject root = new GameObject("Environment");

            Transform background = CreateChild(root.transform, "Prototype Background");

            // --- Back layer: sky + far rooftops (low contrast, recedes) --------
            CreateVisual(background.transform, "Sky", square, new Vector2(64f, 16f), new Vector3(0f, 0.8f, 1f), BurstPalette.Sky, -10, terrainPart: TerrainPartKind.Sky);
            BuildRoofline(background.transform, square, -18.5f, 3.9f, BurstPalette.RooftopFar);
            BuildRoofline(background.transform, square, -9.4f, 4.5f, BurstPalette.RooftopFar);
            BuildRoofline(background.transform, square, 1.6f, 4.1f, BurstPalette.RooftopFar);
            BuildRoofline(background.transform, square, 11.2f, 4.7f, BurstPalette.RooftopFar);
            BuildRoofline(background.transform, square, 19.6f, 4.0f, BurstPalette.RooftopFar);

            // --- Mid layer: shikumen facades (muted, so warm accents pop) -----
            BuildShikumenFacade(background.transform, square, circle, -15.1f, BurstPalette.FacadeGreen);
            BuildShikumenFacade(background.transform, square, circle, -9.4f, BurstPalette.FacadeStone);
            BuildShikumenFacade(background.transform, square, circle, -3.7f, BurstPalette.FacadeGreen);
            BuildShikumenFacade(background.transform, square, circle, 2.0f, BurstPalette.FacadeStone);
            BuildShikumenFacade(background.transform, square, circle, 7.7f, BurstPalette.FacadeGreen);
            BuildShikumenFacade(background.transform, square, circle, 13.4f, BurstPalette.FacadeStone);

            // --- Front layer: paving + low wall --------------------------------
            CreateVisual(background.transform, "Front Wall", square, new Vector2(64f, 1.05f), new Vector3(0f, -1.42f, 0f), BurstPalette.Platform, -3, terrainPart: TerrainPartKind.MountainNear);
            CreateVisual(background.transform, "Front Mist", square, new Vector2(64f, 0.42f), new Vector3(0f, -1.9f, 0f), BurstPalette.Fog, -2, terrainPart: TerrainPartKind.Mist);

            // --- Accents: the only saturated warm notes in the whole scene ----
            CreateVisual(background.transform, "Left Lantern", circle, new Vector2(0.34f, 0.34f), new Vector3(-6.65f, 1.55f, 0f), BurstPalette.Lantern, -3, terrainPart: TerrainPartKind.Accent);
            CreateVisual(background.transform, "Right Lantern", circle, new Vector2(0.28f, 0.28f), new Vector3(9.75f, 1.25f, 0f), BurstPalette.Lantern, -3, terrainPart: TerrainPartKind.Accent);
            CreateVisual(background.transform, "Hanging Banner", square, new Vector2(0.4f, 1.05f), new Vector3(3.93f, 1.5f, 0f), BurstPalette.BannerCloth, -3, terrainPart: TerrainPartKind.Accent);
            CreateVisual(background.transform, "Awning", square, new Vector2(3.1f, 0.4f), new Vector3(13.4f, -0.28f, 0f), BurstPalette.Awning, -3, terrainPart: TerrainPartKind.Accent);

            Transform ground = CreateChild(root.transform, "Prototype Ground");
            ground.localPosition = new Vector3(0f, -2.35f, 0f);
            SpriteRenderer groundRenderer = ground.gameObject.AddComponent<SpriteRenderer>();
            groundRenderer.sprite = square;
            groundRenderer.color = BurstPalette.Ground;
            groundRenderer.sortingOrder = 1;
            ground.localScale = new Vector3(64f, 0.35f, 1f);
            var groundMarker = ground.gameObject.AddComponent<TerrainVisualPart>();
            groundMarker.Kind = TerrainPartKind.Ground;

            GameObject saved = SavePrefab(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static TMP_FontAsset cachedChineseFontAsset;

        private static TMP_FontAsset EnsureChineseFontAsset()
        {
            // Validate the in-memory cache: a stale object (e.g. left over from a
            // previous editor session without a domain reload) can carry a null
            // material / broken atlas array, which silently breaks every text.
            if (cachedChineseFontAsset != null)
            {
                bool healthy = cachedChineseFontAsset.material != null
                    && cachedChineseFontAsset.atlasTextureCount > 0
                    && cachedChineseFontAsset.atlasTextures[0] != null;
                if (healthy) return cachedChineseFontAsset;
                cachedChineseFontAsset = null;
            }

            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChineseFontAssetPath);
            if (existing != null)
            {
                bool healthy = existing.material != null
                    && existing.atlasTextureCount > 0
                    && existing.atlasTextures[0] != null
                    && existing.characterTable.Count > 0;
                if (healthy)
                {
                    BakeProjectGlyphs(existing); // top up newly used characters
                    AssetDatabase.SaveAssets();
                    cachedChineseFontAsset = existing;
                    return existing;
                }
                // Broken legacy save (null material / null atlas): freeGlyphRects
                // is internal to TMP so a null atlas cannot be repaired in place —
                // delete and recreate from scratch below instead.
                AssetDatabase.DeleteAsset(ChineseFontAssetPath);
            }
            // LiberationSans (TMP default) has no CJK glyphs. Use the pre-subsetted
            // Arial Unicode TTF committed in Assets/Art/Fonts. It MUST be glyf-based
            // (.ttf): Unity's FontEngine cannot sample CFF/.ttc faces, so Hiragino
            // Sans GB / STHeiti .ttc files rasterize as all-missing glyphs (tofu).
            const string fontFileName = "ArialUnicodeCN.ttf";
            string fontFilePath = FontDir + "/" + fontFileName;

            Font osFont = AssetDatabase.LoadAssetAtPath<Font>(fontFilePath);
            if (osFont != null)
            {
                TrueTypeFontImporter importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(fontFilePath);
                if (importer != null && !importer.includeFontData)
                {
                    importer.includeFontData = true;
                    importer.SaveAndReimport();
                }

                Directory.CreateDirectory(FontDir);
                // 2048x2048 atlas so all ~250 project glyphs fit in ONE texture
                // (1024 overflows and TMP silently spawns extra atlas textures).
                TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(osFont, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048);
                if (fontAsset != null)
                {
                    fontAsset.name = "Chinese SDF";
                    AssetDatabase.CreateAsset(fontAsset, ChineseFontAssetPath);
                    // Attach the atlas texture + material as sub-assets BEFORE baking.
                    // (After baking, AddObjectToAsset would fail — the texture is
                    // already attached, even though IsSubAsset() misleadingly reports
                    // false — so it must only be done once, here.)
                    EnsureFontAssetSubAssets(fontAsset);
                    BakeProjectGlyphs(fontAsset);
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[PrototypeSceneBuilder] Created CJK font asset from '{osFont.name}': {ChineseFontAssetPath}");
                    cachedChineseFontAsset = fontAsset;
                    return fontAsset;
                }
            }

            Debug.LogWarning("[PrototypeSceneBuilder] No usable system CJK font found; falling back to TMP default font.");
            return TMP_Settings.defaultFontAsset;
        }

        /// <summary>
        /// Persists the font asset's atlas texture(s) and material as sub-assets.
        /// TMP_FontAsset.CreateFontAsset only assigns plain object references to
        /// them; unless they are added via AssetDatabase.AddObjectToAsset they
        /// serialize as fileID: 0 (null) after a save/reload cycle, and every
        /// referencing TextMeshProUGUI then renders nothing
        /// (m_sharedMaterial unassigned). Must be called both before AND after
        /// glyph baking: baking can spawn additional atlas textures when glyphs
        /// overflow the first one.
        /// </summary>
        private static void EnsureFontAssetSubAssets(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null) return;

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    Texture2D tex = fontAsset.atlasTextures[i];
                    if (tex == null) continue;
                    // IsSubAsset() is unreliable for freshly-created textures (it
                    // can report false even after the object is attached), so guard
                    // the call with try/catch instead of a pre-check. A failed
                    // AddObjectToAsset simply means it's already attached.
                    try
                    {
                        AssetDatabase.AddObjectToAsset(tex, fontAsset);
                    }
                    catch (System.Exception)
                    {
                        // already a sub-asset of the font asset — nothing to do
                    }
                }
            }

            if (fontAsset.material == null)
            {
                // A font asset saved without a material makes every referencing
                // TextMeshProUGUI render nothing (m_sharedMaterial unassigned).
                // Clone TMP's default SDF material — same shader family, correct
                // glyph rendering.
                Material source = TMP_Settings.defaultFontAsset != null ? TMP_Settings.defaultFontAsset.material : null;
                if (source != null)
                {
                    fontAsset.material = new Material(source);
                    fontAsset.material.name = fontAsset.name + " Material";
                }
            }

            Material mat = fontAsset.material;
            if (mat != null)
            {
                try
                {
                    AssetDatabase.AddObjectToAsset(mat, fontAsset);
                }
                catch (System.Exception)
                {
                    // already a sub-asset of the font asset — nothing to do
                }
            }
        }

        /// <summary>
        /// Bakes every Chinese character used anywhere in the project (scripts,
        /// configs, prefabs) into the CJK font atlas. NOTE: TryAddCharacters only
        /// works in Dynamic mode — this TMP version rejects it outright when
        /// AtlasPopulationMode is Static (Static atlases can only be populated
        /// through the Font Asset Creator). Dynamic sampling is reliable here
        /// because the source font is a glyf-based .ttf with Include Font Data.
        /// </summary>
        private static void BakeProjectGlyphs(TMP_FontAsset fontAsset)
        {
            if (fontAsset == null) return;

            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;

            HashSet<char> characters = new HashSet<char>();
            // ASCII is already covered by the default atlas; scan project text for CJK.
            string[] roots = { "Assets/Scripts", "Assets/Editor", "Assets/Scenes", "Assets/Prefabs", "Assets/Art", "Assets/Resources" };
            for (int i = 0; i < roots.Length; i++)
            {
                if (!Directory.Exists(roots[i])) continue;

                foreach (string file in Directory.GetFiles(roots[i], "*.*", SearchOption.AllDirectories))
                {
                    if (file.EndsWith(".meta") || file.EndsWith(".png") || file.EndsWith(".ttc") || file.EndsWith(".ttf") || file.EndsWith(".asset")) continue;

                    string content;
                    try
                    {
                        content = File.ReadAllText(file);
                    }
                    catch
                    {
                        continue;
                    }

                    for (int c = 0; c < content.Length; c++)
                    {
                        char ch = content[c];
                        if (ch >= '\u4e00' && ch <= '\u9fff')
                        {
                            characters.Add(ch);
                        }
                    }
                }
            }

            if (characters.Count == 0) return;

            string missing;
            bool added = fontAsset.TryAddCharacters(new string(characters.ToArray()), out missing);
            Debug.Log($"[PrototypeSceneBuilder] Baked {characters.Count} CJK glyphs into font atlas (added={added}, missing={missing.Length}).");
        }

        private static GameObject BuildHudPrefab()
        {
            Directory.CreateDirectory(PrefabDir);

            GameObject root = new GameObject("BattleHud");
            RectTransform rootRect = root.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = HudReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();

            BattleHud hud = root.AddComponent<BattleHud>();

            // ---- Home panel ----
            GameObject homePanel = CreateUiChild(root, "HomePanel");
            Stretch(homePanel);
            CreateUiImage(homePanel, "Dimmer", new Color(0.04f, 0.1f, 0.14f, 0.96f));

            GameObject homeLeft = CreateUiChild(homePanel, "HomeLeftPanel");
            Anchor(homeLeft, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(42f, 46f), new Vector2(560f, -92f));
            CreateUiImage(homeLeft, "Background", new Color(0.02f, 0.08f, 0.1f, 0.78f));

            CreateUiText(homeLeft, "TitleText", "爆裂高手", 40, TextAlignmentOptions.Left, new Color(0.95f, 0.86f, 0.55f))
                .GetComponent<RectTransform>();
            PlaceUiText(homeLeft, "TitleText", new Vector2(24f, -22f), new Vector2(500f, 48f));

            GameObject preview = CreateUiChild(homeLeft, "CharacterPreview");
            Anchor(preview, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(120f, -150f), new Vector2(320f, 300f));
            CreateUiImage(preview, "PreviewStage", new Color(0.05f, 0.15f, 0.16f, 0.62f));
            StretchInside(preview, "PreviewStage");

            CreateUiImage(preview, "PreviewBody", new Color(0.82f, 0.2f, 0.15f));
            PlaceUiImage(preview, "PreviewBody", new Vector2(126f, 96f), new Vector2(68f, 112f));
            CreateUiImage(preview, "PreviewHead", new Color(1f, 0.76f, 0.52f));
            PlaceUiImage(preview, "PreviewHead", new Vector2(132f, 208f), new Vector2(56f, 52f));
            CreateUiImage(preview, "PreviewHat", new Color(0.08f, 0.29f, 0.25f));
            PlaceUiImage(preview, "PreviewHat", new Vector2(108f, 246f), new Vector2(104f, 12f));
            CreateUiImage(preview, "PreviewArm", new Color(1f, 0.86f, 0.4f));
            PlaceUiImage(preview, "PreviewArm", new Vector2(194f, 152f), new Vector2(90f, 14f));
            CreateUiImage(preview, "PreviewBow", new Color(0.95f, 0.72f, 0.24f));
            PlaceUiImage(preview, "PreviewBow", new Vector2(272f, 104f), new Vector2(10f, 132f));

            CreateUiText(homeLeft, "PreviewLabel", "主控角色：少年弓手", 22, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.48f));
            PlaceUiText(homeLeft, "PreviewLabel", new Vector2(24f, -272f), new Vector2(500f, 30f));

            GameObject homeRight = CreateUiChild(homePanel, "HomeRightPanel");
            Anchor(homeRight, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-560f, 46f), new Vector2(-42f, -92f));
            CreateUiImage(homeRight, "Background", new Color(0.02f, 0.08f, 0.1f, 0.78f));

            CreateUiText(homeRight, "ResourceText", "铜钱 0    材料 0", 24, TextAlignmentOptions.Left, new Color(1f, 0.9f, 0.48f));
            PlaceUiText(homeRight, "ResourceText", new Vector2(22f, -20f), new Vector2(500f, 34f));

            CreateUiImage(homeRight, "StageInfoPanel", new Color(0.02f, 0.05f, 0.08f, 0.58f));
            PlaceUiImage(homeRight, "StageInfoPanel", new Vector2(24f, -62f), new Vector2(500f, 104f));
            CreateUiText(homeRight, "StageInfoText", string.Empty, 20, TextAlignmentOptions.Left, Color.white);
            PlaceUiText(homeRight, "StageInfoText", new Vector2(36f, -68f), new Vector2(476f, 92f));

            GameObject upgradeAttack = CreateUpgradeRow(homeRight, "UpgradeRow_Attack", PrototypeUpgradeType.Attack, "攻击等级");
            PlaceUiChild(homeRight, upgradeAttack, new Vector2(24f, -178f), new Vector2(500f, 56f));
            GameObject upgradeHealth = CreateUpgradeRow(homeRight, "UpgradeRow_Health", PrototypeUpgradeType.Health, "生命等级");
            PlaceUiChild(homeRight, upgradeHealth, new Vector2(24f, -246f), new Vector2(500f, 56f));

            CreateUiImage(homeRight, "InventoryPanel", new Color(0.02f, 0.05f, 0.08f, 0.58f));
            PlaceUiImage(homeRight, "InventoryPanel", new Vector2(24f, -314f), new Vector2(500f, 68f));
            CreateUiText(homeRight, "InventoryText", "回血丹 x0    强力箭 x0    护身符 x0", 20, TextAlignmentOptions.Left, Color.white);
            PlaceUiText(homeRight, "InventoryText", new Vector2(36f, -318f), new Vector2(476f, 60f));

            CreateUiText(homeRight, "AdRewardStatusText", "看广告可领取一组一次性道具", 20, TextAlignmentOptions.Left, new Color(0.85f, 0.85f, 0.85f));
            PlaceUiText(homeRight, "AdRewardStatusText", new Vector2(24f, -392f), new Vector2(500f, 28f));
            CreateUiButton(homeRight, "AdRewardButton", "看广告领道具", 172f, 40f, new Color(0.85f, 0.45f, 0.12f), Color.white);
            PlaceUiChild(homeRight, "AdRewardButton", new Vector2(24f, -424f), new Vector2(172f, 40f));
            CreateUiButton(homeRight, "StartBattleButton", "开始战斗", 200f, 48f, new Color(0.85f, 0.35f, 0.1f), Color.white);
            PlaceUiChild(homeRight, "StartBattleButton", new Vector2(214f, -420f), new Vector2(200f, 48f));

            GameObject debugPanel = CreateUiChild(homeRight, "DebugPanel");
            PlaceUiChild(homeRight, debugPanel, new Vector2(24f, -480f), new Vector2(500f, 44f));
            CreateUiImage(debugPanel, "Background", new Color(0.12f, 0.08f, 0.02f, 0.7f));
            StretchInside(debugPanel, "Background");
            CreateUiText(debugPanel, "DebugStatusText", "测试跳关", 20, TextAlignmentOptions.Left, new Color(1f, 0.85f, 0.4f));
            PlaceUiText(debugPanel, "DebugStatusText", new Vector2(12f, 7f), new Vector2(120f, 30f));
            TMP_InputField debugInput = CreateUiInputField(debugPanel, "DebugStageInput", "11");
            PlaceUiChild(debugPanel, debugInput.gameObject, new Vector2(140f, 7f), new Vector2(90f, 30f));
            CreateUiButton(debugPanel, "DebugJumpButton", "跳转", 80f, 30f, new Color(0.5f, 0.36f, 0.1f), Color.white);
            PlaceUiChild(debugPanel, "DebugJumpButton", new Vector2(240f, 7f), new Vector2(80f, 30f));
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            debugPanel.SetActive(false);
#endif

            // ---- Battle panel ----
            GameObject battlePanel = CreateUiChild(root, "BattlePanel");
            Stretch(battlePanel);

            // Hit flash: full-screen wash added first so it renders behind
            // everything else and never covers the HUD.
            Image hitFlashOverlay = CreateUiImage(battlePanel, "HitFlashOverlay", new Color(1f, 1f, 1f, 0f));
            Stretch(hitFlashOverlay.gameObject);

            GameObject playerHealth = CreateHealthBlock(battlePanel, "PlayerHealth", "我方", false);
            GameObject enemyHealth = CreateHealthBlock(battlePanel, "EnemyHealth", "敌方", true);

            CreateUiImage(battlePanel, "StatusPanel", new Color(0.02f, 0.05f, 0.08f, 0.58f));
            PlaceUiImage(battlePanel, "StatusPanel", new Vector2(440f, -22f), new Vector2(400f, 44f));
            CreateUiText(battlePanel, "StatusText", "我方回合", 24, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.48f));
            PlaceUiText(battlePanel, "StatusText", new Vector2(440f, -22f), new Vector2(400f, 44f));

            CreateUiImage(battlePanel, "StageInfoPanel", new Color(0.02f, 0.05f, 0.08f, 0.45f));
            PlaceUiImage(battlePanel, "StageInfoPanel", new Vector2(420f, -70f), new Vector2(440f, 28f));
            CreateUiText(battlePanel, "StageInfoText", string.Empty, 20, TextAlignmentOptions.Center, Color.white);
            PlaceUiText(battlePanel, "StageInfoText", new Vector2(420f, -70f), new Vector2(440f, 28f));

            GameObject aimInfoPanel = CreateUiChild(battlePanel, "AimInfoPanel");
            PlaceUiChild(battlePanel, aimInfoPanel, new Vector2(410f, -106f), new Vector2(460f, 30f));
            CreateUiImage(aimInfoPanel, "Background", new Color(0.02f, 0.05f, 0.08f, 0.5f));
            StretchInside(aimInfoPanel, "Background");
            CreateUiText(aimInfoPanel, "AimInfoText", string.Empty, 20, TextAlignmentOptions.Center, new Color(1f, 0.95f, 0.7f));
            StretchInside(aimInfoPanel, "AimInfoText");
            aimInfoPanel.SetActive(false);

            // --- 力度环：拖拽时显示的直观力度条 ---
            // The numeric aim readout stays for precision, but this bar gives an
            // immediate read on shot strength without translating numbers.
            GameObject powerGaugeRoot = CreateUiChild(battlePanel, "PowerGauge");
            PlaceUiChild(battlePanel, powerGaugeRoot, new Vector2(410f, -146f), new Vector2(460f, 26f));
            CreateUiImage(powerGaugeRoot, "GaugeBackground", new Color(0.02f, 0.05f, 0.08f, 0.55f));
            StretchInside(powerGaugeRoot, "GaugeBackground");

            GameObject powerGaugeTrack = CreateUiChild(powerGaugeRoot, "GaugeTrack");
            Anchor(powerGaugeTrack, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(10f, 0f), new Vector2(-10f, 0f));
            powerGaugeTrack.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 16f);
            CreateUiImage(powerGaugeTrack, "TrackImage", new Color(0.12f, 0.16f, 0.2f, 0.9f));
            StretchInside(powerGaugeTrack, "TrackImage");

            GameObject powerGaugeFill = CreateUiChild(powerGaugeTrack, "GaugeFill");
            Anchor(powerGaugeFill, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            powerGaugeFill.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            powerGaugeFill.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 16f);
            Image powerGaugeFillImage = powerGaugeFill.AddComponent<Image>();
            powerGaugeFillImage.sprite = LoadSprite(SquareSpritePath);
            powerGaugeFillImage.color = new Color(0.45f, 0.78f, 1f, 1f);
            powerGaugeFillImage.type = Image.Type.Filled;
            powerGaugeFillImage.fillMethod = Image.FillMethod.Horizontal;
            powerGaugeFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            powerGaugeFillImage.fillAmount = 0f;

            GameObject dragHintPanel = CreateUiChild(powerGaugeRoot, "DragHintPanel");
            PlaceUiChild(powerGaugeRoot, dragHintPanel, new Vector2(0f, 30f), new Vector2(460f, 26f));
            Image dragHintPanelImage = CreateUiImage(dragHintPanel, "Background", new Color(0.16f, 0.2f, 0.26f, 0.85f));
            StretchInside(dragHintPanel, "Background");
            CreateUiText(dragHintPanel, "DragHint", "按住并向后拖拽蓄力，松手发射", 17, TextAlignmentOptions.Center, new Color(1f, 0.95f, 0.75f));
            StretchInside(dragHintPanel, "DragHint");
            powerGaugeRoot.SetActive(false);

            CreateUiImage(battlePanel, "TipPanel", new Color(0.02f, 0.05f, 0.08f, 0.42f));
            PlaceUiImage(battlePanel, "TipPanel", new Vector2(420f, 42f), new Vector2(440f, 26f));
            CreateUiText(battlePanel, "TipText", "拖拽瞄准  |  松手发射  |  头部命中 +60%", 20, TextAlignmentOptions.Center, new Color(0.9f, 0.9f, 0.9f));
            PlaceUiText(battlePanel, "TipText", new Vector2(420f, 42f), new Vector2(440f, 26f));

            CreateUiImage(battlePanel, "BuffPanel", new Color(0.02f, 0.05f, 0.08f, 0.42f));
            PlaceUiImage(battlePanel, "BuffPanel", new Vector2(28f, 118f), new Vector2(700f, 24f));
            CreateUiText(battlePanel, "BuffText", string.Empty, 20, TextAlignmentOptions.Left, Color.white);
            PlaceUiText(battlePanel, "BuffText", new Vector2(40f, 118f), new Vector2(680f, 24f));

            GameObject itemBar = CreateUiChild(battlePanel, "ItemBar");
            Anchor(itemBar, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 92f), new Vector2(700f, 130f));
            HorizontalLayoutGroup itemBarLayout = itemBar.AddComponent<HorizontalLayoutGroup>();
            itemBarLayout.spacing = 8f;
            itemBarLayout.childAlignment = TextAnchor.LowerLeft;
            itemBarLayout.childControlWidth = true;
            itemBarLayout.childControlHeight = true;
            ContentSizeFitter itemBarFitter = itemBar.AddComponent<ContentSizeFitter>();
            itemBarFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            itemBarFitter.verticalFit = ContentSizeFitter.FitMode.MinSize;

            GameObject itemTemplate = CreateItemButton(itemBar, "ItemButtonTemplate", "道具", new Color(0.16f, 0.3f, 0.34f));
            GameObject helperButton = CreateItemButton(itemBar, "HelperButton", "纸人助攻", new Color(0.32f, 0.26f, 0.12f));
            GameObject skillButton = CreateItemButton(itemBar, "SkillButton", "绝技", new Color(0.4f, 0.18f, 0.12f));
            itemTemplate.SetActive(false);

            GameObject opponentIndicator = CreateUiChild(battlePanel, "OpponentIndicator");
            opponentIndicator.AddComponent<Image>().color = new Color(0.02f, 0.05f, 0.08f, 0.58f);
            opponentIndicator.GetComponent<RectTransform>().sizeDelta = new Vector2(160f, 44f);
            CreateUiText(opponentIndicator, "IndicatorText", ">  敌方 0.0m", 20, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.36f));
            StretchInside(opponentIndicator, "IndicatorText");

            // --- 回合指示：让"现在该谁出手"一眼可见 ---
            // A pulsing banner plus a side badge removes the "whose turn is it?"
            // guesswork that made drags feel unresponsive.
            GameObject playerTurnBadge = CreateUiChild(battlePanel, "PlayerTurnBadge");
            RectTransform playerBadgeRect = (RectTransform)playerTurnBadge.transform;
            playerBadgeRect.anchorMin = new Vector2(0f, 1f);
            playerBadgeRect.anchorMax = new Vector2(0f, 1f);
            playerBadgeRect.pivot = new Vector2(0f, 1f);
            playerBadgeRect.anchoredPosition = new Vector2(24f, -22f);
            playerBadgeRect.sizeDelta = new Vector2(112f, 30f);
            Image playerBadgeImage = playerTurnBadge.AddComponent<Image>();
            playerBadgeImage.sprite = LoadSprite(SquareSpritePath);
            playerBadgeImage.color = new Color(0.22f, 0.62f, 0.95f, 0.85f);
            CreateUiText(playerTurnBadge, "BadgeText", "你的回合", 19, TextAlignmentOptions.Center, Color.white);
            StretchInside(playerTurnBadge, "BadgeText");
            playerTurnBadge.SetActive(false);

            GameObject enemyTurnBadge = CreateUiChild(battlePanel, "EnemyTurnBadge");
            RectTransform enemyBadgeRect = (RectTransform)enemyTurnBadge.transform;
            enemyBadgeRect.anchorMin = new Vector2(1f, 1f);
            enemyBadgeRect.anchorMax = new Vector2(1f, 1f);
            enemyBadgeRect.pivot = new Vector2(1f, 1f);
            enemyBadgeRect.anchoredPosition = new Vector2(-24f, -22f);
            enemyBadgeRect.sizeDelta = new Vector2(128f, 30f);
            Image enemyBadgeImage = enemyTurnBadge.AddComponent<Image>();
            enemyBadgeImage.sprite = LoadSprite(SquareSpritePath);
            enemyBadgeImage.color = new Color(0.85f, 0.32f, 0.26f, 0.85f);
            CreateUiText(enemyTurnBadge, "BadgeText", "对手行动中", 19, TextAlignmentOptions.Center, Color.white);
            StretchInside(enemyTurnBadge, "BadgeText");
            enemyTurnBadge.SetActive(false);

            CreateUiImage(battlePanel, "TurnBannerPanel", new Color(0.02f, 0.05f, 0.08f, 0.5f));
            PlaceUiImage(battlePanel, "TurnBannerPanel", new Vector2(640f, -22f), new Vector2(360f, 30f));
            CreateUiText(battlePanel, "TurnBannerText", "你的回合", 21, TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.6f));
            PlaceUiText(battlePanel, "TurnBannerText", new Vector2(640f, -22f), new Vector2(360f, 30f));

            // Pause button pinned to the top-right, below the enemy health block.
            CreateUiButton(battlePanel, "PauseButton", "暂停", 92f, 36f, new Color(0.2f, 0.3f, 0.38f), Color.white);
            RectTransform pauseBtnRect = (RectTransform)battlePanel.transform.Find("PauseButton");
            pauseBtnRect.anchorMin = new Vector2(1f, 1f);
            pauseBtnRect.anchorMax = new Vector2(1f, 1f);
            pauseBtnRect.pivot = new Vector2(1f, 1f);
            pauseBtnRect.anchoredPosition = new Vector2(-24f, -98f);
            pauseBtnRect.sizeDelta = new Vector2(92f, 36f);

            // ---- Pause panel ----
            GameObject pausePanel = CreateUiChild(root, "PausePanel");
            Stretch(pausePanel);
            CreateUiImage(pausePanel, "Dimmer", new Color(0f, 0f, 0f, 0.56f));

            GameObject pauseBox = CreateUiChild(pausePanel, "PauseBox");
            Anchor(pauseBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220f, -140f), new Vector2(220f, 140f));
            CreateUiImage(pauseBox, "Background", new Color(0.03f, 0.09f, 0.11f, 0.95f));
            StretchInside(pauseBox, "Background");

            CreateUiText(pauseBox, "TitleText", "暂停", 44, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.42f));
            PlaceUiText(pauseBox, "TitleText", new Vector2(0f, 86f), new Vector2(400f, 52f));
            CreateUiText(pauseBox, "HintText", "战斗已暂停", 22, TextAlignmentOptions.Center, new Color(0.85f, 0.85f, 0.85f));
            PlaceUiText(pauseBox, "HintText", new Vector2(30f, 44f), new Vector2(380f, 30f));

            CreateUiButton(pauseBox, "ResumeButton", "继续", 320f, 46f, new Color(0.2f, 0.5f, 0.42f), Color.white);
            PlaceUiChild(pauseBox, "ResumeButton", new Vector2(60f, -14f), new Vector2(320f, 46f));
            CreateUiButton(pauseBox, "PauseRetryButton", "重玩", 150f, 44f, new Color(0.85f, 0.35f, 0.1f), Color.white);
            PlaceUiChild(pauseBox, "PauseRetryButton", new Vector2(60f, -72f), new Vector2(150f, 44f));
            CreateUiButton(pauseBox, "PauseHomeButton", "返回首页", 150f, 44f, new Color(0.2f, 0.35f, 0.4f), Color.white);
            PlaceUiChild(pauseBox, "PauseHomeButton", new Vector2(230f, -72f), new Vector2(150f, 44f));

            pausePanel.SetActive(false);

            // ---- Settlement panel ----
            GameObject settlementPanel = CreateUiChild(root, "SettlementPanel");
            Stretch(settlementPanel);
            CreateUiImage(settlementPanel, "Dimmer", new Color(0f, 0f, 0f, 0.52f));

            GameObject settlementBox = CreateUiChild(settlementPanel, "SettlementBox");
            Anchor(settlementBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-230f, -130f), new Vector2(230f, 130f));
            CreateUiImage(settlementBox, "Background", new Color(0.03f, 0.09f, 0.11f, 0.94f));
            StretchInside(settlementBox, "Background");

            CreateUiText(settlementBox, "TitleText", "胜利", 48, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.42f));
            PlaceUiText(settlementBox, "TitleText", new Vector2(0f, 78f), new Vector2(400f, 56f));
            CreateUiText(settlementBox, "DetailText", string.Empty, 22, TextAlignmentOptions.Center, Color.white);
            PlaceUiText(settlementBox, "DetailText", new Vector2(30f, 34f), new Vector2(400f, 32f));
            CreateUiText(settlementBox, "RewardText", string.Empty, 22, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.5f));
            PlaceUiText(settlementBox, "RewardText", new Vector2(30f, 0f), new Vector2(400f, 28f));
            CreateUiButton(settlementBox, "RetryButton", "重试", 150f, 44f, new Color(0.85f, 0.35f, 0.1f), Color.white);
            PlaceUiChild(settlementBox, "RetryButton", new Vector2(66f, -78f), new Vector2(150f, 44f));
            CreateUiButton(settlementBox, "HomeButton", "回主页", 150f, 44f, new Color(0.2f, 0.35f, 0.4f), Color.white);
            PlaceUiChild(settlementBox, "HomeButton", new Vector2(184f, -78f), new Vector2(150f, 44f));

            settlementPanel.SetActive(false);

            // ---- Wire BattleHud serialized references ----
            SerializedObject serializedHud = new SerializedObject(hud);
            serializedHud.FindProperty("homePanel").objectReferenceValue = homePanel;
            serializedHud.FindProperty("homeResourceText").objectReferenceValue = FindChild<TMP_Text>(homeRight, "ResourceText");
            serializedHud.FindProperty("homeStageInfoText").objectReferenceValue = FindChild<TMP_Text>(homeRight, "StageInfoText");
            serializedHud.FindProperty("homeInventoryText").objectReferenceValue = FindChild<TMP_Text>(homeRight, "InventoryText");
            serializedHud.FindProperty("adRewardButton").objectReferenceValue = FindChild<Button>(homeRight, "AdRewardButton");
            serializedHud.FindProperty("adRewardButtonText").objectReferenceValue = FindChild<TMP_Text>(homeRight, "AdRewardButton/Label");
            serializedHud.FindProperty("startBattleButton").objectReferenceValue = FindChild<Button>(homeRight, "StartBattleButton");
            serializedHud.FindProperty("previewBodyImage").objectReferenceValue = FindChild<Image>(preview, "PreviewBody");
            serializedHud.FindProperty("previewHeadImage").objectReferenceValue = FindChild<Image>(preview, "PreviewHead");
            serializedHud.FindProperty("previewHatImage").objectReferenceValue = FindChild<Image>(preview, "PreviewHat");
            serializedHud.FindProperty("previewArmImage").objectReferenceValue = FindChild<Image>(preview, "PreviewArm");
            serializedHud.FindProperty("previewBowImage").objectReferenceValue = FindChild<Image>(preview, "PreviewBow");

            SerializedProperty upgradeRowsProperty = serializedHud.FindProperty("upgradeRows");
            upgradeRowsProperty.arraySize = 2;
            SetUpgradeRow(upgradeRowsProperty.GetArrayElementAtIndex(0), upgradeAttack, PrototypeUpgradeType.Attack);
            SetUpgradeRow(upgradeRowsProperty.GetArrayElementAtIndex(1), upgradeHealth, PrototypeUpgradeType.Health);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            serializedHud.FindProperty("debugPanel").objectReferenceValue = debugPanel;
            serializedHud.FindProperty("debugStageInput").objectReferenceValue = FindChild<TMP_InputField>(debugPanel, "DebugStageInput");
            serializedHud.FindProperty("debugStatusText").objectReferenceValue = FindChild<TMP_Text>(debugPanel, "DebugStatusText");
            serializedHud.FindProperty("debugJumpButton").objectReferenceValue = FindChild<Button>(debugPanel, "DebugJumpButton");
#endif

            serializedHud.FindProperty("battlePanel").objectReferenceValue = battlePanel;
            serializedHud.FindProperty("playerHealthLabelText").objectReferenceValue = FindChild<TMP_Text>(playerHealth, "LabelText");
            serializedHud.FindProperty("playerHealthFill").objectReferenceValue = FindChild<Image>(playerHealth, "Fill");
            serializedHud.FindProperty("playerHealthValueText").objectReferenceValue = FindChild<TMP_Text>(playerHealth, "ValueText");
            serializedHud.FindProperty("enemyHealthLabelText").objectReferenceValue = FindChild<TMP_Text>(enemyHealth, "LabelText");
            serializedHud.FindProperty("enemyHealthFill").objectReferenceValue = FindChild<Image>(enemyHealth, "Fill");
            serializedHud.FindProperty("enemyHealthValueText").objectReferenceValue = FindChild<TMP_Text>(enemyHealth, "ValueText");
            serializedHud.FindProperty("battleStatusText").objectReferenceValue = FindChild<TMP_Text>(battlePanel, "StatusText");
            serializedHud.FindProperty("battleStageInfoText").objectReferenceValue = FindChild<TMP_Text>(battlePanel, "StageInfoText");
            serializedHud.FindProperty("aimInfoPanel").objectReferenceValue = aimInfoPanel;
            serializedHud.FindProperty("aimInfoText").objectReferenceValue = FindChild<TMP_Text>(aimInfoPanel, "AimInfoText");
            serializedHud.FindProperty("powerGaugeRoot").objectReferenceValue = powerGaugeRoot;
            serializedHud.FindProperty("powerGaugeFill").objectReferenceValue = powerGaugeFillImage;
            serializedHud.FindProperty("powerGaugeDragHint").objectReferenceValue = dragHintPanelImage;
            serializedHud.FindProperty("playerTurnBadge").objectReferenceValue = playerTurnBadge;
            serializedHud.FindProperty("enemyTurnBadge").objectReferenceValue = enemyTurnBadge;
            serializedHud.FindProperty("turnBannerText").objectReferenceValue = FindChild<TMP_Text>(battlePanel, "TurnBannerText");
            serializedHud.FindProperty("hitFlashOverlay").objectReferenceValue = hitFlashOverlay;
            serializedHud.FindProperty("buffText").objectReferenceValue = FindChild<TMP_Text>(battlePanel, "BuffText");
            serializedHud.FindProperty("itemBarRoot").objectReferenceValue = itemBar.GetComponent<RectTransform>();
            serializedHud.FindProperty("itemButtonTemplate").objectReferenceValue = itemTemplate.GetComponent<Button>();
            serializedHud.FindProperty("helperButton").objectReferenceValue = helperButton.GetComponent<Button>();
            serializedHud.FindProperty("helperButtonText").objectReferenceValue = FindChild<TMP_Text>(helperButton, "Label");
            serializedHud.FindProperty("skillButton").objectReferenceValue = skillButton.GetComponent<Button>();
            serializedHud.FindProperty("skillButtonText").objectReferenceValue = FindChild<TMP_Text>(skillButton, "Label");
            serializedHud.FindProperty("opponentIndicator").objectReferenceValue = opponentIndicator.GetComponent<RectTransform>();
            serializedHud.FindProperty("opponentIndicatorText").objectReferenceValue = FindChild<TMP_Text>(opponentIndicator, "IndicatorText");

            serializedHud.FindProperty("settlementPanel").objectReferenceValue = settlementPanel;
            serializedHud.FindProperty("settlementTitleText").objectReferenceValue = FindChild<TMP_Text>(settlementBox, "TitleText");
            serializedHud.FindProperty("settlementDetailText").objectReferenceValue = FindChild<TMP_Text>(settlementBox, "DetailText");
            serializedHud.FindProperty("settlementRewardText").objectReferenceValue = FindChild<TMP_Text>(settlementBox, "RewardText");
            serializedHud.FindProperty("retryButton").objectReferenceValue = FindChild<Button>(settlementBox, "RetryButton");
            serializedHud.FindProperty("homeButton").objectReferenceValue = FindChild<Button>(settlementBox, "HomeButton");

            serializedHud.FindProperty("pauseButton").objectReferenceValue = FindChild<Button>(battlePanel, "PauseButton");
            serializedHud.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            serializedHud.FindProperty("resumeButton").objectReferenceValue = FindChild<Button>(pauseBox, "ResumeButton");
            serializedHud.FindProperty("pauseRetryButton").objectReferenceValue = FindChild<Button>(pauseBox, "PauseRetryButton");
            serializedHud.FindProperty("pauseHomeButton").objectReferenceValue = FindChild<Button>(pauseBox, "PauseHomeButton");
            serializedHud.ApplyModifiedPropertiesWithoutUndo();

            // Home starts visible, battle panel hidden until HideHome is called.
            battlePanel.SetActive(false);

            GameObject saved = SavePrefab(root, HudPrefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateUpgradeRow(GameObject parent, string name, PrototypeUpgradeType upgradeType, string label)
        {
            GameObject row = CreateUiChild(parent, name);
            CreateUiImage(row, "Background", new Color(0.02f, 0.05f, 0.08f, 0.58f));
            StretchInside(row, "Background");

            CreateUiText(row, "LabelText", label, 20, TextAlignmentOptions.Left, Color.white);
            PlaceUiText(row, "LabelText", new Vector2(12f, 12f), new Vector2(240f, 30f));
            CreateUiText(row, "CostText", "0铜钱/0材料", 20, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.5f));
            PlaceUiText(row, "CostText", new Vector2(250f, 12f), new Vector2(140f, 30f));
            CreateUiButton(row, "Button", "升级", 90f, 32f, new Color(0.2f, 0.45f, 0.5f), Color.white);
            PlaceUiChild(row, "Button", new Vector2(398f, 10f), new Vector2(90f, 32f));
            return row;
        }

        /// <summary>
        /// Builds a health bar block anchored to a screen corner. <paramref name="alignRight"/>
        /// anchors the block to the top-right corner (enemy), otherwise to the top-left
        /// (player). The whole block is a single 330x48 rect so the label, background,
        /// fill and value stack cleanly without overlap.
        /// </summary>
        private static GameObject CreateHealthBlock(GameObject parent, string name, string label, bool alignRight)
        {
            GameObject block = CreateUiChild(parent, name);
            RectTransform blockRect = (RectTransform)block.transform;
            // Anchor to top-left or top-right corner with a fixed size, inset from edges.
            if (alignRight)
            {
                blockRect.anchorMin = new Vector2(1f, 1f);
                blockRect.anchorMax = new Vector2(1f, 1f);
                blockRect.pivot = new Vector2(1f, 1f);
                blockRect.anchoredPosition = new Vector2(-24f, -34f);
            }
            else
            {
                blockRect.anchorMin = new Vector2(0f, 1f);
                blockRect.anchorMax = new Vector2(0f, 1f);
                blockRect.pivot = new Vector2(0f, 1f);
                blockRect.anchoredPosition = new Vector2(24f, -34f);
            }
            blockRect.sizeDelta = new Vector2(330f, 52f);

            // Background bar fills the bottom 26px of the block.
            CreateUiImage(block, "Background", new Color(0.02f, 0.04f, 0.06f, 0.74f));
            RectTransform bgRect = (RectTransform)block.transform.Find("Background");
            bgRect.anchorMin = new Vector2(0f, 0f);
            bgRect.anchorMax = new Vector2(1f, 0f);
            bgRect.pivot = new Vector2(0.5f, 0f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(0f, 26f);

            // Fill (horizontal Filled image) inset 3px inside the background bar.
            // Anchored to the same bottom strip as Background, not the whole block.
            GameObject fill = CreateUiChild(block, "Fill");
            RectTransform fillRect = (RectTransform)fill.transform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 0f);
            fillRect.pivot = new Vector2(0.5f, 0f);
            fillRect.anchoredPosition = new Vector2(0f, 3f);
            fillRect.sizeDelta = new Vector2(-6f, 20f);
            Image fillImage = fill.AddComponent<Image>();
            // A Filled-type Image requires a sprite to crop by fillAmount; without
            // one Unity renders the full rect and ignores fillAmount, so the bar
            // would show a fixed full value while the number text still changed.
            fillImage.sprite = LoadSprite(SquareSpritePath);
            fillImage.color = new Color(0.2f, 0.82f, 0.45f);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 1f;

            // Label above the bar (top 22px of the block). Created AFTER the bar
            // images so it draws on top of them (uGUI renders in hierarchy order).
            CreateUiText(block, "LabelText", label, 20, TextAlignmentOptions.Left, new Color(0.95f, 0.86f, 0.55f));
            RectTransform labelRect = (RectTransform)block.transform.Find("LabelText");
            labelRect.anchorMin = new Vector2(0f, 1f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.pivot = new Vector2(0.5f, 1f);
            labelRect.anchoredPosition = new Vector2(0f, 0f);
            labelRect.sizeDelta = new Vector2(0f, 22f);

            // Value text centered inside the bar.
            CreateUiText(block, "ValueText", "0/0", 18, TextAlignmentOptions.Center, Color.white);
            RectTransform valueRect = (RectTransform)block.transform.Find("ValueText");
            valueRect.anchorMin = new Vector2(0f, 0f);
            valueRect.anchorMax = new Vector2(1f, 0f);
            valueRect.pivot = new Vector2(0.5f, 0f);
            valueRect.anchoredPosition = Vector2.zero;
            valueRect.sizeDelta = new Vector2(0f, 26f);

            return block;
        }

        private static GameObject CreateItemButton(GameObject parent, string name, string label, Color backgroundColor)
        {
            GameObject button = CreateUiChild(parent, name);
            LayoutElement layout = button.AddComponent<LayoutElement>();
            layout.minWidth = 112f;
            layout.minHeight = 38f;
            layout.preferredWidth = 112f;
            layout.preferredHeight = 38f;

            Image background = button.AddComponent<Image>();
            background.color = backgroundColor;

            Button buttonComponent = button.AddComponent<Button>();
            ColorBlock colors = buttonComponent.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            buttonComponent.colors = colors;
            buttonComponent.targetGraphic = background;

            CreateUiText(button, "Label", label, 20, TextAlignmentOptions.Center, Color.white);
            StretchInside(button, "Label");
            return button;
        }

        private static void SetUpgradeRow(SerializedProperty rowProperty, GameObject rowObject, PrototypeUpgradeType upgradeType)
        {
            rowProperty.FindPropertyRelative("upgradeType").enumValueIndex = (int)upgradeType;
            rowProperty.FindPropertyRelative("labelText").objectReferenceValue = FindChild<TMP_Text>(rowObject, "LabelText");
            rowProperty.FindPropertyRelative("costText").objectReferenceValue = FindChild<TMP_Text>(rowObject, "CostText");
            rowProperty.FindPropertyRelative("button").objectReferenceValue = FindChild<Button>(rowObject, "Button");
        }

        // ---------- uGUI construction helpers ----------

        private static GameObject CreateUiChild(GameObject parent, string name)
        {
            GameObject child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        private static void Anchor(
            GameObject target,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            RectTransform rect = (RectTransform)target.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static void Stretch(GameObject target)
        {
            Anchor(target, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        private static void StretchInside(GameObject parent, string childName)
        {
            Transform child = parent.transform.Find(childName);
            if (child == null) return;

            Stretch(child.gameObject);
        }

        private static void PlaceUiChild(GameObject parent, GameObject child, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            RectTransform rect = (RectTransform)child.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
        }

        private static void PlaceUiChild(GameObject parent, string childName, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            Transform child = parent.transform.Find(childName);
            if (child == null) return;

            PlaceUiChild(parent, child.gameObject, anchoredPosition, sizeDelta);
        }

        private static void PlaceUiImage(GameObject parent, string childName, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            Transform child = parent.transform.Find(childName);
            if (child == null) return;

            PlaceUiChild(parent, child.gameObject, anchoredPosition, sizeDelta);
        }

        private static void PlaceUiText(GameObject parent, string childName, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            Transform child = parent.transform.Find(childName);
            if (child == null) return;

            PlaceUiChild(parent, child.gameObject, anchoredPosition, sizeDelta);

            // TMP ignores an externally-set sizeDelta on the next layout pass and
            // recomputes a preferred size from the glyphs, which makes adjacent text
            // elements overlap. Pin the text box so it stays exactly where placed:
            // disable wrapping, disable auto-sizing, and overflow instead of growing.
            TMP_Text text = child.GetComponent<TMP_Text>();
            if (text != null)
            {
                text.enableWordWrapping = false;
                text.overflowMode = TextOverflowModes.Overflow;
                text.enableAutoSizing = false;
                text.raycastTarget = false;
            }
        }

        private static Image CreateUiImage(GameObject parent, string name, Color color)
        {
            GameObject child = CreateUiChild(parent, name);
            Image image = child.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateUiText(
            GameObject parent,
            string name,
            string content,
            float fontSize,
            TextAlignmentOptions alignment,
            Color color)
        {
            GameObject child = CreateUiChild(parent, name);
            TMP_Text text = child.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.fontStyle = FontStyles.Bold;
            TMP_FontAsset hudFont = EnsureChineseFontAsset();
            if (hudFont != null)
            {
                text.font = hudFont;
            }

            return text;
        }

        private static Button CreateUiButton(
            GameObject parent,
            string name,
            string label,
            float width,
            float height,
            Color backgroundColor,
            Color textColor)
        {
            GameObject child = CreateUiChild(parent, name);
            RectTransform rect = (RectTransform)child.transform;
            rect.sizeDelta = new Vector2(width, height);

            Image background = child.AddComponent<Image>();
            background.color = backgroundColor;

            Button button = child.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.55f);
            button.colors = colors;
            button.targetGraphic = background;

            CreateUiText(child, "Label", label, Mathf.Min(22f, height * 0.55f), TextAlignmentOptions.Center, textColor);
            StretchInside(child, "Label");
            return button;
        }

        private static TMP_InputField CreateUiInputField(GameObject parent, string name, string content)
        {
            GameObject child = CreateUiChild(parent, name);
            RectTransform rect = (RectTransform)child.transform;
            rect.sizeDelta = new Vector2(90f, 30f);

            Image background = child.AddComponent<Image>();
            background.color = new Color(0.1f, 0.12f, 0.14f);

            TMP_Text placeholder = CreateUiText(child, "Placeholder", content, 18, TextAlignmentOptions.Center,
                new Color(0.6f, 0.6f, 0.6f));
            StretchInside(child, "Placeholder");

            TMP_Text textArea = CreateUiText(child, "Text", content, 18, TextAlignmentOptions.Center, Color.white);
            StretchInside(child, "Text");

            TMP_InputField inputField = child.AddComponent<TMP_InputField>();
            inputField.textViewport = rect;
            inputField.textComponent = textArea;
            inputField.placeholder = placeholder;
            inputField.text = content;
            inputField.characterLimit = 3;
            inputField.contentType = TMP_InputField.ContentType.IntegerNumber;
            return inputField;
        }

        private static T FindChild<T>(GameObject parent, string path) where T : Component
        {
            Transform child = parent.transform.Find(path);
            return child != null ? child.GetComponent<T>() : null;
        }

        private static void BuildScene(
            GameObject projectilePrefab,
            GameObject playerPrefab,
            GameObject enemyPrefab,
            GameObject helperPrefab,
            GameObject environmentPrefab,
            GameObject hudPrefab,
            Material lineMaterial,
            Material particleMaterial,
            Sprite pulseRing,
            Sprite bonusFrame,
            Sprite square,
            Sprite hardCircle)
        {
            Directory.CreateDirectory("Assets/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cameraObject = new GameObject("Battle Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4.2f;
            camera.transform.position = new Vector3(-4.5f, 0.6f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.06f, 0.13f, 0.2f);

            // uGUI needs an EventSystem for button input.
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject eventSystemObject = new GameObject("EventSystem");
                eventSystemObject.AddComponent<EventSystem>();
                eventSystemObject.AddComponent<StandaloneInputModule>();
            }

            GameObject bootstrapObject = new GameObject("BattlePrototypeBootstrap");
            BattlePrototypeBootstrap bootstrap = bootstrapObject.AddComponent<BattlePrototypeBootstrap>();

            GameObject environment = (GameObject)PrefabUtility.InstantiatePrefab(environmentPrefab, bootstrapObject.transform);

            SerializedObject serializedBootstrap = new SerializedObject(bootstrap);
            serializedBootstrap.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab.GetComponent<Projectile>();
            serializedBootstrap.FindProperty("playerCombatantPrefab").objectReferenceValue = playerPrefab.GetComponent<Combatant>();
            serializedBootstrap.FindProperty("enemyCombatantPrefab").objectReferenceValue = enemyPrefab.GetComponent<Combatant>();
            serializedBootstrap.FindProperty("helperPrefab").objectReferenceValue = helperPrefab.transform;
            serializedBootstrap.FindProperty("trajectoryLineMaterial").objectReferenceValue = lineMaterial;
            serializedBootstrap.FindProperty("vfxParticleMaterial").objectReferenceValue = particleMaterial;
            serializedBootstrap.FindProperty("pulseRingSprite").objectReferenceValue = pulseRing;
            serializedBootstrap.FindProperty("bonusZoneFrameSprite").objectReferenceValue = bonusFrame;
            serializedBootstrap.FindProperty("terrainSquareSprite").objectReferenceValue = square;
            serializedBootstrap.FindProperty("terrainHardCircleSprite").objectReferenceValue = hardCircle;
            serializedBootstrap.FindProperty("battleCamera").objectReferenceValue = camera;
            serializedBootstrap.FindProperty("hudPrefab").objectReferenceValue = hudPrefab != null
                ? hudPrefab.GetComponent<BattleHud>()
                : null;
            serializedBootstrap.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
            };

            PlayerSettings.companyName = "BurstDuel";
            PlayerSettings.productName = "爆裂高手";

            Debug.Log($"[PrototypeSceneBuilder] Scene rebuilt: {ScenePath} (environment instance: {environment.name}, hud: {hudPrefab?.name})");
        }

        private static Transform CreateChild(Transform parent, string name)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static void CreateVisual(
            Transform parent,
            string name,
            Sprite sprite,
            Vector2 size,
            Vector3 localPosition,
            Color color,
            int sortingOrder,
            CombatantPartKind combatantPart = CombatantPartKind.None,
            TerrainPartKind terrainPart = TerrainPartKind.None)
        {
            GameObject visual = CreateChild(parent, name).gameObject;
            visual.transform.localPosition = localPosition;
            visual.transform.localScale = new Vector3(size.x, size.y, 1f);

            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;

            if (combatantPart != CombatantPartKind.None)
            {
                var combatantMarker = visual.AddComponent<CombatantVisualPart>();
                combatantMarker.Kind = combatantPart;
            }

            if (terrainPart != TerrainPartKind.None)
            {
                var terrainMarker = visual.AddComponent<TerrainVisualPart>();
                terrainMarker.Kind = terrainPart;
            }
        }

        /// <summary>
        /// Far-background roofline for the lilong street: a simple flat block
        /// with a slightly darker capping strip, standing in for tiled roofs.
        /// Built from rectangles only — no perspective, no detail.
        /// </summary>
        private static void BuildRoofline(Transform parent, Sprite square, float x, float height, Color color)
        {
            Transform group = CreateChild(parent, "Roofline " + x.ToString("0.0"));
            group.localPosition = new Vector3(x, -0.2f, 0f);

            Color cap = Color.Lerp(color, new Color(0f, 0f, 0f), 0.14f);
            CreateVisual(group, "Body", square, new Vector2(5.4f, height), new Vector3(0f, height * 0.5f - 1.2f, 0f), color, -8, terrainPart: TerrainPartKind.MountainFar);
            CreateVisual(group, "Roof Cap", square, new Vector2(5.1f, 0.24f), new Vector3(0f, height - 1.06f, 0f), cap, -8, terrainPart: TerrainPartKind.MountainFar);

            // Water tank + chimney: two small shapes that break the flat top
            // so the skyline is not a single dead horizontal line.
            CreateVisual(group, "Water Tank", square, new Vector2(0.56f, 0.5f), new Vector3(-1.15f, height - 0.69f, 0f), cap, -8, terrainPart: TerrainPartKind.MountainFar);
            CreateVisual(group, "Chimney", square, new Vector2(0.26f, 0.4f), new Vector3(1.35f, height - 0.75f, 0f), cap, -8, terrainPart: TerrainPartKind.MountainFar);
        }

        /// <summary>
        /// Mid-layer shikumen townhouse, drawn straight-on like a stage flat.
        /// Body, cornice band, a dark doorway and two windows — enough geometry
        /// to read as "building" while staying inside the flat-colour rules.
        /// </summary>
        private static void BuildShikumenFacade(Transform parent, Sprite square, Sprite circle, float x, Color baseColor)
        {
            Transform group = CreateChild(parent, "Facade " + x.ToString("0.0"));
            group.localPosition = new Vector3(x, 0f, 0f);

            Color shadow = Color.Lerp(baseColor, new Color(0f, 0f, 0f), 0.13f);
            // Shikumen are tall and narrow (2-3 storeys, roughly 1:2.5 w:h).
            // Keeping them narrow matters: wide blocks merge into one wall and
            // swallow the door and window detail that makes them readable.
            const float bodyHeight = 4.6f;
            const float bodyWidth = 3.9f;
            const float groundY = -1.2f;

            // Body + a darker plinth so the base grounds into the paving.
            CreateVisual(group, "Body", square, new Vector2(bodyWidth, bodyHeight), new Vector3(0f, groundY + bodyHeight * 0.5f, 0f), baseColor, -6, terrainPart: TerrainPartKind.MountainNear);
            CreateVisual(group, "Plinth", square, new Vector2(bodyWidth + 0.16f, 0.5f), new Vector3(0f, groundY - 0.25f, 0f), shadow, -6, terrainPart: TerrainPartKind.MountainNear);
            CreateVisual(group, "Cornice", square, new Vector2(bodyWidth + 0.44f, 0.26f), new Vector3(0f, groundY + bodyHeight + 0.13f, 0f), shadow, -6, terrainPart: TerrainPartKind.MountainNear);

            // Upper balcony rail: three thin bars, the signature shikumen read.
            for (int i = -1; i <= 1; i++)
            {
                CreateVisual(group, "Rail Bar " + i, square, new Vector2(0.1f, 0.5f), new Vector3(i * 0.78f, groundY + 1.92f, 0f), shadow, -5, terrainPart: TerrainPartKind.MountainNear);
            }
            CreateVisual(group, "Rail Top", square, new Vector2(1.98f, 0.12f), new Vector3(0f, groundY + 2.16f, 0f), shadow, -5, terrainPart: TerrainPartKind.MountainNear);

            // Doorway — the darkest note on the facade, reads as depth.
            CreateVisual(group, "Doorway", square, new Vector2(0.86f, 1.5f), new Vector3(0f, groundY + 0.75f, 0f), BurstPalette.DoorWood, -5, terrainPart: TerrainPartKind.MountainNear);
            CreateVisual(group, "Door Lintel", square, new Vector2(1.08f, 0.12f), new Vector3(0f, groundY + 1.55f, 0f), shadow, -5, terrainPart: TerrainPartKind.MountainNear);

            // Two upper windows with a circular muntin, purely decorative.
            CreateVisual(group, "Window Left Frame", square, new Vector2(0.78f, 0.86f), new Vector3(0f, groundY + 3.9f, 0f), shadow, -5, terrainPart: TerrainPartKind.MountainNear);
            CreateVisual(group, "Window Left", square, new Vector2(0.58f, 0.62f), new Vector3(0f, groundY + 3.9f, 0f), BurstPalette.DoorWood, -4, terrainPart: TerrainPartKind.MountainNear);
            CreateVisual(group, "Window Right Frame", square, new Vector2(0.78f, 0.86f), new Vector3(0f, groundY + 2.85f, 0f), shadow, -5, terrainPart: TerrainPartKind.MountainNear);
            CreateVisual(group, "Window Right", circle, new Vector2(0.56f, 0.56f), new Vector3(0f, groundY + 2.85f, 0f), BurstPalette.DoorWood, -4, terrainPart: TerrainPartKind.MountainNear);
        }

        private static void CreateHitZone(
            Transform parent,
            string name,
            Vector2 size,
            Vector3 localPosition,
            Combatant owner,
            HitZoneType zoneType,
            float damageMultiplier)
        {
            GameObject part = CreateChild(parent, name).gameObject;
            part.transform.localPosition = localPosition;

            BoxCollider2D collider = part.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = size;

            HitZone hitZone = part.AddComponent<HitZone>();
            hitZone.Configure(owner, zoneType, damageMultiplier);
        }

        private static GameObject SavePrefab(GameObject instance, string path)
        {
            return PrefabUtility.SaveAsPrefabAssetAndConnect(instance, path, InteractionMode.AutomatedAction);
        }
    }
}
