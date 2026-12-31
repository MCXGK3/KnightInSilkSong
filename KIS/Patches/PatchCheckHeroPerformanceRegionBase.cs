using KIS;
using HutongGames.PlayMaker.Actions;

[HarmonyPatch(typeof(CheckHeroPerformanceRegionBase), "DoAction")]
public class Patch_CheckHeroPerformanceRegionBase_DoAction : GeneralPatch
{
    private static PlayMakerFSM dreamNail;

    public static bool Prefix(CheckHeroPerformanceRegionBase __instance)
    {
        if (!KnightInSilksong.IsKnight || !__instance.IsActive || HeroPerformanceRegion.IsPerforming)
            return true;

        if (DreamNailInteraction.IsOpeningGrandGate(__instance)) return false;

        var knight = Knight.HeroController.SilentInstance;
        var region = HeroPerformanceRegion._instance;
        if (!knight || !region) return true;
        if (!dreamNail || dreamNail.gameObject != knight.gameObject)
            dreamNail = knight.gameObject.LocateMyFSM("Dream Nail");
        if (!dreamNail || dreamNail.ActiveStateName != "Slash" || !Knight.PlayerData.instance.hasDreamNail)
            return true;
        if (DreamNailInteraction.IsMemoryEntrance(__instance.Fsm)
            && !DreamNailInteraction.HitsMemory(__instance.Fsm, dreamNail)) return true;

        // A slash is a pulse. Use the native range without starting a global performance.
        var target = __instance.TargetTransform;
        if (!target) return true;
        var state = __instance.UseNeedolinRange && __instance.TargetRadius > Mathf.Epsilon
            ? region.InternalGetAffectedRangeWithRadius(target, __instance.TargetRadius)
            : region.InternalGetAffectedRange(target, !__instance.UseNeedolinRange);
        if (state == HeroPerformanceRegion.AffectedState.None) return true;

        if (DreamNailInteraction.TryInteract(__instance, state)) return false;

        __instance.affectedState = state;
        __instance.delay = 0f;
        __instance.respondingToNoise = false;
        __instance.OnAffectedState(state);
        __instance.SendEvents(state);
        return false;
    }
}

