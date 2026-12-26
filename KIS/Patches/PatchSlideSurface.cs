using KIS;

[HarmonyPatch]
class Patch_SlideSurface_Trigger : GeneralPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(SlideSurface), "OnTriggerEnter2D");
        yield return AccessTools.Method(typeof(SlideSurface), "OnTriggerStay2D");
        yield return AccessTools.Method(typeof(SlideSurface), "OnTriggerExit2D");
    }

    // The second hero's collider must not replace the cached native controller.
    static bool Prefix(SlideSurface __instance, Collider2D __0) => !KnightInSilksong.IsKnight
        || (__instance.isActiveAndEnabled && HeroController.UnsafeInstance
            && __0.gameObject == HeroController.UnsafeInstance.gameObject);
}

[HarmonyPatch(typeof(SlideSurface), "OnTriggerStay2D")]
class Patch_SlideSurface_Attach : GeneralPatch
{
    // The hidden body's vertical speed is cleared by KeepHornet. Check the
    // moving body instead, including the first physics tick after JumpOff.
    static bool Prefix()
    {
        if (!KnightInSilksong.IsKnight) return true;
        var body = Knight.HeroController.instance.rb2d;
        return body.linearVelocityY <= 0 || body.gravityScale <= 0;
    }

    static void Postfix(SlideSurface __instance)
    {
        if (KnightInSilksong.IsKnight && __instance.isHeroAttached)
            Knight.HeroController.instance.GetComponent<KeepHornet>().BeginSlide(__instance);
    }
}

[HarmonyPatch(typeof(SlideSurface), "Cancel")]
class Patch_SlideSurface_Cancel : GeneralPatch
{
    static void Postfix(SlideSurface __instance)
    {
        if (KnightInSilksong.IsKnight && Knight.HeroController.SilentInstance)
            Knight.HeroController.SilentInstance.GetComponent<KeepHornet>().EndSlide(__instance);
    }
}

[HarmonyPatch(typeof(SlideSurface), "OnDisable")]
class Patch_SlideSurface_Disable : GeneralPatch
{
    static void Prefix(SlideSurface __instance)
    {
        if (!KnightInSilksong.IsKnight) return;
        if (__instance.isHeroAttached && __instance.hc && __instance.animator
            && __instance.cameraTarget && __instance.heroCollider)
            __instance.Cancel();
        else if (__instance.isHeroInside)
            __instance.HeroNotInside();
    }
}

[HarmonyPatch]
class Patch_SlideSurface_Launch : GeneralPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(SlideSurface), "FixedUpdate");
        yield return AccessTools.Method(typeof(SlideSurface), "JumpOff");
    }

    // Both exits enqueue an impulse after Cancel. Transfer only that new entry.
    static void Prefix(SlideSurface __instance, out int __state) =>
        __state = KnightInSilksong.IsKnight && __instance.hc ? __instance.hc.extraAirMoveVelocities.Count : -1;

    static void Postfix(SlideSurface __instance, int __state)
    {
        if (__state < 0) return;
        var list = __instance.hc.extraAirMoveVelocities;
        if (list.Count <= __state) return;
        var knight = Knight.HeroController.instance;
        knight.GetComponent<KeepHornet>().LaunchFromSlide(list[__state]);
        list.RemoveAt(__state);
    }
}

[HarmonyPatch(typeof(Knight.HeroController), "Move")]
class Patch_Knight_SlideMomentum : GeneralPatch
{
    static void Postfix(Knight.HeroController __instance)
    {
        if (KeepHornet.Launched) KeepHornet.Launched.ApplySlideSpeed(__instance);
    }
}
