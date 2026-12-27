using HutongGames.PlayMaker.Actions;
using KIS;

[HarmonyPatch(typeof(SetHP), nameof(SetHP.OnEnter))]
public class Patch_SetHP_OnEnter : GeneralPatch
{
    public static bool Prefix(SetHP __instance)
    {
        if (!KnightInSilksong.IsKnight || __instance.Fsm.Name is not ("Attack" or "Shield Hit")
            || __instance.hp.Name != "Enemy HP" || __instance.Fsm.GetFsmBool("FromKnight") == null)
            return true;

        var target = __instance.target.GetSafe(__instance);
        if (!target || !target.TryGetComponent<HealthManager>(out var health)
            || (!health.sendDamageTo && !health.hasSpecialDeath))
            return true;

        // HK summons subtract damage from local HP. Silksong can forward the hit
        // to a shared health pool or require a scripted death instead.
        int damage = health.hp - __instance.hp.Value;
        if (damage <= 0) return true;

        health.TakeDamage(new HitInstance
        {
            Source = __instance.Owner,
            AttackType = AttackTypes.Generic,
            DamageDealt = damage,
            // The summon FSM already computed the final damage.
            DamageScalingLevel = -1,
            Multiplier = 1f,
            SpecialType = (SpecialTypes)KnightInSilksong.KnightDamage,
            IsHeroDamage = true,
            IsFirstHit = true
        });

        // Follow the normal surviving-hit transition, skipping the local InstaDeath.
        __instance.Fsm.Event("FINISHED");
        __instance.Finish();
        return false;
    }
}
