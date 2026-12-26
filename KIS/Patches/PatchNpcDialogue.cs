using KIS;

[HarmonyPatch]
internal class Patch_NpcDialogue : GeneralPatch
{
    private static KeepHornet Follower =>
        KnightInSilksong.IsKnight && Knight.HeroController.SilentInstance
            ? Knight.HeroController.SilentInstance.GetComponent<KeepHornet>() : null;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPCControlBase), "MovePlayer")]
    private static void BeginMove(NPCControlBase __instance) => Follower?.BeginApproach(__instance);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(NPCControlBase), "StartDialogue")]
    private static void FinishMove(NPCControlBase __instance) => Follower?.EndApproach(__instance);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HeroTalkAnimation), "InternalEnterConversation")]
    private static void EnterConversation(HeroTalkAnimation __instance, NPCControlBase __0)
    {
        if (!__0 || !__instance.hasControl || __0.HeroAnimation == HeroTalkAnimation.AnimationTypes.Custom)
            return;
        var follower = Follower;
        if (!follower) return;
        follower.FaceDialogueTarget(__0);
        string clip = __0.HeroAnimation switch
        {
            HeroTalkAnimation.AnimationTypes.LookUp or HeroTalkAnimation.AnimationTypes.LookHalfUp => "LookUp",
            HeroTalkAnimation.AnimationTypes.LookDown or HeroTalkAnimation.AnimationTypes.LookHalfDown => "LookDown",
            _ => "Idle"
        };
        follower.GetComponent<tk2dSpriteAnimator>().Play(clip);
    }
}
