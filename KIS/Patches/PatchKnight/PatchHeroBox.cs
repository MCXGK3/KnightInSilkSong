using GlobalEnums;
using KIS;

[HarmonyPatch(typeof(Knight.HeroBox), "CheckForDamage", MethodType.Normal)]
public class Patch_Knight_HeroBox_CheckForDamage : GeneralPatch
{
    public static bool Prefix(Collider2D otherCollider)
    {
        if (!KnightInSilksong.IsKnight || !otherCollider.TryGetComponent<DamageHero>(out var source))
            return true;
        // A planted stake keeps its collider and damage value for nail interaction.
        return source.isActiveAndEnabled && source.CanCauseDamage;
    }
}
[HarmonyPatch(typeof(Knight.HeroBox), "ApplyBufferedHit", MethodType.Normal)]
public class Patch_Knight_HeroBox_ApplyBufferedHit : GeneralPatch
{
    public static bool Prefix(Knight.HeroBox __instance)
    {
        if (!KnightInSilksong.IsKnight) return true;
        // Enemy hits can be buffered until LateUpdate. Use the actual source,
        // not the flags from the last collider that touched the hero.
        var obj = __instance.damagingObject;
        if (!obj || !obj.TryGetComponent<DamageHero>(out var source)
            || !source.isActiveAndEnabled || !source.CanCauseDamage)
        {
            __instance.isHitBuffered = false;
            return false;
        }
        if (__instance.damageDealt > 0 && (source.damagePropertyFlags & DamagePropertyFlags.Flame) != 0)
            __instance.damageDealt = 2;
        return true;
    }
}
