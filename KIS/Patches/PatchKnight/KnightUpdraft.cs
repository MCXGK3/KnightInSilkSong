using GlobalEnums;
using KnightHero = Knight.HeroController;

namespace KIS;

[HarmonyPatch]
internal class KnightUpdraft : GeneralPatch
{
    private static bool CanGlide(KnightHero knight)
    {
        var hornet = HeroController.UnsafeInstance;
        if (!hornet || !hornet.cState.inUpdraft || !KnightGameplayOptions.UpdraftGlide.Value
            || !KnightInSilksong.IsKnight || !PrepatcherPlugin.PlayerDataAccess.hasBrolly
            || knight.playerData.infiniteAirJump) return false;

        var umbrella = hornet.fsm_brollyControl;
        if (!umbrella || !(umbrella.FsmVariables.FindFsmFloat("Target Updraft Speed")?.Value > 0f))
            return false;
        var state = knight.cState;
        return knight.hero_state == ActorStates.airborne && knight.acceptingInput
            && !knight.controlReqlinquished && !knight.wallLocked && !state.onGround
            && !state.wallSliding && !state.swimming && !state.dashing && !state.backDashing
            && !state.superDashing && !state.attacking && !state.casting && !state.spellQuake
            && !state.recoiling && !state.recoilFrozen && !state.bouncing && !state.shroomBouncing
            && !state.dead && !state.hazardDeath && !state.hazardRespawning && !state.transitioning;
    }

    // An airborne press in a current opens the cloak without spending Monarch Wings.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(KnightHero), "CanDoubleJump")]
    private static void CheckJump(KnightHero __instance, ref bool __result)
    {
        if (__result && CanGlide(__instance)) __result = false;
    }

    private static bool Gliding(KnightHero knight) =>
        CanGlide(knight) && !knight.cState.jumping && !knight.cState.doubleJumping
        && knight.inputHandler.inputActions.Jump.IsPressed;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(KnightHero), "FixedUpdate")]
    private static void Glide(KnightHero __instance)
    {
        if (!Gliding(__instance)) return;
        var umbrella = HeroController.instance.fsm_brollyControl;
        float target = umbrella.FsmVariables.FindFsmFloat("Target Updraft Speed").Value;

        __instance.jumpQueuing = __instance.doubleJumpQueuing = false;
        // Match Updraft Rise. Compensate only for this tick's gravity so releasing
        // Jump, taking damage or switching characters needs no gravity restoration.
        var body = __instance.rb2d;
        float speed = Mathf.MoveTowards(Mathf.Max(body.linearVelocityY, 4f), target, 0.3f);
        body.linearVelocity = new Vector2(Mathf.Clamp(body.linearVelocityX, -4f, 4f),
            speed - Physics2D.gravity.y * body.gravityScale * Time.fixedDeltaTime);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Knight.HeroAnimationController), "UpdateAnimation")]
    private static bool GlidePose(Knight.HeroAnimationController __instance)
    {
        if (!Gliding(__instance.heroCtrl)) return true;
        // Use only the upturned body frames. The wings belong to DoDoubleJump.
        var animator = __instance.animator;
        if (!animator.IsPlaying("Double Jump"))
            animator.PlayFromFrame("Double Jump", 2);
        else if (animator.CurrentFrame >= 5)
            animator.PlayFromFrame("Double Jump", 3);
        return false;
    }
}
