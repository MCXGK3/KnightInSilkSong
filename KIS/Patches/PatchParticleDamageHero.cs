using KIS;

[HarmonyPatch(typeof(ParticleDamageHero), nameof(ParticleDamageHero.Start), MethodType.Normal)]
public class Patch_ParticleDamageHero_Start : GeneralPatch
{
    public static bool Prefix(ParticleDamageHero __instance)
    {
        return true;
    }
    public static void Postfix(ParticleDamageHero __instance)
    {
        EnsureKnightCollider(__instance);
    }

    internal static void EnsureKnightCollider(ParticleDamageHero instance)
    {
        if (!instance || !instance.system) return;
        var knight = Knight.HeroController.UnsafeInstance;
        if (!knight) return;
        var heroBoxGo = knight.gameObject.FindGameObjectInChildren("HeroBox");
        if (!heroBoxGo) return;
        var knightCollider = heroBoxGo.GetComponent<Collider2D>();
        if (!knightCollider) return;

        ParticleSystem.TriggerModule trigger = instance.system.trigger;
        for (int i = 0; i < trigger.colliderCount; i++)
        {
            if (trigger.GetCollider(i) == knightCollider) return;
        }
        trigger.AddCollider(knightCollider);
    }

    internal static void EnsureAllInScene()
    {
        foreach (var pdh in UnityEngine.Object.FindObjectsByType<ParticleDamageHero>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            EnsureKnightCollider(pdh);
        }
    }
}
[HarmonyPatch(typeof(ParticleDamageHero), nameof(ParticleDamageHero.OnParticleTrigger), MethodType.Normal)]
public class Patch_ParticleDamageHero_OnParticleTrigger : GeneralPatch
{
    public static bool Prefix(ParticleDamageHero __instance)
    {
        if (KnightInSilksong.IsKnight)
        {
            OnParticleTriggerForKnight(__instance);
            return false;
        }
        return true;
    }
    public static void OnParticleTriggerForKnight(ParticleDamageHero __instance)
    {
        if (__instance.system.GetSafeTriggerParticlesSize(ParticleSystemTriggerEventType.Enter) > 0)
        {
            var heroBox = Knight.HeroController.instance.gameObject
                .FindGameObjectInChildren("HeroBox").GetComponent<Knight.HeroBox>();
            if (!Knight.HeroBox.inactive)
            {
                heroBox.CheckForDamageHero(__instance.gameObject);
            }
        }
    }

    public static void Postfix(ParticleDamageHero __instance)
    {
    }
}
