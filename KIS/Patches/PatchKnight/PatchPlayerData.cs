using KIS;

[HarmonyPatch(typeof(Knight.PlayerData), nameof(Knight.PlayerData.AddHealth))]
public class Patch_Knight_PlayerData_ClearSaltOnHeal : GeneralPatch
{
    public static void Prefix(Knight.PlayerData __instance, out int __state)
    {
        __state = __instance.health;
    }

    public static void Postfix(Knight.PlayerData __instance, int __state)
    {
        if (!KnightInSilksong.IsKnight || __instance != Knight.PlayerData.instance || __instance.health <= __state) return;
        var hornet = HeroController.instance;
        if (hornet && !hornet.enabled) hornet.BindClearSaltHit();
    }
}

[HarmonyPatch(typeof(Knight.PlayerData), "SetHazardRespawn", new Type[] { typeof(HazardRespawnMarker) })]
public class Patch_PlayerData_SetHazardRespawn2 : GeneralPatch
{
    public static bool Prefix(Knight.PlayerData __instance, HazardRespawnMarker location)
    {
        __instance.hazardRespawnLocation = location.transform.position;
        return false;
    }
}

[HarmonyPatch(typeof(Knight.PlayerData), "TakeHealth", MethodType.Normal)]
public class Patch_PlayerData_TakeHealth : GeneralPatch
{
    public static bool Prefix(Knight.PlayerData __instance, int amount)
    {
        return true;
    }
}

[HarmonyPatch(typeof(Knight.PlayerData), "GetBool", MethodType.Normal)]
public class Patch_Knight_PlayerData_GetBool : GeneralPatch
{
    public static void Postfix(Knight.PlayerData __instance, string boolName, ref bool __result)
    {
        if (boolName == nameof(PlayerData.hasWalljump))
        {
            __result |= KnightGameplayOptions.SingleWallJump.Value && !Give_One_WallJump.used_walljump;
            return;
        }
        return;
    }

}

