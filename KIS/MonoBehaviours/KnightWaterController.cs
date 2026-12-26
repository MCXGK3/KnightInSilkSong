using GlobalEnums;
using HutongGames.PlayMaker;
using KIS;

// Run after the Knight's movement and PlayMaker velocity actions, before physics.
[DefaultExecutionOrder(100)]
internal sealed class KnightWaterController : MonoBehaviour
{
    private Knight.HeroController knight;
    private Rigidbody2D body;
    private PlayMakerFSM surface;
    private FsmFloat swimSpeed;
    private MeshFilter spriteMesh;
    private readonly System.Collections.Generic.List<Vector3> vertices = new(4);

    internal void ExitSurface()
    {
        // Walking or tumbling out bypasses Jump Out. Stop the repeating velocity
        // action, but leave the jump's Frame -> Regain Control sequence alone.
        if (surface && surface.isActiveAndEnabled &&
            surface.ActiveStateName is "Enter" or "Start Swimming?" or "Idle" or "Swim Left" or "Swim Right")
            surface.SendEvent("LEAVING SCENE");
    }

    internal bool IsSettledOnSurface()
    {
        var fsm = surface ? surface : gameObject.LocateMyFSM("Surface Water");
        return fsm && fsm.isActiveAndEnabled
            && fsm.ActiveStateName is "Idle" or "Swim Left" or "Swim Right";
    }

    // ExitedWater can run on either side of the FSM's one-frame delay.
    // Leave the handoff to "Regain Control", which also consumes SetStartWithJump.
    internal bool ShouldSkipRegainControl(HeroController hornet)
    {
        if (!surface || !hornet.cState.swimming) return false;
        if (surface.ActiveStateName == "Frame") return true;
        return !knight.controlReqlinquished && knight.hero_state == ActorStates.airborne
            && knight.cState.jumping;
    }

    internal static void ResumeKnightAnimation()
    {
        if (!KnightInSilksong.IsKnight) return;
        var knight = Knight.HeroController.instance;
        var water = knight.GetComponent<KnightWaterController>();
        if (water && water.surface)
        {
            if (water.surface.ActiveStateName == "Frame") return;
            if (water.surface.ActiveStateName == "Regain Control" ||
                water.ShouldSkipRegainControl(HeroController.instance))
            {
                // StartControl would replace the FSM's Airborne clip with Idle.
                var animation = knight.GetComponent<Knight.HeroAnimationController>();
                animation.StartControlWithoutSettingState();
                animation.UpdateState(knight.hero_state);
                return;
            }
        }
        knight.StartAnimationControl();
    }

    private void Start()
    {
        knight = GetComponent<Knight.HeroController>();
        body = GetComponent<Rigidbody2D>();
        surface = gameObject.LocateMyFSM("Surface Water");
        if (surface) swimSpeed = surface.FsmVariables.GetFsmFloat("Swim Speed");
        spriteMesh = GetComponent<MeshFilter>();
        GetComponent<tk2dSprite>().SpriteChanged += RaiseSwimPose;
    }

    private void RaiseSwimPose(tk2dBaseSprite sprite)
    {
        // tk2d rebuilds the vertices before this callback. Raising the body
        // instead would lift the bottom of the collider out of the water.
        if (!surface || !surface.isActiveAndEnabled || surface.ActiveStateName == "Inactive") return;
        var frame = sprite.CurrentSprite.name;
        if (!frame.StartsWith("water_surface_", StringComparison.Ordinal)
            && !frame.StartsWith("water_enter_to_idle", StringComparison.Ordinal)) return;

        var mesh = spriteMesh.sharedMesh;
        mesh.GetVertices(vertices);
        for (int i = 0; i < vertices.Count; i++)
            vertices[i] += Vector3.up * 0.32f;
        mesh.SetVertices(vertices);
    }

    private void FixedUpdate()
    {
        if (!KnightInSilksong.IsKnight || !surface || !surface.isActiveAndEnabled) return;
        var state = knight.cState;
        if (state.dead || state.hazardDeath || state.hazardRespawning || state.transitioning) return;

        // Surface swimming belongs to the FSM. Knight.cState.swimming is for acid.
        var action = surface.ActiveStateName;
        if (action is not ("Enter" or "Idle" or "Swim Left" or "Swim Right")) return;

        var hornet = HeroController.instance;
        if (!hornet || hornet.enabled || !hornet.cState.swimming) return;
        var water = hornet.WaterCtrl;
        if (!water || !water.IsInWater || water.CurrentState == HeroWaterController.States.Inactive) return;
        var region = water.insideRegion;
        if (!region || region.IsFlowHazard) return;

        // Use the live surface, not the bounds captured on entry. Slopes move along
        // their own tangent instead of snapping the player to a fixed height.
        if (!region.IsAngled)
            body.position = new Vector2(body.position.x, region.HeroSurfaceY);

        float speed = swimSpeed?.Value ?? water.SwimSpeed;
        float input = action == "Swim Left" ? -speed : action == "Swim Right" ? speed : 0f;
        body.linearVelocity = region.transform.rotation * new Vector3(input + region.FlowSpeed, 0f, 0f);
    }
}
