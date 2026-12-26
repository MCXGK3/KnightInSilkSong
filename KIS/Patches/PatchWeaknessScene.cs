using SetBoolAction = HutongGames.PlayMaker.Actions.SetPlayerDataBool;
using KIS;

[HarmonyPatch(typeof(SetBoolAction), "OnEnter")]
internal class Patch_WeaknessScene : GeneralPatch
{
    public static void Prefix(SetBoolAction __instance)
    {
        // The weakened walk uses Hornet's turn events and animation-driven facing.
        // Hand off before the first action sets invincibility on the active hero.
        if (KnightInSilksong.IsKnight && __instance.boolName.Value == "isInvincible"
            && __instance.value.Value && __instance.State.Name == "Take Control"
            && __instance.Fsm.Name == "Control"
            && __instance.Owner.name is "Weakness Cog Drop Scene" or "Weakness Scene Act3 Final")
        {
            // The trigger can fire before KeepHornet.Update copies this physics step.
            HeroController.instance.transform.position = Knight.HeroController.instance.transform.position;
            KnightInSilksong.Instance.SetKnightActive(false);
        }
    }
}
