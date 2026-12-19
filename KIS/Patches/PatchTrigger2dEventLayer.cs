using HutongGames.PlayMaker.Actions;

[HarmonyPatch(typeof(Trigger2dEventLayer), "DoTriggerEnter2D", MethodType.Normal)]
public class Patch_Trigger2dEventLayer_DoTriggerEnter2D : GeneralPatch
{
    public static bool Prefix(Trigger2dEventLayer __instance, Collider2D __0)
    {
        if (__instance.Fsm.Name != "Corpse Splash")
            return true;

        // Pooled projectiles can enter water after switching to Hornet.
        return !__0.TryGetComponent<IgnoreWaterSplash>(out _);
    }
}
