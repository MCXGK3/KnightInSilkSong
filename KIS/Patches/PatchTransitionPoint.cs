using KIS;

[HarmonyPatch(typeof(TransitionPoint), "PrepareEntry", MethodType.Normal)]
public class Patch_TransitionPoint_PrepareEntry : GeneralPatch
{
    public static void Postfix(TransitionPoint __instance)
    {
        "PrepareEntry Patch".LogInfo();
        Time.time.LogInfo();
    }
}

[HarmonyPatch(typeof(TransitionPoint), "TryDoTransition", MethodType.Normal)]
public class Patch_TransitionPoint_TryDoTransition : GeneralPatch
{
    public struct SavedHornetCState
    {
        public bool active;
        public bool recoiling;
        public bool isBinding;
        public bool superDashing;
        public bool superDashOnWall;
        public bool swimming;
        public bool isBackSprinting;
        public bool isBackScuttling;
    }

    public static bool Prefix(Collider2D heroCollider, out SavedHornetCState __state)
    {
        __state = default;
        if (!KnightInSilksong.IsKnight)
            return true;

        var knight = Knight.HeroController.SilentInstance;
        if (knight == null)
            return true;

        // Ignore the hidden Hornet collider on Layer 9 so stale facing/scale cannot conflict with Knight.
        if (heroCollider == null || heroCollider.gameObject != knight.gameObject)
            return false;

        var hornet = HeroController.UnsafeInstance;
        if (hornet == null)
            return true;

        var hc = hornet.cState;
        __state = new SavedHornetCState
        {
            active = true,
            recoiling = hc.recoiling,
            isBinding = hc.isBinding,
            superDashing = hc.superDashing,
            superDashOnWall = hc.superDashOnWall,
            swimming = hc.swimming,
            isBackSprinting = hc.isBackSprinting,
            isBackScuttling = hc.isBackScuttling,
        };

        hc.recoiling = knight.cState.recoiling;
        hc.isBinding = false;
        hc.superDashing = false;
        hc.superDashOnWall = false;
        hc.swimming = knight.cState.swimming;
        hc.isBackSprinting = false;
        hc.isBackScuttling = false;
        return true;
    }

    public static void Finalizer(SavedHornetCState __state)
    {
        if (!__state.active)
            return;

        var hornet = HeroController.UnsafeInstance;
        if (hornet == null)
            return;

        var hc = hornet.cState;
        hc.recoiling = __state.recoiling;
        hc.isBinding = __state.isBinding;
        hc.superDashing = __state.superDashing;
        hc.superDashOnWall = __state.superDashOnWall;
        hc.swimming = __state.swimming;
        hc.isBackSprinting = __state.isBackSprinting;
        hc.isBackScuttling = __state.isBackScuttling;
    }
}
