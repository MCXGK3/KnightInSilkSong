using System.Collections;
using KIS;

[HarmonyPatch]
public class Patch_HeroPlatformStick : GeneralPatch
{
    // Keep the Knight's landing wait separate from Hornet's vanilla coroutine.
    private static HeroPlatformStick waitingPlatform;
    private static Coroutine landingWait;

    private static void CancelLandingWait()
    {
        if (waitingPlatform && landingWait != null)
            waitingPlatform.StopCoroutine(landingWait);
        waitingPlatform = null;
        landingWait = null;
    }

    internal static void SyncPlatform(Knight.HeroController knight, Transform parent)
    {
        CancelLandingWait();
        if (!knight) return;
        if (knight.transform.parent != parent)
            knight.SetHeroParent(parent);
        UpdateInterpolation(knight);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(HeroPlatformStick), nameof(HeroPlatformStick.OnCollisionEnter2D), MethodType.Normal)]
    public static bool OnCollisionEnter2D_Prefix(HeroPlatformStick __instance, Collision2D collision)
    {
        if (KnightInSilksong.IsKnight)
        {
            OnCollisionEnter2DForKnight(__instance, collision);
            return false;
        }
        return true;
    }
    static void OnCollisionEnter2DForKnight(HeroPlatformStick __instance, Collision2D collision)
    {
        if ((bool)__instance.insideTracker)
        {
            return;
        }

        GameObject gameObject = collision.gameObject;
        if (gameObject.layer != 9)
        {
            return;
        }

        var component = gameObject.GetComponent<Knight.HeroController>();
        if ((bool)component && !(collision.GetSafeContact().Normal.y >= 0f))
        {
            CancelLandingWait();

            if (component.cState.onGround)
            {
                __instance.wasInside = true;
                __instance.Refresh();
            }
            else
            {
                waitingPlatform = __instance;
                landingWait = __instance.StartCoroutine(WaitForGrounded(__instance, component));
            }
        }
    }
    public static IEnumerator WaitForGrounded(HeroPlatformStick __instance, Knight.HeroController heroController)
    {
        while (__instance && __instance.isActiveAndEnabled && KnightInSilksong.IsKnight
            && heroController && heroController.isActiveAndEnabled
            && heroController == Knight.HeroController.UnsafeInstance)
        {
            if (heroController.cState.onGround)
            {
                waitingPlatform = null;
                landingWait = null;
                __instance.wasInside = true;
                __instance.Refresh();
                yield break;
            }
            yield return null;
        }
        waitingPlatform = null;
        landingWait = null;
    }
    [HarmonyPrefix]
    [HarmonyPatch(typeof(HeroPlatformStick), nameof(HeroPlatformStick.OnCollisionExit2D), MethodType.Normal)]
    public static bool OnCollisionExit2D_Prefix(HeroPlatformStick __instance, Collision2D collision)
    {
        if (KnightInSilksong.IsKnight)
        {
            OnCollisionExit2DForKnight(__instance, collision);
            return false;
        }
        return true;
    }
    static void OnCollisionExit2DForKnight(HeroPlatformStick __instance, Collision2D collision)
    {
        if ((bool)__instance.insideTracker)
        {
            return;
        }

        GameObject gameObject = collision.gameObject;
        if (gameObject.layer == 9 && (bool)gameObject.GetComponent<Knight.HeroController>())
        {
            if (waitingPlatform == __instance) CancelLandingWait();

            __instance.wasInside = false;
            __instance.Refresh();
        }
    }
    [HarmonyPostfix]
    [HarmonyPatch(typeof(HeroPlatformStick), nameof(HeroPlatformStick.DoParent))]
    static void OnDoParent() => OnPlatformChanged();

    [HarmonyPostfix]
    [HarmonyPatch(typeof(HeroPlatformStick), nameof(HeroPlatformStick.DoDeparent))]
    static void OnDoDeParent() => OnPlatformChanged();

    static void OnPlatformChanged()
    {
        if (KnightInSilksong.IsKnight)
            UpdateInterpolation(Knight.HeroController.SilentInstance);
    }

    internal static void UpdateInterpolation(Knight.HeroController knight)
    {
        if (!knight || !knight.rb2d) return;
        // Interpolating while attached slows running and dashing on moving platforms.
        var mode = knight.transform.parent
            ? RigidbodyInterpolation2D.None : RigidbodyInterpolation2D.Interpolate;
        if (knight.rb2d.interpolation != mode)
            knight.rb2d.interpolation = mode;
    }
}
