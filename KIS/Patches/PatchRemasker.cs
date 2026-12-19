using System.Collections;
using KIS;

[HarmonyPatch]
internal class PatchRemasker : GeneralPatch
{
    // Both bodies carry the Player tag, but Remasker tracks only one inside flag.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(Remasker), nameof(Remasker.OnTriggerEnter2D))]
    private static bool OnEnter(Collider2D collision) => IsCurrentPlayer(collision);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Remasker), nameof(Remasker.OnTriggerExit2D))]
    private static bool OnExit(Collider2D collision) => IsCurrentPlayer(collision);

    private static bool IsCurrentPlayer(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return true;
        var knight = Knight.HeroController.instance;
        if (!knight) return true;

        // Also ignore the retiring Knight's exit when switching back to Hornet.
        bool isKnightBody = collision.gameObject == knight.gameObject;
        return KnightInSilksong.IsKnight == isKnightBody;
    }

    // The game also sends this notification at the end of a hazard respawn.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Remasker), nameof(Remasker.OnHeroFinishedEnteringScene))]
    private static void AfterEntry(Remasker __instance)
    {
        if (KnightInSilksong.IsKnight && __instance.isActiveAndEnabled)
            __instance.StartCoroutine(ReconcileAfterPhysics(__instance));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(KnightInSilksong), nameof(KnightInSilksong.PerformSwitch))]
    private static void AfterToggle()
    {
        foreach (var mask in Object.FindObjectsByType<Remasker>(FindObjectsSortMode.None))
        {
            if (mask.isActiveAndEnabled)
                mask.StartCoroutine(ReconcileAfterPhysics(mask));
        }
    }

    private static IEnumerator ReconcileAfterPhysics(Remasker mask)
    {
        yield return new WaitForFixedUpdate();

        var hornet = mask.hc;
        if (!mask.isActiveAndEnabled || mask.isFrozen || mask.hazardDisabled || !hornet ||
            hornet.cState.dead || hornet.cState.hazardDeath || hornet.cState.isTriggerEventsPaused ||
            !mask.gm || mask.gm.IsInSceneTransition) yield break;

        Component player = KnightInSilksong.IsKnight ? Knight.HeroController.instance : hornet;
        if (!player || !player.TryGetComponent<BoxCollider2D>(out var body) || !body.isActiveAndEnabled)
            yield break;

        bool inside = false;
        foreach (var trigger in mask.GetComponents<Collider2D>())
        {
            if (trigger.isTrigger && trigger.isActiveAndEnabled && trigger.IsTouching(body))
            {
                inside = true;
                break;
            }
        }

        if (inside == mask.isInside) yield break;
        if (inside) mask.Entered();
        else mask.Exited(wasDisabled: false);
    }
}
