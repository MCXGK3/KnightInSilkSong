using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using KIS.Utils;

namespace KIS;

internal static class SubArrival
{
    // Keep Hero bound to Hornet for controller calls. Only redirect actions that
    // operate directly on the visible character and its physics components.
    internal static void BindBody(PlayMakerFSM fsm, GameObject knight)
    {
        var body = new FsmGameObject { Value = knight };
        // Both bodies are on the hero layer. Hornet follows the Knight and can
        // trigger the return gate while the FSM controls the Knight's collider.
        var collisions = fsm.gameObject.AddComponent<ArrivalCollisions>();
        fsm.InsertCustomAction("Camera Position", () =>
            collisions.Begin(HeroController.instance.GetComponent<BoxCollider2D>(),
                knight.GetComponent<BoxCollider2D>()), 0);
        fsm.AddCustomAction("End", collisions.Restore);
        // Scene entry can restore gravity while the hatch animation is still playing.
        // Keep the Knight at the FSM's launch point until the animation finishes.
        fsm.InsertAction("Arrive", new HoldAtHatch
        {
            Body = knight.GetComponent<Rigidbody2D>(),
            StartPosition = fsm.FsmVariables.FindFsmVector2("Fling Start Pos")
        }, 0);
        // Knight's scene entry can re-enable input after Hornet relinquishes control.
        // Otherwise Move and JumpReleased overwrite the impulse on the next frame.
        fsm.InsertCustomAction("Hero Fling Out", knight.GetComponent<Knight.HeroController>().IgnoreInput, 0);
        foreach (var state in fsm.FsmStates)
        foreach (var action in state.Actions)
        {
            var target = action switch
            {
                CalculateProjectileVelocity velocity => velocity.Target,
                SetVelocity2d set => set.gameObject,
                GetVelocity2d get => get.gameObject,
                CheckIsCharacterGrounded grounded => grounded.Target,
                SetCollider collider => collider.gameObject,
                SetColliderV2 collider => collider.Target,
                SetMeshRenderer renderer => renderer.gameObject,
                _ => null
            };

            if (target?.OwnerOption == OwnerDefaultOption.SpecifyGameObject && target.GameObject?.Name == "Hero")
                target.GameObject = body;
        }
    }

    private sealed class HoldAtHatch : FsmStateAction
    {
        public Rigidbody2D Body;
        public FsmVector2 StartPosition;
        private RigidbodyConstraints2D previous;

        public override void OnEnter()
        {
            previous = Body.constraints;
            Body.linearVelocity = Vector2.zero;
            Body.position = StartPosition.Value;
            Body.constraints = previous | RigidbodyConstraints2D.FreezePosition;
            Finish();
        }

        public override void OnExit()
        {
            if (Body) Body.constraints = previous;
        }
    }
}

internal sealed class ArrivalCollisions : MonoBehaviour
{
    private BoxCollider2D hornet;
    private BoxCollider2D knight;
    private bool hornetEnabled;
    private bool knightEnabled;

    public void Begin(BoxCollider2D hornetBody, BoxCollider2D knightBody)
    {
        hornet = hornetBody;
        knight = knightBody;
        hornetEnabled = hornet.enabled;
        knightEnabled = knight.enabled;
        hornet.enabled = false;
    }

    public void Restore()
    {
        if (hornet) hornet.enabled = hornetEnabled;
        if (knight) knight.enabled = knightEnabled;
        hornet = null;
        knight = null;
    }

    private void OnDisable() => Restore();
}
