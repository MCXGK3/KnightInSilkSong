using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;

namespace KIS;

internal static class DreamNailInteraction
{
    private static PlayMakerFSM grandGate;

    // Keep the shrine check and the choir. Only the two checks for releasing
    // the Needolin should be ignored after a successful Dream Nail strike.
    internal static bool IsOpeningGrandGate(CheckHeroPerformanceRegionBase action)
    {
        if (!grandGate || action.Fsm.FsmComponent != grandGate) return false;
        if (action.State.Name is "NPCs Singing Wait" or "Start Gate") return true;
        grandGate = null;
        return false;
    }

    internal static bool TryInteract(CheckHeroPerformanceRegionBase action,
        HeroPerformanceRegion.AffectedState range)
    {
        var fsm = action.Fsm;
        var owner = fsm.GameObject;
        switch (action.State.Name)
        {
            case "Playing" when fsm.Name == "Control"
                && owner.name.StartsWith("Song_Gate_set", StringComparison.Ordinal):
                fsm.Event("OPEN");
                return true;
            case "In Range" when fsm.Name == "Control" && owner.name == "Boss Scene"
                && owner.scene.name == "Coral_Judge_Arena"
                && range == HeroPerformanceRegion.AffectedState.ActiveInner:
                grandGate = fsm.FsmComponent;
                return false;
            case "Playing Wait" when fsm.Name == "DJ Get Sequence":
                fsm.Event("FINISHED");
                return true;
            // The preview immediately cancels without Hornet's memory song.
            // Replaying the slash there would loop back into In Zone every frame.
            case "In Zone" when fsm.Name == "Deep Memory Pre Enter Effect":
                return true;
            case "Fade Up" when fsm.Name == "FSM" && owner.name == "thread_memory"
                && CanEnterMemory(fsm):
                fsm.SetState("Deep Memory Enter");
                return true;
            default:
                return false;
        }
    }

    private static bool CanEnterMemory(Fsm fsm)
    {
        if (!PlayerData.instance.hasNeedolinMemoryPowerup) return false;
        if (fsm.GameObject.scene.name is not ("Ant_Queen" or "Clover_01" or "Coral_Tower_01" or "Shellwood_11b"))
            return false;

        // Activated records previous visits. The same entrance can be used again.
        var vars = fsm.Variables;
        return vars.FindFsmBool("Allow Memory Enter")?.Value == true
            && vars.FindFsmBool("Burst To Event")?.Value == true
            && vars.FindFsmBool("Event Custom")?.Value == false;
    }
}
