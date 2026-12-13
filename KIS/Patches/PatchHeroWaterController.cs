using KIS;

[HarmonyPatch(typeof(HeroWaterController), "TumbleOut")]
public class Patch_HeroWaterController_TumbleOut : GeneralPatch
{
    public static bool Prefix(HeroWaterController __instance, bool vibrate)
    {
        if (!KnightInSilksong.IsKnight) return true;

        // Keep Hornet's swim cleanup, but leave the exit motion and recoil to the Knight.
        __instance.ExitedWater(vibrate, toIdle: false);
        return false;
    }
}

[HarmonyPatch(typeof(HeroController), nameof(HeroController.RecordLeaveSceneCState))]
public class Patch_HeroController_RecordLeaveSceneCState : GeneralPatch
{
    public static void Postfix(HeroController __instance)
    {
        // The swim flag is captured before the old water region is cleared.
        // Hornet's swimming entrance would forward IgnoreInput to the Knight.
        if (KnightInSilksong.IsKnight) __instance.exitedSwimming = false;
    }
}

[HarmonyPatch(typeof(HeroController), nameof(HeroController.ColliderEnteredWaterTransition))]
public class Patch_HeroController_ColliderEnteredWaterTransition : GeneralPatch
{
    public static bool Prefix()
    {
        // A water trigger at the destination can independently request a swimming entrance.
        return !KnightInSilksong.IsKnight;
    }
}
