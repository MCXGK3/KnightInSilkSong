using KIS;
using GlobalEnums;
using System.Reflection.Emit;

[HarmonyPatch(typeof(Knight.HeroController), "CheckStillTouchingWall")]
public class Patch_HeroController_CheckStillTouchingWall : GeneralPatch
{
    // An upward dash can brush a side wall. Its impact is handled by ceiling contacts.
    public static bool Prefix(Knight.HeroController __instance, ref bool __result)
    {
        if (!__instance.cState.superDashing || !__instance.TryGetComponent<UpwardSuperDash>(out var dash)
            || !dash.Flying) return true;
        __result = false;
        return false;
    }

    private static NonSlider GetActiveNonSlider(Component component)
    {
        var nonSlider = component.GetComponent<NonSlider>();
        return nonSlider && nonSlider.IsActive ? nonSlider : null;
    }

    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var getComponent = AccessTools.Method(typeof(Component), nameof(Component.GetComponent),
            Type.EmptyTypes, new[] { typeof(NonSlider) });
        var replacement = AccessTools.Method(typeof(Patch_HeroController_CheckStillTouchingWall),
            nameof(GetActiveNonSlider));
        int count = 0;
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(getComponent))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = replacement;
                count++;
            }
            yield return instruction;
        }
        if (count != 3) $"Expected 3 Knight wall probes, found {count}".LogError();
    }
}

[HarmonyPatch(typeof(Knight.HeroController), "LocateSpawnPoint", MethodType.Normal)]
public class Patch_HeroController_LocateSpawnPoint : GeneralPatch
{
    public static bool Prefix(Knight.HeroController __instance, ref Transform __result)
    {
        if (KnightInSilksong.IsKnight)
        {
            __result = global::HeroController.instance.LocateSpawnPoint();
            return false;
        }
        return true;
    }
}
[HarmonyPatch(typeof(Knight.HeroController), "CharmUpdate", MethodType.Normal)]
public class Patch_HeroController_CharmUpdate : GeneralPatch
{
    public static void Postfix(Knight.HeroController __instance)
    {
        if (KnightInSilksong.IsKnight)
        {
            PlayMakerFSM.BroadcastEvent("CHARM EQUIP CHECK");
            PlayMakerFSM.BroadcastEvent("CHARM INDICATOR CHECK");
            EventRegister.SendEvent("UPDATE BLUE HEALTH");
        }
    }
}
[HarmonyPatch(typeof(Knight.HeroController), "Attack", MethodType.Normal)]
public class Patch_HeroController_Attack : GeneralPatch
{
    public static bool Prefix(Knight.HeroController __instance, AttackDirection attackDir)
    {
        if (KnightInSilksong.IsKnight)
        {
            HeroController.instance.IncrementAttackCounter();
        }
        return true;
    }
}

[HarmonyPatch(typeof(Knight.HeroController), "FinishedEnteringScene", MethodType.Normal)]
public class Patch_Knight_HeroController_FinishedEnteringScene : GeneralPatch
{
    public static void Postfix()
    {
        EventRegister.SendEvent("ENTERING SCENE");
    }
}

[HarmonyPatch(typeof(Knight.HeroController), "TakeDamage", MethodType.Normal)]
public class Patch_Knight_HeroController_TakeDamage : GeneralPatch
{
    public static HazardType last_hazard_type;
    public static bool Prefix(Knight.HeroController __instance, GameObject go, CollisionSide damageSide, int damageAmount, ref int hazardType, ref int __state)
    {
        __state = __instance?.playerData != null
            ? __instance.playerData.health + __instance.playerData.healthBlue
            : -1;
        if (KnightInSilksong.IsKnight)
        {
            last_hazard_type = (HazardType)hazardType;
            if (hazardType == (int)HazardType.LAVA)
            {
                hazardType = (int)HazardType.SPIKES;
            }
            else if (hazardType == KnightInSilksong.HazardType_NORESPOND)
            {

                hazardType = (int)HazardType.LAVA;
            }
            else if (hazardType != (int)HazardType.NON_HAZARD &&
                     hazardType != (int)HazardType.ENEMY &&
                     hazardType != (int)HazardType.EXPLOSION)
            {
                hazardType = (int)HazardType.SPIKES;
            }

        }
        return true;
    }

    public static void Postfix(Knight.HeroController __instance, GameObject go, int __state)
    {
        if (__state < 0 || !__instance || __instance.playerData == null || __instance.cState.dead) return;
        int after = __instance.playerData.health + __instance.playerData.healthBlue;
        if (after < __state && go && go.TryGetComponent<DamageHero>(out var damager))
        {
            KnightAcidMaggotController.ApplyAcidDamageProperties(damager);
        }
    }
}
[HarmonyPatch(typeof(Knight.HeroController), "Die", MethodType.Normal)]
public class Patch_Knight_HeroController_Die : GeneralPatch
{
    public static bool Prefix(Knight.HeroController __instance)
    {
        if (!KnightInSilksong.IsKnight || __instance.cState.dead)
        {
            return true;
        }

        if (GameManager.instance != null && GameManager.instance.IsMemoryScene())
        {
            var pd = PlayerData.instance;
            if (pd != null)
            {
                if (!string.IsNullOrEmpty(pd.nonLethalRespawnMarker))
                {
                    pd.tempRespawnMarker = pd.nonLethalRespawnMarker;
                    pd.nonLethalRespawnMarker = null;
                }
                if (pd.nonLethalRespawnType != 0)
                {
                    pd.tempRespawnType = pd.nonLethalRespawnType;
                    pd.nonLethalRespawnType = 0;
                }
                if (!string.IsNullOrEmpty(pd.nonLethalRespawnScene))
                {
                    pd.tempRespawnScene = pd.nonLethalRespawnScene;
                    pd.nonLethalRespawnScene = null;
                }
            }
        }

        return true;
    }
}
[HarmonyPatch(typeof(Knight.HeroController), "CanTakeDamage", MethodType.Normal)]
public class Patch_Knight_HeroController_CanTakeDamage : GeneralPatch
{
    public static bool Prefix(Knight.HeroController __instance, ref bool __result)
    {
        if (__instance.damageMode == DamageMode.HAZARD_ONLY || __instance.cState.shadowDashing || __instance.parryInvulnTimer > 0)
        {
            __result = false;
            return false;
        }
        return true;
    }
}
[HarmonyPatch(typeof(Knight.HeroController), "HazardRespawn", MethodType.Normal)]
public class Patch_Knight_HeroController_HazardRespawn : GeneralPatch
{
    public static bool Prefix(Knight.HeroController __instance)
    {
        __instance.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Dynamic;
        return true;
    }
}

[HarmonyPatch]
public class Give_One_WallJump : GeneralPatch
{
    public static bool used_walljump = false;
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Knight.HeroController), "DoWallJump", MethodType.Normal)]
    public static void Knight_HeroController_DoWallJump_PostFix(Knight.HeroController __instance)
    {
        if (KnightInSilksong.IsKnight)
        {
            used_walljump = true;
        }
    }
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Knight.HeroController), "BackOnGround", MethodType.Normal)]
    public static void Postfix(Knight.HeroController __instance)
    {
        if (KnightInSilksong.IsKnight)
        {
            used_walljump = false;
        }
    }


}
[HarmonyPatch(typeof(Knight.HeroController), "CanInfiniteAirJump", MethodType.Normal)]
public class Patch_Knight_HeroController_CanInfiniteAirJump : GeneralPatch
{
    public static void Postfix(Knight.HeroController __instance, ref bool __result)
    {

        if (__result)
        {
            var animator = Knight.HeroController.instance.GetComponent<tk2dSpriteAnimator>();
            animator.Stop();
            animator.state.LogInfo();
        }

    }
}
[HarmonyPatch]
public class Patch_Knight_HeroController_DieFromHazard : GeneralPatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(Knight.HeroController), nameof(Knight.HeroController.DieFromHazard), MethodType.Normal)]
    public static bool Prefix(Knight.HeroController __instance, ref HazardType hazardType, float angle)
    {
        if (Patch_Knight_HeroController_TakeDamage.last_hazard_type == HazardType.LAVA)
        {
            hazardType = HazardType.LAVA;
        }
        return true;
    }
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Knight.HeroController), nameof(Knight.HeroController.DieFromHazard), MethodType.Normal)]
    public static void Postfix(Knight.HeroController __instance, HazardType hazardType, float angle)
    {
        if (hazardType == HazardType.LAVA)
        {
            GameObject obj4 = HeroController.instance.lavaDeathPrefab.Spawn();
            obj4.transform.position = Knight.HeroController.instance.transform.position;
            obj4.transform.localScale = Knight.HeroController.instance.transform.lossyScale;
            DeliveryQuestItem.BreakAll();
        }
    }
}
[HarmonyPatch(typeof(Knight.HeroController), nameof(Knight.HeroController.FaceLeft), MethodType.Normal)]
public class Patch_Knight_HeroController_FaceLeft : GeneralPatch
{
    public static void Postfix(Knight.HeroController __instance)
    {
        KISHelper.ApplyKnightScale(__instance);
    }
}
[HarmonyPatch(typeof(Knight.HeroController), nameof(Knight.HeroController.FaceRight), MethodType.Normal)]
public class Patch_Knight_HeroController_FaceRight : GeneralPatch
{
    public static void Postfix(Knight.HeroController __instance)
    {
        KISHelper.ApplyKnightScale(__instance);
    }
}
[HarmonyPatch(typeof(Knight.HeroController), nameof(Knight.HeroController.FlipSprite), MethodType.Normal)]
public class Patch_Knight_HeroController_FlipSprite : GeneralPatch
{
    public static void Postfix(Knight.HeroController __instance)
    {
        KISHelper.ApplyKnightScale(__instance);
    }
}
[HarmonyPatch(typeof(Knight.HeroController), nameof(Knight.HeroController.SetHeroParent), MethodType.Normal)]
public class Patch_Knight_HeroController_SetHeroParent : GeneralPatch
{
    public static void Postfix(Knight.HeroController __instance)
    {
        var hornet = HeroController.UnsafeInstance;
        if (KnightInSilksong.IsKnight && hornet != null && hornet.transform.parent != __instance.transform.parent)
        {
            hornet.SetHeroParent(__instance.transform.parent);
        }
        KISHelper.ApplyKnightScale(__instance);
    }
}
[HarmonyPatch(typeof(Knight.HeroController), nameof(Knight.HeroController.Update10), MethodType.Normal)]
public class Patch_Knight_HeroController_Update10 : GeneralPatch
{
    public static bool Prefix(Knight.HeroController __instance)
    {
        if (__instance.isGameplayScene)
        {
            __instance.OutOfBoundsCheck();
            // First activation can restore interpolation after the platform handoff.
            if (KnightInSilksong.IsKnight && __instance.transform.parent)
                Patch_HeroPlatformStick.UpdateInterpolation(__instance);
        }
        KISHelper.ApplyKnightScale(__instance);
        if (__instance.transform.position.z != 0.004f)
        {
            __instance.transform.SetPositionZ(0.004f);
        }
        return false;
    }
}
[HarmonyPatch(typeof(Knight.HeroController), nameof(Knight.HeroController.DoDoubleJump), MethodType.Normal)]
public class Patch_Knight_HeroController_DoDoubleJump : GeneralPatch
{
    public static void Postfix(Knight.HeroController __instance)
    {
        if (Knight.PlayerData.instance.infiniteAirJump)
            __instance.doubleJumped = false;
    }
}
[HarmonyPatch(typeof(Knight.HeroController), nameof(Knight.HeroController.FindGroundPoint), MethodType.Normal)]
public class Patch_Knight_HeroController_FindGroundPoint : GeneralPatch
{
    private const int GroundLayerMask = (1 << (int)PhysLayers.TERRAIN) | (1 << (int)PhysLayers.HERO_DETECTOR);

    public static bool Prefix(Knight.HeroController __instance, Vector2 startPoint, bool useExtended, ref Vector3 __result)
    {
        float distance = useExtended ? __instance.FIND_GROUND_POINT_DISTANCE_EXT : __instance.FIND_GROUND_POINT_DISTANCE;
        if (!Helper.IsRayHittingNoTriggers(startPoint, Vector2.down, distance, GroundLayerMask, out var hit))
        {
            $"FindGroundPoint: Could not find ground point below {startPoint} (distance {distance}), falling back to startPoint.".LogWarning();
            __result = new Vector3(startPoint.x, startPoint.y, __instance.transform.position.z);
            return false;
        }
        __result = new Vector3(
            hit.point.x,
            hit.point.y + __instance.col2d.bounds.extents.y - __instance.col2d.offset.y + 0.01f,
            __instance.transform.position.z);
        return false;
    }
}
[HarmonyPatch(typeof(Knight.HeroController), "FindGroundPointY", MethodType.Normal)]
public class Patch_Knight_HeroController_FindGroundPointY : GeneralPatch
{
    private const int GroundLayerMask = (1 << (int)PhysLayers.TERRAIN) | (1 << (int)PhysLayers.HERO_DETECTOR);

    public static bool Prefix(Knight.HeroController __instance, float x, float y, bool useExtended, ref float __result)
    {
        float distance = useExtended ? __instance.FIND_GROUND_POINT_DISTANCE_EXT : __instance.FIND_GROUND_POINT_DISTANCE;
        if (!Helper.IsRayHittingNoTriggers(new Vector2(x, y), Vector2.down, distance, GroundLayerMask, out var hit))
        {
            $"FindGroundPointY: Could not find ground point below ({x},{y}) (distance {distance}), falling back to y.".LogWarning();
            __result = y;
            return false;
        }
        __result = hit.point.y + __instance.col2d.bounds.extents.y - __instance.col2d.offset.y + Physics2D.defaultContactOffset;
        return false;
    }
}
[HarmonyPatch(typeof(Knight.HeroController), nameof(Knight.HeroController.AddHealth), MethodType.Normal)]
public class Patch_Knight_HeroController_AddHealth : GeneralPatch
{
    public static bool Prefix(Knight.HeroController __instance)
    {
        return !KnightAcidMaggotController.TryConsumeMaggotOnFocusHeal(__instance);
    }
}
