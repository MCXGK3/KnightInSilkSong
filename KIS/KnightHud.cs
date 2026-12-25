using HutongGames.PlayMaker;
using KIS.Utils;

namespace KIS;

public partial class KnightInSilksong
{
    private Transform oriCountersParent;
    private Vector3 oriCountersLocalPos;

    private static void SetupKnightHud(GameObject hud, Transform hornetHud)
    {
        var root = hud.transform;
        root.SetParent(hornetHud.parent, true);
        var initialPosition = root.localPosition;
        var initialScale = root.localScale;

        var slideOut = hud.LocateMyFSM("Slide Out");
        if (!slideOut) return;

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
            counterTransform.SetParent(hud_instance.transform);
            counterTransform.position = new Vector3(-0.024f, -1.095f, 0);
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
            counters.transform.SetParent(oriCountersParent);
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
