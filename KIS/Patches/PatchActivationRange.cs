[HarmonyPatch(typeof(ActivationRange), nameof(ActivationRange.OnTriggerExit2D))]
internal class Patch_ActivationRange_OnTriggerExit2D : GeneralPatch
{
    public static bool Prefix(ActivationRange __instance, Collider2D __0)
    {
        // Both bodies can overlap a range. Retiring one is not a player exit.
        var knight = Knight.HeroController.SilentInstance;
        var hornet = HeroController.UnsafeInstance;
        if (!knight || !hornet) return true;

        GameObject other;
        if (__0.gameObject == knight.gameObject) other = hornet.gameObject;
        else if (__0.gameObject == hornet.gameObject) other = knight.gameObject;
        else return true;

        return !other.TryGetComponent<BoxCollider2D>(out var body) || !body.isActiveAndEnabled
            || !__instance.TryGetComponent<Collider2D>(out var range) || !range.IsTouching(body);
    }
}
