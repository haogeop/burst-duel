using System.Collections.Generic;
using UnityEngine;

namespace BurstDuel.Battle
{
    public static class BattleVfxPreset
    {
        public const int GroundDustParticleCount = 12;
        public const int GroundSparkParticleCount = 10;
        public const int HitSparkParticleCount = 12;
        public const int BonusBurstParticleCount = 10;
        public const float MaxParticleLifetime = 0.72f;
        public const float GroundImpactDuration = 0.94f;
        public const float HitImpactDuration = 0.84f;
        public const float BonusBurstDuration = 0.84f;

        public static bool IsValid()
        {
            return GroundDustParticleCount > 0
                && GroundSparkParticleCount > 0
                && HitSparkParticleCount > 0
                && BonusBurstParticleCount > 0
                && MaxParticleLifetime > 0f
                && GroundImpactDuration > MaxParticleLifetime
                && HitImpactDuration > MaxParticleLifetime
                && BonusBurstDuration > MaxParticleLifetime;
        }
    }

    public sealed class BattleVfxController : MonoBehaviour
    {
        [SerializeField] private int maxConcurrentEffects = 16;

        [Header("Art Assets (optional, falls back to procedural)")]
        [SerializeField] private Material particleMaterialAsset;
        [SerializeField] private Sprite pulseRingSprite;

        private Texture2D particleTexture;
        private Sprite pulseSprite;

        private readonly List<GameObject> activeEffectRoots = new List<GameObject>();
        private Transform effectRoot;
        private Material particleMaterial;

        public void Bind(Transform root)
        {
            effectRoot = root != null ? root : transform;
            EnsureAssets();
        }

        public void ConfigureAssets(Material material, Sprite pulseSpriteAsset)
        {
            particleMaterialAsset = material;
            pulseRingSprite = pulseSpriteAsset;
            EnsureAssets();
        }

        public void PlayGroundImpact(Vector2 position, Vector2 normal)
        {
            EnsureAssets();

            GameObject effectRootObject = CreateEffectRoot("Ground Impact VFX", position);
            Vector2 safeNormal = normal.sqrMagnitude > 0.001f ? normal.normalized : Vector2.up;
            float normalAngle = Mathf.Atan2(safeNormal.y, safeNormal.x) * Mathf.Rad2Deg - 90f;

            CreateParticleBurst(
                effectRootObject.transform,
                "Ground Dust",
                BattleVfxPreset.GroundDustParticleCount,
                new Color(0.72f, 0.78f, 0.6f, 0.8f),
                new Color(0.36f, 0.48f, 0.4f, 0.18f),
                0.8f,
                1.9f,
                0.18f,
                0.4f,
                0.32f,
                0.72f,
                0.1f,
                42f,
                normalAngle,
                10);

            CreateParticleBurst(
                effectRootObject.transform,
                "Ground Sparks",
                BattleVfxPreset.GroundSparkParticleCount,
                new Color(1f, 0.94f, 0.4f, 1f),
                new Color(1f, 0.3f, 0.08f, 0.35f),
                2.3f,
                4.4f,
                0.055f,
                0.12f,
                0.18f,
                0.42f,
                0.68f,
                34f,
                normalAngle,
                12);

            CreatePulse(
                effectRootObject.transform,
                safeNormal * 0.03f,
                new Color(1f, 0.72f, 0.22f, 0.85f),
                new Vector3(0.18f, 0.18f, 1f),
                new Vector3(1.55f, 0.7f, 1f),
                0.5f,
                11);

            RegisterEffectRoot(effectRootObject, BattleVfxPreset.GroundImpactDuration);
        }

        public void PlayHitImpact(
            Vector2 position,
            bool headshot,
            bool shielded,
            HitReactionType reactionType = HitReactionType.Knockdown)
        {
            EnsureAssets();

            GameObject effectRootObject = CreateEffectRoot("Hit Impact VFX", position);
            bool launchReaction = reactionType == HitReactionType.Launch;
            bool staggerReaction = reactionType == HitReactionType.Stagger;
            Color primary = shielded
                ? new Color(0.38f, 0.92f, 1f, 1f)
                : launchReaction || headshot
                    ? new Color(1f, 0.98f, 0.66f, 1f)
                    : staggerReaction
                        ? new Color(1f, 0.48f, 0.16f, 0.95f)
                        : new Color(1f, 0.72f, 0.22f, 1f);
            Color secondary = shielded
                ? new Color(0.12f, 0.45f, 1f, 0.2f)
                : new Color(1f, 0.16f, 0.05f, 0.16f);

            CreateParticleBurst(
                effectRootObject.transform,
                "Hit Sparks",
                BattleVfxPreset.HitSparkParticleCount,
                primary,
                secondary,
                launchReaction ? 3.5f : staggerReaction ? 1.8f : headshot ? 3.1f : 2.4f,
                launchReaction ? 6.2f : staggerReaction ? 3.6f : headshot ? 5.6f : 4.5f,
                launchReaction ? 0.09f : staggerReaction ? 0.045f : headshot ? 0.08f : 0.06f,
                launchReaction ? 0.18f : staggerReaction ? 0.1f : headshot ? 0.16f : 0.12f,
                0.18f,
                launchReaction ? 0.58f : staggerReaction ? 0.34f : headshot ? 0.52f : 0.42f,
                shielded ? 0.08f : 0.42f,
                360f,
                -90f,
                14);

            CreatePulse(
                effectRootObject.transform,
                Vector2.zero,
                new Color(
                    primary.r,
                    primary.g,
                    primary.b,
                    launchReaction ? 0.98f : staggerReaction ? 0.66f : headshot ? 0.95f : 0.78f),
                new Vector3(0.12f, 0.12f, 1f),
                new Vector3(
                    launchReaction ? 1.3f : staggerReaction ? 0.68f : headshot ? 1.15f : 0.84f,
                    launchReaction ? 1.3f : staggerReaction ? 0.68f : headshot ? 1.15f : 0.84f,
                    1f),
                launchReaction ? 0.48f : staggerReaction ? 0.25f : headshot ? 0.42f : 0.32f,
                15);

            if (shielded)
            {
                CreatePulse(
                    effectRootObject.transform,
                    Vector2.zero,
                    new Color(0.28f, 0.86f, 1f, 0.7f),
                    new Vector3(0.32f, 0.32f, 1f),
                    new Vector3(1.35f, 1.35f, 1f),
                    0.58f,
                    13);
            }

            RegisterEffectRoot(effectRootObject, BattleVfxPreset.HitImpactDuration);
        }

        /// <summary>
        /// Cannon muzzle flash + smoke puff. Fired the instant the player's 意大利炮
        /// goes off. A bright outward cone (fire) plus a slow billowing grey plume
        /// (smoke) sells the "cannon" instead of a bow shot.
        /// </summary>
        public void PlayMuzzleFlash(Vector2 position, Vector2 direction)
        {
            EnsureAssets();

            GameObject effectRootObject = CreateEffectRoot("Muzzle Flash VFX", position);
            Vector2 safeDir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            float dirAngle = Mathf.Atan2(safeDir.y, safeDir.x) * Mathf.Rad2Deg;

            // Fire cone: hot yellow-orange spray blasting forward out of the muzzle.
            CreateParticleBurst(
                effectRootObject.transform,
                "Muzzle Fire",
                16,
                new Color(1f, 0.92f, 0.35f, 1f),
                new Color(1f, 0.28f, 0.05f, 0.3f),
                3.4f,
                6.8f,
                0.08f,
                0.2f,
                0.06f,
                0.22f,
                -0.3f,
                36f,
                dirAngle,
                18);

            // Smoke plume: slow grey puffs that linger and drift up, reading as
            // black-powder smoke rather than a bright spark.
            CreateParticleBurst(
                effectRootObject.transform,
                "Muzzle Smoke",
                12,
                new Color(0.62f, 0.62f, 0.6f, 0.55f),
                new Color(0.3f, 0.3f, 0.3f, 0.06f),
                0.7f,
                1.9f,
                0.16f,
                0.42f,
                0.5f,
                0.9f,
                -0.12f,
                55f,
                dirAngle,
                16);

            // A quick bright flash pulse right at the muzzle tip.
            CreatePulse(
                effectRootObject.transform,
                Vector2.zero,
                new Color(1f, 0.8f, 0.25f, 0.95f),
                new Vector3(0.22f, 0.22f, 1f),
                new Vector3(0.9f, 0.9f, 1f),
                0.22f,
                19);

            RegisterEffectRoot(effectRootObject, 0.6f);
        }

        public void PlayBonusZoneBurst(Vector2 position, int spreadCount)
        {
            EnsureAssets();

            GameObject effectRootObject = CreateEffectRoot("Bonus Zone Burst VFX", position);
            int particleCount = Mathf.Clamp(
                BattleVfxPreset.BonusBurstParticleCount + Mathf.Max(0, spreadCount - 2) * 2,
                BattleVfxPreset.BonusBurstParticleCount,
                18);

            CreateParticleBurst(
                effectRootObject.transform,
                "Bonus Burst",
                particleCount,
                new Color(0.36f, 1f, 0.86f, 1f),
                new Color(0.2f, 0.42f, 1f, 0.14f),
                1.8f,
                3.8f,
                0.06f,
                0.13f,
                0.22f,
                0.48f,
                0f,
                360f,
                -90f,
                16);

            float pulseScale = Mathf.Lerp(0.95f, 1.5f, Mathf.InverseLerp(2f, 5f, spreadCount));
            CreatePulse(
                effectRootObject.transform,
                Vector2.zero,
                new Color(0.32f, 1f, 0.86f, 0.85f),
                new Vector3(0.16f, 0.16f, 1f),
                new Vector3(pulseScale, pulseScale, 1f),
                0.46f,
                17);

            RegisterEffectRoot(effectRootObject, BattleVfxPreset.BonusBurstDuration);
        }

        private void Awake()
        {
            if (effectRoot == null)
            {
                effectRoot = transform;
            }

            EnsureAssets();
        }

        private void LateUpdate()
        {
            for (int i = activeEffectRoots.Count - 1; i >= 0; i--)
            {
                if (activeEffectRoots[i] == null)
                {
                    activeEffectRoots.RemoveAt(i);
                }
            }
        }

        private void EnsureAssets()
        {
            if (effectRoot == null)
            {
                effectRoot = transform;
            }

            if (particleMaterial == null)
            {
                particleMaterial = particleMaterialAsset != null
                    ? particleMaterialAsset
                    : CreateProceduralParticleMaterial();
            }

            if (pulseSprite == null)
            {
                pulseSprite = pulseRingSprite != null
                    ? pulseRingSprite
                    : CreateProceduralPulseSprite();
            }
        }

        private Material CreateProceduralParticleMaterial()
        {
            Shader shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            if (shader == null) return null;

            return new Material(shader)
            {
                name = "Battle VFX Particle Material",
                mainTexture = GetParticleTexture(),
            };
        }

        private GameObject CreateEffectRoot(string name, Vector2 position)
        {
            GameObject effect = new GameObject(name);
            effect.transform.SetParent(effectRoot);
            effect.transform.position = new Vector3(position.x, position.y, -0.25f);
            return effect;
        }

        private void RegisterEffectRoot(GameObject effect, float lifetime)
        {
            if (effect == null) return;

            activeEffectRoots.Add(effect);
            Destroy(effect, Mathf.Max(0.1f, lifetime));

            int safeLimit = Mathf.Max(4, maxConcurrentEffects);
            while (activeEffectRoots.Count > safeLimit)
            {
                GameObject oldest = activeEffectRoots[0];
                activeEffectRoots.RemoveAt(0);
                if (oldest != null)
                {
                    Destroy(oldest);
                }
            }
        }

        private void CreateParticleBurst(
            Transform parent,
            string name,
            int count,
            Color primaryColor,
            Color secondaryColor,
            float minSpeed,
            float maxSpeed,
            float minSize,
            float maxSize,
            float minLifetime,
            float maxLifetime,
            float gravity,
            float coneAngle,
            float rotationZ,
            int sortingOrder)
        {
            if (parent == null || particleMaterial == null || count <= 0) return;

            GameObject particleObject = new GameObject(name);
            particleObject.transform.SetParent(parent);
            particleObject.transform.localPosition = Vector3.zero;

            ParticleSystem particleSystem = particleObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particleSystem.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLifetime, maxLifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(primaryColor, secondaryColor);
            main.gravityModifier = gravity;
            main.maxParticles = count;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particleSystem.emission;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = particleSystem.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = coneAngle;
            shape.radius = 0.025f;
            shape.rotation = new Vector3(0f, 0f, rotationZ);

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(primaryColor, 0f),
                    new GradientColorKey(secondaryColor, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(Mathf.Clamp01(primaryColor.a), 0f),
                    new GradientAlphaKey(Mathf.Clamp01(secondaryColor.a), 0.72f),
                    new GradientAlphaKey(0f, 1f),
                });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystemRenderer particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.material = particleMaterial;
            particleRenderer.sortingOrder = sortingOrder;

            particleSystem.Emit(count);
            particleSystem.Play();
        }

        private void CreatePulse(
            Transform parent,
            Vector2 localPosition,
            Color color,
            Vector3 startScale,
            Vector3 endScale,
            float duration,
            int sortingOrder)
        {
            GameObject pulseObject = new GameObject("Animated Impact Pulse");
            pulseObject.transform.SetParent(parent);
            pulseObject.transform.localPosition = new Vector3(localPosition.x, localPosition.y, -0.02f);

            BattleVfxPulse pulse = pulseObject.AddComponent<BattleVfxPulse>();
            pulse.Configure(
                pulseSprite,
                color,
                startScale,
                endScale,
                duration,
                sortingOrder);
        }

        private Texture2D GetParticleTexture()
        {
            if (particleTexture != null) return particleTexture;

            const int textureSize = 32;
            particleTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                name = "Battle VFX Soft Particle",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            Vector2 center = new Vector2((textureSize - 1) * 0.5f, (textureSize - 1) * 0.5f);
            float radius = textureSize * 0.49f;
            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(1f - distance / radius);
                    particleTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
                }
            }

            particleTexture.Apply();
            return particleTexture;
        }

        private Sprite CreateProceduralPulseSprite()
        {
            const int textureSize = 64;
            Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                name = "Battle VFX Pulse Ring",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            Vector2 center = new Vector2((textureSize - 1) * 0.5f, (textureSize - 1) * 0.5f);
            float ringRadius = textureSize * 0.38f;
            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float ringDistance = Mathf.Abs(distance - ringRadius);
                    float alpha = Mathf.Clamp01(1f - ringDistance / 3.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
                }
            }

            texture.Apply();
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, textureSize, textureSize),
                new Vector2(0.5f, 0.5f),
                textureSize);
        }
    }

    public sealed class BattleVfxPulse : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private Color baseColor;
        private Vector3 startScale;
        private Vector3 endScale;
        private AnimationCurve scaleCurve;
        private AnimationCurve alphaCurve;
        private float duration;
        private float elapsed;

        public void Configure(
            Sprite sprite,
            Color color,
            Vector3 initialScale,
            Vector3 finalScale,
            float pulseDuration,
            int sortingOrder)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = sortingOrder;

            baseColor = color;
            startScale = initialScale;
            endScale = finalScale;
            duration = Mathf.Max(0.05f, pulseDuration);
            elapsed = 0f;
            scaleCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            alphaCurve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.22f, 0.86f),
                new Keyframe(1f, 0f));

            transform.localScale = startScale;
            spriteRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0f);
        }

        private void Update()
        {
            if (spriteRenderer == null) return;

            elapsed += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(elapsed / duration);
            float scaleProgress = scaleCurve.Evaluate(normalizedTime);
            float alpha = Mathf.Clamp01(alphaCurve.Evaluate(normalizedTime));

            transform.localScale = Vector3.LerpUnclamped(startScale, endScale, scaleProgress);
            spriteRenderer.color = new Color(
                baseColor.r,
                baseColor.g,
                baseColor.b,
                baseColor.a * alpha);

            if (normalizedTime >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
