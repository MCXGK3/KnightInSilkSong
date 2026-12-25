using KIS;

[HarmonyPatch(typeof(GameCameras), "HUDOut", MethodType.Normal)]
public class Patch_GameCameras_HUDOut : GeneralPatch
{
    public static void Postfix(GameCameras __instance)
    {
        if (KnightInSilksong.IsKnight && KnightInSilksong.Instance.hud_instance)
        {
            FSMUtility.SendEventToGameObject(KnightInSilksong.Instance.hud_instance, "OUT");
            "Hud OUT".LogInfo();

        }
    }
}
[HarmonyPatch(typeof(GameCameras), "HUDIn", MethodType.Normal)]
public class Patch_GameCameras_HUDIn : GeneralPatch
{
    public static void Postfix(GameCameras __instance)
    {
        if (KnightInSilksong.IsKnight && KnightInSilksong.Instance.hud_instance)
        {
            FSMUtility.SendEventToGameObject(KnightInSilksong.Instance.hud_instance, "IN");
            "Hud IN".LogInfo();
        }
    }
}
[HarmonyPatch(typeof(GameCameras), "StartScene", MethodType.Normal)]
public class Patch_GameCameras_StartScene : GeneralPatch
{
    public static void Postfix(GameCameras __instance)
    {
        if (KnightInSilksong.IsKnight && KnightInSilksong.Instance.hud_instance
            && GameManager.instance && GameManager.instance.IsGameplayScene())
        {
            KnightInSilksong.Instance.DisableOriHud();
        }
    }
}
