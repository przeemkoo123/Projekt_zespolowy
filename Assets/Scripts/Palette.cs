using UnityEngine;

/// <summary>
/// Single source of truth for Shadowblade's gothic action-RPG palette,
/// derived from the Don't Starve-inspired sprites and textures.
/// </summary>
public static class Palette
{
    public static readonly Color VoidInk = FromHex(0x11, 0x10, 0x14);
    public static readonly Color VoidInkScrim = FromHex(0x11, 0x10, 0x14, 0.82f);
    public static readonly Color VoidInkSoft = FromHex(0x11, 0x10, 0x14, 0.55f);
    public static readonly Color CharcoalEarth = FromHex(0x1E, 0x1D, 0x19);
    public static readonly Color CharcoalPanel = FromHex(0x1E, 0x1D, 0x19, 0.94f);
    public static readonly Color SlateStone = FromHex(0x3C, 0x3B, 0x38);
    public static readonly Color SlateStoneSoft = FromHex(0x3C, 0x3B, 0x38, 0.72f);
    public static readonly Color PineShadow = FromHex(0x1E, 0x2B, 0x20);

    public static readonly Color BoneParchment = FromHex(0xE4, 0xDC, 0xC8);
    public static readonly Color MutedBone = FromHex(0xA6, 0x9E, 0x8C);
    public static readonly Color EmberGold = FromHex(0xF2, 0xA9, 0x3B);
    public static readonly Color EmberFlame = FromHex(0xFF, 0x6A, 0x26);
    public static readonly Color CrimsonBlood = FromHex(0xC9, 0x3B, 0x3B);
    public static readonly Color CrimsonBright = FromHex(0xE6, 0x45, 0x3A);
    public static readonly Color ArcaneViolet = FromHex(0x9B, 0x4D, 0xFF);
    public static readonly Color MoonCyan = FromHex(0x4D, 0xD2, 0xFF);
    public static readonly Color HealEmerald = FromHex(0x4C, 0xC9, 0x7A);

    public static readonly Color MoonlightKey = FromHex(0xA9, 0xBF, 0xE0);
    public static readonly Color LanternWarm = FromHex(0xE8, 0xC6, 0x90);
    public static readonly Color GroundTint = FromHex(0xF2, 0xED, 0xE0);
    public static readonly Color AmbientSky = FromHex(0x2A, 0x32, 0x48);
    public static readonly Color AmbientEquator = FromHex(0x1F, 0x1D, 0x24);
    public static readonly Color AmbientGround = FromHex(0x12, 0x10, 0x0E);

    public static readonly Color UnlitEmber = FromHex(0x66, 0x5E, 0x54);
    public static readonly Color OpenedWood = FromHex(0x78, 0x6E, 0x62);
    public static readonly Color HurtFlash = FromHex(0xFF, 0x8A, 0x7A);
    public static readonly Color SpritePreserve = new Color(1f, 1f, 1f, 1f);
    public static readonly Color Transparent = new Color(0f, 0f, 0f, 0f);

    public static Color WithAlpha(Color color, float alpha)
    {
        color.a = Mathf.Clamp01(alpha);
        return color;
    }

    public static Color ForRarity(ItemRarity rarity)
    {
        switch (rarity)
        {
            case ItemRarity.Rare: return MoonCyan;
            case ItemRarity.Epic: return ArcaneViolet;
            case ItemRarity.Legendary: return EmberGold;
            default: return BoneParchment;
        }
    }

    private static Color FromHex(byte r, byte g, byte b, float a = 1f)
    {
        return new Color(r / 255f, g / 255f, b / 255f, a);
    }
}
