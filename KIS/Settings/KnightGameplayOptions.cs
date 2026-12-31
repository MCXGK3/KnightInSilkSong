using BepInEx.Configuration;

namespace KIS;

internal static class KnightGameplayOptions
{
    internal static ConfigEntry<bool> SingleWallJump { get; private set; }
    internal static ConfigEntry<bool> PogoRings { get; private set; }
    internal static ConfigEntry<bool> UpwardSuperDash { get; private set; }
    internal static ConfigEntry<bool> AssistPlatforms { get; private set; }

    internal static void Bind(ConfigFile config)
    {
        SingleWallJump = config.Bind("Play", nameof(SingleWallJump), true, "Allow one wall jump before obtaining the Mantis Claw.");
        PogoRings = config.Bind("Play", nameof(PogoRings), true, "Bounce off rings with a downward slash after unlocking Clawline.");
        UpwardSuperDash = config.Bind("Play", nameof(UpwardSuperDash), true, "Hold Up when starting a Crystal Dash on the ground to dash upwards.");
        AssistPlatforms = config.Bind("Play", nameof(AssistPlatforms), true, "Show extra footholds for the Knight.");
    }
}
