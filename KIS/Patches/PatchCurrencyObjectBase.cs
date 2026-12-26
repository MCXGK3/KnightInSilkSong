using KIS;

[HarmonyPatch(typeof(CurrencyObjectBase))]
internal class Patch_CurrencyObjectBase : GeneralPatch
{
    [HarmonyPostfix]
    [HarmonyPatch("MagnetToolIsEquipped")]
    private static void CheckMagnet(CurrencyObjectBase __instance, ref bool __result)
    {
        if (KnightInSilksong.IsKnight && __instance is GeoControl && __instance.hasMagnetTool)
            __result = Knight.PlayerData.instance.equippedCharm_1;
    }

    [HarmonyPostfix]
    [HarmonyPatch("MagnetBuffEquipped")]
    private static void CheckMagnetBuff(CurrencyObjectBase __instance, ref bool __result)
    {
        if (KnightInSilksong.IsKnight && __instance is GeoControl)
            __result = false;
    }

    internal static void RefreshRosaries()
    {
        // The native getter disables gravity once the rosary starts moving.
        // Let those pickups finish and only re-evaluate drops still waiting.
        foreach (var drop in CurrencyObjectBase._currencyObjects.List)
            if (drop is GeoControl coin && coin && coin.hasMagnetTool && !coin.isMoving && !coin.isAttracted)
                coin.OnToolEquipsUpdated();
    }
}
