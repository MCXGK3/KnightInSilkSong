using KIS;

[HarmonyPatch(typeof(CollectableItemPickup), "Update")]
internal class Patch_CollectableItemPickup_Update : GeneralPatch
{
    public static void Postfix(CollectableItemPickup __instance)
    {
        // An instant drop can overlap the Knight before DoPickupInstant accepts it.
        // Keep the entry pending only during the delay. The native check still
        // owns range, inventory limits, quest progress and the actual pickup.
        if (__instance.wasInsidePickupTrigger && !__instance.activatedRead
            && KnightInSilksong.IsKnight && Time.timeAsDouble < __instance.canPickupTime)
            __instance.wasInsidePickupTrigger = false;
    }
}
