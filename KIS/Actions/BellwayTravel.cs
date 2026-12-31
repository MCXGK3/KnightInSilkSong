using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using KIS.Utils;

namespace KIS;

internal static class BellwayTravel
{
    internal static void BindBody(PlayMakerFSM fsm)
    {
        // The player can switch after entering the station. Resolve the body
        // at boarding/arrival and leave Hero intact for the original callbacks.
        bool arrival = fsm.FsmName == "Hero Fling Out";
        var body = new FsmGameObject();
        fsm.InsertCustomAction(arrival ? "Position" : "Hero Fire", () =>
            body.Value = KnightInSilksong.IsKnight
                ? Knight.HeroController.instance.gameObject
                : HeroController.instance.gameObject, 0);

        foreach (var state in fsm.FsmStates)
        foreach (var action in state.Actions)
        {
            var target = action switch
            {
                CalculateProjectileVelocity velocity => velocity.Target,
                SetVelocity2d set => set.gameObject,
                GetVelocity2d get => get.gameObject,
                SetMeshRenderer renderer => renderer.gameObject,
                TryPositionColliderOnGround position => position.Target,
                CheckIsCharacterGrounded grounded => grounded.Target,
                GetPosition get => get.gameObject,
                SetPosition set => set.gameObject,
                _ => null
            };
            if (target?.OwnerOption == OwnerDefaultOption.SpecifyGameObject && target.GameObject?.Name == "Hero")
                target.GameObject = body;
        }

        if (!arrival) return;
        // DownSpikeBounce and Airborne are also used outside the Bellway.
        // Follow the station's animation events without remapping them globally.
        fsm.InsertCustomAction("Fling Anim 1", () => Play("Airborne"), 0);
        fsm.InsertCustomAction("Fling Anim Loop", () => Play("Fall"), 0);
    }

    private static void Play(string clip)
    {
        if (KnightInSilksong.IsKnight)
            Knight.HeroController.instance.GetComponent<tk2dSpriteAnimator>().Play(clip);
    }
}
