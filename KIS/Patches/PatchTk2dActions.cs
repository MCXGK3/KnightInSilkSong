using HutongGames.PlayMaker.Actions;
using KIS;

[HarmonyPatch]
internal class Patch_ScriptedPose : GeneralPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Tk2dPlayAnimation), "_getSprite")]
    private static void Play(Tk2dPlayAnimation __instance)
    {
        var target = __instance._sprite;
        KnightScriptedPose.Resolve(ref __instance._sprite, __instance.clipName.Value);
        if (target != __instance._sprite)
            __instance.heroAnim = __instance._sprite.GetComponent<IHeroAnimationController>();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Tk2dPlayAnimationWithEvents), "_getSprite")]
    private static void PlayWithEvents(Tk2dPlayAnimationWithEvents __instance)
        => KnightScriptedPose.Resolve(ref __instance._sprite, __instance.clipName.Value);

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Tk2dPlayAnimationWait), "GetSprite")]
    private static void Wait(Tk2dPlayAnimationWait __instance)
        => KnightScriptedPose.Resolve(ref __instance.sprite, __instance.ClipName.Value);
}

[HarmonyPatch(typeof(Tk2dPlayAnimation), "DoPlayAnimation", MethodType.Normal)]
public class Patch_Tk2dPlayAnimation_DoPlayAnimation : GeneralPatch
{
    static List<string> KnightAnims = new List<string> {
       "Sit"
    };
    public static Dictionary<string, string> hornet_to_knight_anime = new()
    {
        {"Sit","Sit"},
        {"Taunt Back Up","Challenge Start" },
        {"Taunt Straight Back Q","Challenge Start" },
        {"Taunt Back","Challenge Start" },
        {"Taunt Straight Back","Challenge Start"},
        {"Sit Fall Asleep","Sit Fall Asleep"},
        {"Sit Idle","Sit" },
        {"Get Off","Get Off" },
        {"Challenge Strong","Roar Lock"},
        {"ChallengeStrongToIdle","Idle"},
        {"HardLand Greymoor","HardLand"}
    };

    public static void Postfix(Tk2dPlayAnimation __instance)
    {
        if (__instance._sprite != null && KnightInSilksong.IsKnight &&
         ((HeroController.instance != null && __instance._sprite.gameObject == HeroController.instance.gameObject) ||
                                      (__instance._sprite.gameObject == Knight.HeroController.instance.gameObject)))
        {

            if (hornet_to_knight_anime.ContainsKey(__instance.clipName.Value))
            {
                Knight.HeroController.instance.GetComponent<tk2dSpriteAnimator>().Play(hornet_to_knight_anime[__instance.clipName.Value]);

            }

        }
    }
}
