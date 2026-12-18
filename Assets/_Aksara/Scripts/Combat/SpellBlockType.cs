using UnityEngine;

namespace Aksara.Combat
{
    public enum SpellBlockType
    {
        MultiShot3,
        Repeat2,
        Turn45,
        BounceBoost,
        ElementCrimson,
        ElementGlitch
    }

    public struct CompiledSpellConfig
    {
        public int projectileCount;
        public float spreadAngle;
        public int repeatCount;
        public float repeatDelay;
        public float launchYawOffset;
        public int maxBounces;
        public float speedMultiplier;
        public float damageMultiplier;
        public float kineticBonusPerBounce;
        public Color coreColor;
        public float cooldown;

        public static CompiledSpellConfig Default => new CompiledSpellConfig
        {
            projectileCount = 1,
            spreadAngle = 0f,
            repeatCount = 1,
            repeatDelay = 0.12f,
            launchYawOffset = 0f,
            maxBounces = 3,
            speedMultiplier = 1.0f,
            damageMultiplier = 1.0f,
            kineticBonusPerBounce = 0.25f,
            coreColor = new Color(0.235f, 0.91f, 1.0f, 1f), // Arcane Cyan #3CE8FF
            cooldown = 0.35f
        };
    }

    public static class SpellBlockMetadata
    {
        public static string GetShortLabel(SpellBlockType type) => type switch
        {
            SpellBlockType.MultiShot3     => "MULTI x3",
            SpellBlockType.Repeat2        => "REPEAT x2",
            SpellBlockType.Turn45         => "TURN 45°",
            SpellBlockType.BounceBoost    => "BOUNCE +2",
            SpellBlockType.ElementCrimson => "CRIMSON",
            SpellBlockType.ElementGlitch  => "GLITCH",
            _                             => type.ToString()
        };

        public static Color GetAccentColor(SpellBlockType type) => type switch
        {
            SpellBlockType.MultiShot3     => new Color(0.24f, 0.78f, 0.98f, 1f), // Cyan
            SpellBlockType.Repeat2        => new Color(0.98f, 0.72f, 0.22f, 1f), // Amber
            SpellBlockType.Turn45         => new Color(0.32f, 0.88f, 0.56f, 1f), // Emerald
            SpellBlockType.BounceBoost    => new Color(0.45f, 0.62f, 1.00f, 1f), // Cobalt
            SpellBlockType.ElementCrimson => new Color(0.902f, 0.180f, 0.302f, 1f), // #E62E4D
            SpellBlockType.ElementGlitch  => new Color(0.902f, 0.180f, 0.541f, 1f), // #E62E8A
            _                             => Color.white
        };
    }
}
