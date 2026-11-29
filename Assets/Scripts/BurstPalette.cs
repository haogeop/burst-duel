using UnityEngine;

namespace BurstDuel
{
    /// <summary>
    /// Single source of truth for the game's colour language.
    ///
    /// Art direction: flat minimalist cartoon (see ArtConcept/). Rules that the
    /// rest of the codebase relies on:
    ///   - Every surface is ONE flat colour plus at most ONE darker shadow shape.
    ///     No gradients, no texture, no outlines.
    ///   - Characters carry no facial features; faces are a blank skin shape
    ///     with a hair block on top.
    ///   - Backgrounds are straight-on flat elevations (no perspective), built
    ///     from 2-3 paper-cutout depth layers.
    ///   - Palette stays low-saturation; warm ochre/orange is reserved for
    ///     accents (lanterns, awnings, banner cloth) so the eye lands on the
    ///     fighters first.
    ///
    /// All colours are authored in sRGB hex and converted once at load so the
    /// literals in code stay readable and match the concept art exactly.
    /// </summary>
    public static class BurstPalette
    {
        /// <summary>Converts a hex literal (RRGGBB) to a Color. Alpha defaults to 1.</summary>
        public static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out Color parsed);
            parsed.a = alpha;
            return parsed;
        }

        // --- Characters -----------------------------------------------------
        // Ink indigo long-changshan + waistcoat (cool, heavy silhouette).
        public static readonly Color ChangshanBase = Hex("2E3949");
        public static readonly Color ChangshanShadow = Hex("222B39");
        public static readonly Color ChangshanTrim = Hex("3D4A5C");

        // Warm sand zhongshan suit / jacket (light, reads clearly at distance).
        public static readonly Color ZhongshanBase = Hex("C9B28C");
        public static readonly Color ZhongshanShadow = Hex("A8906C");
        public static readonly Color ZhongshanTrim = Hex("E0D2B4");

        // Shared body tones.
        public static readonly Color Skin = Hex("E4B183");
        public static readonly Color SkinShadow = Hex("C79365");
        public static readonly Color Hair = Hex("2A2622");

        // Weapon / projectile accent — the one hot colour on the character.
        public static readonly Color Weapon = Hex("D98A3A");
        public static readonly Color Trousers = Hex("3A4453");

        // Player vs enemy must stay distinguishable even in greyscale.
        // Player = warm sand, Enemy = cool indigo.
        public static readonly Color PlayerBody = ZhongshanBase;
        public static readonly Color PlayerBodyShadow = ZhongshanShadow;
        public static readonly Color PlayerTrim = ZhongshanTrim;
        public static readonly Color PlayerLegs = Hex("6B6250");

        public static readonly Color EnemyBody = ChangshanBase;
        public static readonly Color EnemyBodyShadow = ChangshanShadow;
        public static readonly Color EnemyTrim = ChangshanTrim;
        public static readonly Color EnemyLegs = Hex("2A3340");

        // --- Li Yunlong (player) ---
        // 八路军洗旧灰布军装 + 红星棉帽 + 绑腿。低饱和土灰，一眼认出是那个糙汉团长。
        public static readonly Color LiYunlongUniform = Hex("6E6E66");   // 洗旧的灰布军装
        public static readonly Color LiYunlongUniformDark = Hex("5A5A52"); // 阴影/袖子深灰
        public static readonly Color LiYunlongCap = Hex("4A4A44");        // 灰棉军帽
        public static readonly Color LiYunlongStar = Hex("C0392B");       // 帽上红星
        public static readonly Color LiYunlongLeggings = Hex("5C5C54");   // 绑腿/裤
        public static readonly Color LiYunlongCannon = Hex("2F2F2B");     // 意大利炮炮身
        public static readonly Color LiYunlongCannonball = Hex("3A3A36"); // 炮弹

        // --- Environment: 1930s lilong street --------------------------------
        public static readonly Color Sky = Hex("AEBAC4");
        public static readonly Color RooftopFar = Hex("8E9CA8");

        // Mid layer: shikumen facades. Green + grey stone, deliberately muted
        // so the warm accents read as the only saturated notes.
        public static readonly Color FacadeGreen = Hex("7D8A70");
        public static readonly Color FacadeGreenShadow = Hex("68745C");
        public static readonly Color FacadeStone = Hex("9BA6A8");
        public static readonly Color FacadeStoneShadow = Hex("828D8F");
        public static readonly Color DoorWood = Hex("3C5145");

        // Front layer: paving.
        public static readonly Color Ground = Hex("9EA0A0");
        public static readonly Color GroundShadow = Hex("858787");
        public static readonly Color Platform = Hex("8A8C8C");

        // Haze band that separates the ground from the mid layer. Kept almost
        // white so it reads as depth rather than as a coloured strip.
        public static readonly Color Fog = Hex("C6CBCE", 0.5f);

        // --- Accents (the only saturated warm notes) -----------------------
        public static readonly Color Lantern = Hex("D98A3A");
        public static readonly Color Awning = Hex("B4703A");
        public static readonly Color BannerCloth = Hex("C08A82");
        public static readonly Color ClothPale = Hex("D6CDB8");

        // --- UI -------------------------------------------------------------
        public static readonly Color UiPanel = Hex("1E242C");
        public static readonly Color UiPanelSoft = Hex("2A323C", 0.82f);
        public static readonly Color UiText = Hex("EDE6D6");
        public static readonly Color UiTextDim = Hex("9AA0A6");
        public static readonly Color UiDanger = Hex("C1503C");
        public static readonly Color UiHealth = Hex("B8553F");
        public static readonly Color UiHealthBack = Hex("3A3230");
    }
}