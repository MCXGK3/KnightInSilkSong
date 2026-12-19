using KnightHero = Knight.HeroController;

namespace KIS;

public partial class KnightInSilksong
{
    internal void ClearActionQueues()
    {
        if (iskight)
        {
            var k = KnightHero.SilentInstance;
            k.attackQueuing = k.dashQueuing = false;
            // Knight re-arms a fully charged art every other frame if only CanNailCharge is blocked.
            k.nailChargeTimer = 0f;
        }
        else
        {
            var h = HeroController.UnsafeInstance;
            h.attackQueuing = h.dashQueuing = h.toolThrowQueueing = h.harpoonQueuing = false;
        }
    }
}

// Let native movement and jump buffering run. Discard only conflicting queued actions.
[HarmonyPatch]
internal class PatchSwitchQueues : GeneralPatch
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(KnightHero), "LookForQueueInput");
        yield return AccessTools.Method(typeof(HeroController), "LookForQueueInput");
    }

    [HarmonyPostfix]
    private static void Postfix()
    {
        if (KnightInSilksong.IsSwitching) KnightInSilksong.Instance.ClearActionQueues();
    }
}

[HarmonyPatch]
internal class PatchSwitchInput : GeneralPatch
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods()
    {
        foreach (var type in new[] { typeof(HeroController), typeof(KnightHero) })
        {
            foreach (var method in new[] { "CanAttack", "CanDash", "CanCast", "CanNailArt", "CanNailCharge" })
                yield return AccessTools.Method(type, method, Type.EmptyTypes);
        }
        yield return AccessTools.Method(typeof(KnightHero), nameof(KnightHero.CanFocus));
        yield return AccessTools.Method(typeof(HeroController), nameof(HeroController.CanBind));
        yield return AccessTools.Method(typeof(HeroController), nameof(HeroController.CanHarpoonDash));
        yield return AccessTools.Method(typeof(HeroController), nameof(HeroController.CanDoSpecial));
        yield return AccessTools.Method(typeof(HeroController), nameof(HeroController.CanThrowTool), new[] { typeof(bool) });
    }

    // Let the original checks consume inputs and reset timers (notably CanNailArt).
    [HarmonyPostfix]
    private static void Postfix(ref bool __result)
    {
        if (KnightInSilksong.IsSwitching) __result = false;
    }
}
