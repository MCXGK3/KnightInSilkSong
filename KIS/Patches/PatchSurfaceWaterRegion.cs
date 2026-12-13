using KIS;

[HarmonyPatch(typeof(SurfaceWaterRegion), "OnTriggerEnter2D", MethodType.Normal)]
public class Patch_SurfaceWaterRegion_OnTriggerEnter2D : GeneralPatch
{
    public static bool Prefix(SurfaceWaterRegion __instance, Collider2D collision)
    {
        if (KnightInSilksong.IsKnight && collision.gameObject == Knight.HeroController.instance.gameObject)
        {
            // The departing body can still cross a water trigger before the scene unloads.
            if (Knight.HeroController.instance.transitionState == GlobalEnums.HeroTransitionState.EXITING_SCENE)
                return false;

            var surface = collision.gameObject.LocateMyFSM("Surface Water");
            if (__instance.IsFlowHazard || Patch_HeroWaterController_FlowHazard.IsDrowning(HeroController.instance.WaterCtrl))
            {
                // Let Hornet's hazard sequence own the fall, including when swimming into a current.
                if (surface && surface.ActiveStateName != "Inactive")
                    surface.SendEvent("LEAVING SCENE");
                return false;
            }

            surface.SendEvent("SURFACE ENTER");
            "SurfaceWaterRegion OnTriggerEnter2D Prefix".LogInfo();
            return false;
        }
        return true;
    }
}
