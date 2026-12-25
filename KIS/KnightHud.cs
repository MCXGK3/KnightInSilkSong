using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using KIS.Utils;

namespace KIS;

public partial class KnightInSilksong
{
    private Transform oriCountersParent;
    private Vector3 oriCountersLocalPos;

    private static void SetupKnightHud(GameObject hud, Transform hornetHud)
    {
        // The shared parent owns the HUD size and hidden offset.
        var root = hud.transform;
        root.SetParent(hornetHud.parent, false);
        var initialPosition = root.localPosition;
        initialPosition.z = hornetHud.localPosition.z;
        root.localPosition = initialPosition;
        var initialScale = root.localScale;

        var slideOut = hud.LocateMyFSM("Slide Out");
        if (!slideOut) return;

        // The parent's offset can change after Init, including while the HUD is hidden.
        foreach (var read in slideOut.GetActions<GetPosition>("Init"))
            read.space = Space.Self;
        foreach (var write in slideOut.GetActions<SetPosition>("Out"))
            write.space = Space.Self;
        foreach (var write in slideOut.GetActions<SetPosition>("Come In"))
            write.space = Space.Self;

        void ResetTransform()
        {
            root.localPosition = initialPosition;
            root.localScale = initialScale;
        }

        slideOut.InsertCustomAction("Init", ResetTransform, 0);

        slideOut.AddCustomAction("Idle", (fsm) =>
        {
            var liquid = fsm.FsmVariables.FindFsmGameObject("Liquid")?.Value;
            if (liquid && liquid.TryGetComponent<MeshRenderer>(out var liquidRenderer))
            {
                liquidRenderer.enabled = true;
            }
            var health = fsm.FsmVariables.FindFsmGameObject("Health")?.Value;
            if (health)
            {
                FSMUtility.SendEventToGameObject(health, "HUD IN");
            }
        });

        if (slideOut.Fsm.GetState("Reset") == null)
        {
            var resetState = slideOut.AddState("Reset");
            resetState.AddCustomAction(() =>
            {
                ResetTransform();
                var liquid = slideOut.FsmVariables.FindFsmGameObject("Liquid")?.Value;
                if (liquid && liquid.TryGetComponent<MeshRenderer>(out var liquidRenderer))
                {
                    liquidRenderer.enabled = true;
                }
            });
            slideOut.AddGlobalTransition(FsmEvent.Disable.Name, "Reset");
        }
    }

    internal PlayMakerFSM GetActiveHudSlideOutFsm()
    {
        if (IsKnight && hud_instance)
        {
            return hud_instance.LocateMyFSM("Slide Out");
        }
        return HudCanvas.instance ? HudCanvas.instance.gameObject.LocateMyFSM("Slide Out") : null;
    }

    internal void DisableOriHud()
    {
        if (!HudCanvas.instance || !hud_instance) return;
        var oriSlideOut = HudCanvas.instance.gameObject.LocateMyFSM("Slide Out");
        var counters = oriSlideOut.FsmVariables.FindFsmGameObject("Counters Parent")?.Value;

        oriSlideOut.RemoveTransition("Out", "IN");
        oriSlideOut.SendEvent("OUT INSTANT");
        HudCanvas.instance.gameObject.transform.SetScale2D(Vector2.one);
        HudCanvas.instance.gameObject.LocateMyFSM("Globalise").enabled = false;
        var globalHud = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("HUD Canvas");
        if (globalHud != null) globalHud.Value = hud_instance;

        if (counters != null)
        {
            var counterTransform = counters.transform;
            if (oriCountersParent == null && counterTransform.parent != hud_instance.transform)
            {
                oriCountersParent = counterTransform.parent;
                oriCountersLocalPos = counterTransform.localPosition;
            }
            // Keep the normal-size placement relative to the Knight HUD, even when hidden.
            counterTransform.SetParent(hud_instance.transform, false);
            counterTransform.localPosition = new Vector3(8.686f, -7.695f, 0);
            counterTransform.localScale = Vector3.one;
            counters.GetComponent<PositionRelativeTo>()?.previousPos = counterTransform.position;
        }
    }

    internal void EnableOriHud()
    {
        if (!HudCanvas.instance) return;
        var oriSlideOut = HudCanvas.instance.gameObject.LocateMyFSM("Slide Out");
        var counters = oriSlideOut.FsmVariables.FindFsmGameObject("Counters Parent")?.Value;
        if (counters != null && oriCountersParent != null && counters.transform.parent != oriCountersParent)
        {
            counters.transform.SetParent(oriCountersParent, false);
            counters.transform.localPosition = oriCountersLocalPos;
            counters.GetComponent<PositionRelativeTo>()?.previousPos = counters.transform.position;
        }

        HudCanvas.instance.gameObject.LocateMyFSM("Globalise").enabled = true;
        var globalHud = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("HUD Canvas");
        if (globalHud != null) globalHud.Value = HudCanvas.instance.gameObject;

        var outState = oriSlideOut.GetValidState("Out");
        if (outState != null && !outState.Transitions.Any(t => t.EventName == "IN"))
        {
            oriSlideOut.AddTransition("Out", "IN", "In Wait");
        }
        oriSlideOut.SendEvent("IN");
    }
}
