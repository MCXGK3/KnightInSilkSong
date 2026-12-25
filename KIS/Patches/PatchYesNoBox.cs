using KIS;

[HarmonyPatch(typeof(YesNoBox))]
public class Patch_YesNoBox_HudFsm : GeneralPatch
{
    private static readonly HashSet<YesNoBox> instances = new();

    internal static void SyncAll(PlayMakerFSM target)
    {
        if (!target) return;
        instances.RemoveWhere(box => !box);
        foreach (var box in Resources.FindObjectsOfTypeAll<YesNoBox>())
        {
            if (box && box.gameObject.scene.IsValid())
            {
                instances.Add(box);
            }
        }
        foreach (var box in instances)
        {
            box.hudFSM = target;
        }
    }

    [HarmonyPatch("Awake")]
    [HarmonyPostfix]
    public static void Awake_Postfix(YesNoBox __instance)
    {
        instances.Add(__instance);
        var target = KnightInSilksong.Instance?.GetActiveHudSlideOutFsm();
        if (target) __instance.hudFSM = target;
    }

    [HarmonyPatch("InternalOpen")]
    [HarmonyPrefix]
    public static void InternalOpen_Prefix(YesNoBox __instance)
    {
        instances.Add(__instance);
        var target = KnightInSilksong.Instance?.GetActiveHudSlideOutFsm();
        if (target) __instance.hudFSM = target;
    }
}
