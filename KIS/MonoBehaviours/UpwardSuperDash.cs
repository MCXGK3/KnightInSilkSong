using System.Collections;
using GlobalEnums;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using KIS.Utils;

namespace KIS;

internal sealed class UpwardSuperDash : MonoBehaviour
{
    private Knight.HeroController knight;
    private PlayMakerFSM dash;
    private SetVelocity2d[] velocities;
    private GetVelocity2d[] probes;
    private FsmFloat speed, direction;
    private float savedDirection;
    private bool chargedUp;
    internal bool Flying { get; private set; }
    internal bool Entering { get; private set; }

    private void Awake()
    {
        knight = GetComponent<Knight.HeroController>();
        dash = gameObject.LocateMyFSM("Superdash");
        var actions = new[] { "Dash Start", "Enter Velocity", "Dashing", "Cancelable" }
            .SelectMany(name => dash.Fsm.GetState(name).Actions).ToArray();
        velocities = actions.OfType<SetVelocity2d>().ToArray();
        probes = actions.OfType<GetVelocity2d>().ToArray();
        speed = dash.FsmVariables.FindFsmFloat("Current SD Speed");
        direction = transform.Find("SuperDash Damage").gameObject.LocateMyFSM("damages_enemy")
            .FsmVariables.FindFsmFloat("direction");

        dash.InsertCustomAction("Ground Charge", BeginCharge, 0);
        dash.InsertCustomAction("Dash Start", Launch, 0);
        dash.InsertCustomAction("Enter Super Dash", Launch, 0);
        // Enter L/R sets the signed speed after the entry animation starts.
        dash.InsertCustomAction("Enter Velocity", MakeSpeedPositive, 0);
        dash.InsertCustomAction("Cancel", ResetDash, 0);
        dash.InsertCustomAction("Regain Control", ResetDash, 0);
    }

    private void BeginCharge()
    {
        chargedUp = KnightGameplayOptions.UpwardSuperDash.Value && knight.inputHandler.inputActions.Up.IsPressed
            && (KnightInSilksong.Instance.current_data.sync.Value
                ? PrepatcherPlugin.PlayerDataAccess.hasSuperJump
                : knight.playerData.GetBool(nameof(Knight.PlayerData.hasSuperDash)));
    }

    private void Launch()
    {
        if (!chargedUp || Flying) return;
        Flying = true;
        MakeSpeedPositive();
        SwapAxes();
        savedDirection = direction.Value;
        direction.Value = 90f;
        TurnVisuals();
    }

    private void MakeSpeedPositive()
    {
        if (Flying) speed.Value = Mathf.Abs(speed.Value);
    }

    private void SwapAxes()
    {
        // Swap the zero-speed watchdog as well as the velocity writer.
        foreach (var action in velocities) (action.x, action.y) = (action.y, action.x);
        foreach (var action in probes) (action.x, action.y) = (action.y, action.x);
    }

    private void OnCollisionEnter2D(Collision2D collision) => CheckCeiling(collision);
    private void OnCollisionStay2D(Collision2D collision) => CheckCeiling(collision);

    private void CheckCeiling(Collision2D collision)
    {
        if (!Flying || !knight.cState.superDashing || knight.cState.transitioning) return;
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > -0.5f) continue;
            dash.SendEvent("HIT WALL");
            return;
        }
    }

    internal void LeaveScene(GatePosition? gate) => Entering = Flying && gate == GatePosition.top;

    internal IEnumerator EnterScene(IEnumerator entry)
    {
        Entering = false;
        // Use the normal bottom gate placement, camera handoff and fade. Replace only
        // the scripted jump into the room with the Superdash FSM's entry animation.
        while (entry.MoveNext())
        {
            if (knight.transitionState == HeroTransitionState.ENTERING_SCENE)
            {
                chargedUp = true;
                knight.SetSuperDashExit();
                dash.SendEvent("ENTER SUPER DASH");
                knight.FinishedEnteringScene();
                yield break;
            }
            yield return entry.Current;
        }
    }

    private void OnDisable()
    {
        Entering = false;
        ResetDash();
    }

    private void ResetDash()
    {
        chargedUp = false;
        if (!Flying) return;
        Flying = false;
        SwapAxes();
        direction.Value = savedDirection;
        foreach (var (part, position, rotation) in turned)
            if (part) part.SetLocalPositionAndRotation(position, rotation);
        turned.Clear();
        if (body) body.forceRenderingOff = wasHidden;
        if (sprite) sprite.enabled = false;
    }

    // Rotate only the rendered mesh, effects and attack trigger. The player body,
    // terrain probes and hurtbox must stay upright throughout the dash.
    private readonly List<(Transform part, Vector3 position, Quaternion rotation)> turned = new();
    private MeshRenderer body, sprite;
    private MeshFilter mesh, spriteMesh;
    private bool wasHidden;

    private void TurnVisuals()
    {
        if (!sprite)
        {
            body = GetComponent<MeshRenderer>();
            mesh = GetComponent<MeshFilter>();
            var visual = new GameObject("Upward Superdash", typeof(MeshFilter), typeof(MeshRenderer));
            visual.layer = gameObject.layer;
            visual.transform.SetParent(transform, false);
            sprite = visual.GetComponent<MeshRenderer>();
            spriteMesh = visual.GetComponent<MeshFilter>();
            sprite.sortingLayerID = body.sortingLayerID;
            sprite.sortingOrder = body.sortingOrder;
        }
        wasHidden = body.forceRenderingOff;
        body.forceRenderingOff = true;
        var damage = transform.Find("SuperDash Damage");
        Vector3 center = damage.GetComponent<BoxCollider2D>().offset;
        var turn = Quaternion.Euler(0f, 0f, -90f);
        Turn(sprite.transform);
        Turn(damage);
        var effects = transform.Find("Effects");
        foreach (var name in new[] { "SD Trail", "SD Burst", "SD Burst Glow", "SD Break",
            "Wall Hit Effect", "Dust Wall Impact", "Wall Rocks" })
            Turn(effects.Find(name));

        void Turn(Transform part)
        {
            if (!part) return;
            turned.Add((part, part.localPosition, part.localRotation));
            part.SetLocalPositionAndRotation(center + turn * (part.localPosition - center), turn * part.localRotation);
        }
    }

    private void LateUpdate()
    {
        if (!Flying) return;
        spriteMesh.sharedMesh = mesh.sharedMesh;
        sprite.sharedMaterial = body.sharedMaterial;
        sprite.enabled = body.enabled && !wasHidden;
    }
}
