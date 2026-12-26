using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using KIS;

[HarmonyPatch(typeof(CallMethodProper), "PreCache")]
class PatchCallMethodProper : GeneralPatch
{
    // These calls belong to the native controller even if the scene resolved
    // its Hero variable while the Knight was active.
    internal static bool UsesHornet(CallMethodProper action) =>
        action.behaviour?.Value == nameof(HeroController)
        && action.methodName?.Value is "EnterUpdraft" or "ExitUpdraft" or "IsInputBlocked"
            or "ClearEffects" or "get_IsInLifebloodState" or "SetSilkRegenBlocked"
            or "SendHeroDamagedEvent"
        && Knight.HeroController.SilentInstance
        && action.Fsm.GetOwnerDefaultTarget(action.gameObject) == Knight.HeroController.SilentInstance.gameObject;

    internal static bool IsSoulOrbInit(CallMethodProper action) =>
        action.methodName?.Value == nameof(Knight.HeroController.ClearMP)
        && action.behaviour?.Value == nameof(HeroController)
        && action.Fsm?.Name == "Soul Orb Control"
        && action.State?.Name == "Init";

    public static bool Prefix(CallMethodProper __instance)
    {
        if (UsesHornet(__instance))
        {
            __instance.component = HeroController.UnsafeInstance;
            __instance.errorString = string.Empty;
            __instance.DoCache(typeof(HeroController));
            return false;
        }
        if (!IsSoulOrbInit(__instance)) return true;
        __instance.component = Knight.HeroController.SilentInstance;
        __instance.errorString = string.Empty;
        __instance.DoCache(typeof(Knight.HeroController));
        return false;
    }

    public static void Postfix(CallMethodProper __instance)
    {

    }
    static void Log(object msg)
    {
        KnightInSilksong.logger.LogInfo(msg);
    }
    static void Orig_PreCache(CallMethodProper __instance)
    {
        GameObject ownerDefaultTarget = __instance.Fsm.GetOwnerDefaultTarget(__instance.gameObject);
        if (ownerDefaultTarget == null)
        {
            Log("ownerDefaultTarget is null ");
            return;
        }

        __instance.component = ownerDefaultTarget.GetComponent(__instance.behaviour.Value) as MonoBehaviour;
        if (__instance.component == null)
        {
            Log("component is null ");
            return;
        }

        __instance.cachedType = __instance.component.GetType();
        try
        {
            __instance.cachedMethodInfo = __instance.cachedType.GetMethod(__instance.methodName.Value);
        }
        catch (AmbiguousMatchException)
        {

            Type[] types = __instance.parameters.Select((FsmVar fsmVar) => fsmVar.RealType).ToArray();
            __instance.cachedMethodInfo = __instance.cachedType.GetMethod(__instance.methodName.Value, types);
        }

        if (__instance.cachedMethodInfo == null)
        {
            __instance.errorString = $"{__instance.errorString} CallMethodProper Method Name is invalid: {__instance.behaviour.Value}::{__instance.methodName.Value}\n";
        }
        else
        {
            __instance.cachedParameterInfo = __instance.cachedMethodInfo.GetParameters();
        }
    }
}

[HarmonyPatch(typeof(CallMethodProper), "DoMethodCall")]
class PatchDoMethodCall : GeneralPatch
{
    public static bool Prefix(CallMethodProper __instance)
    {
        // Log(__instance.fsm.name);
        // Log(__instance.fsm.GameObject.name);
        // return true;
        try
        {
            Modified_DoMethodCall(__instance);
        }
        catch (Exception e)
        {
            Log(__instance.fsm.GameObject.name + " " + __instance.fsm.name + " " + __instance.State.name + " " + __instance.behaviour.value + __instance.methodName.value);
            Log(e);
        }
        return false;
    }

    public static void Postfix(CallMethodProper __instance)
    {

    }
    static void Log(object msg)
    {
        KnightInSilksong.logger.LogInfo(msg);
    }
    public static void WarpToDreamGate(GameManager gm)
    {
        DreamGateManager.WarpToDreamGate(gm);
    }

    // Scene FSMs resolve the global Hero to Knight. Keep Hornet in charge of
    // control locks and let our HeroController patches mirror the result.
    private static bool TryRouteControl(CallMethodProper action)
    {
        var method = action.methodName.Value;
        if (method is not ("RegainControl" or "RelinquishControl" or "StartAnimationControl" or "StopAnimationControl"))
            return false;

        var knight = Knight.HeroController.SilentInstance;
        var hornet = HeroController.UnsafeInstance;
        if (!knight || !hornet || action.Fsm.GetOwnerDefaultTarget(action.gameObject) != knight.gameObject
            || action.Fsm.GameObject.transform.IsChildOf(knight.transform))
            return false;

        var args = action.parameters;
        if (method == "RegainControl" && args.Length == 1 && args[0].RealType == typeof(bool))
            hornet.RegainControl(args[0].boolValue);
        else if (args.Length != 0) return false;
        else if (method == "RegainControl") hornet.RegainControl();
        else if (method == "RelinquishControl") hornet.RelinquishControl();
        else if (method == "StartAnimationControl") hornet.StartAnimationControl();
        else hornet.StopAnimationControl();
        return true;
    }

    // PlayMaker's public method lookup cannot see the Knight's private cancel methods.
    private static bool TryCancelKnightAction(CallMethodProper action)
    {
        var method = action.methodName.Value;
        if (method is not ("CancelAttack" or "CancelDamageRecoil" or "CancelDamageRecoilSimple")
            || action.parameters.Length != 0) return false;

        var knight = Knight.HeroController.SilentInstance;
        if (!knight || action.Fsm.GetOwnerDefaultTarget(action.gameObject) != knight.gameObject)
            return false;

        if (method == "CancelAttack") knight.CancelAttack();
        else knight.CancelDamageRecoil();
        return true;
    }

    private static void Modified_DoMethodCall(CallMethodProper __instance)
    {
        if (PatchCallMethodProper.IsSoulOrbInit(__instance))
        {
            var knight = Knight.HeroController.SilentInstance;
            if (knight)
            {
                __instance.component = knight;
                knight.ClearMP();
                // Re-enabling the same HUD after a character switch is not a new game.
                __instance.Enabled = false;
            }
            __instance.Finish();
            return;
        }

        if (string.IsNullOrEmpty(__instance.behaviour.Value) || string.IsNullOrEmpty(__instance.methodName.Value))
        {
            __instance.Finish();
            return;
        }
        if (__instance.behaviour.value == "CharmIconList" && __instance.methodName.value == "GetSprite")
        {
            if (CharmIconList.Instance != null)
            {
                __instance.parameters[0].UpdateValue();
                __instance.storeResult.SetValue(CharmIconList.Instance.GetSprite((int)__instance.parameters[0].intValue));
            }
            __instance.Finish();
            return;
        }
        if (KnightInSilksong.IsKnight)
        {
            foreach (var par in __instance.parameters)
            {
                par.UpdateValue();
            }
            // used for handling method that not exists in Knight.HeroController
            if (__instance.behaviour.value == "HeroController")
            {
                if (TryRouteControl(__instance))
                {
                    __instance.Finish();
                    return;
                }
                if (__instance.methodName.value == "TakeQuickDamage")
                {
                    bool temp_inv = Knight.PlayerData.instance.isInvincible;
                    Knight.PlayerData.instance.isInvincible = false;
                    __instance.parameters[0].UpdateValue();
                    Knight.HeroController.instance.TakeDamage(null, GlobalEnums.CollisionSide.other, __instance.parameters[0].intValue, (int)KnightInSilksong.HazardType_NORESPOND);
                    Knight.PlayerData.instance.isInvincible = temp_inv;
                    __instance.Finish();
                    return;
                }
                else if (__instance.methodName.value == "TakeQuickDamageSimple")
                {
                    bool temp_inv = Knight.PlayerData.instance.isInvincible;
                    Knight.PlayerData.instance.isInvincible = false;
                    __instance.parameters[0].UpdateValue();
                    Knight.HeroController.instance.TakeDamage(null, GlobalEnums.CollisionSide.other, __instance.parameters[0].intValue, (int)KnightInSilksong.HazardType_NORESPOND);
                    Knight.PlayerData.instance.isInvincible = temp_inv;
                    __instance.Finish();
                    return;
                }
                else if (TryCancelKnightAction(__instance))
                {
                    __instance.Finish();
                    return;
                }
                else if (__instance.methodName.value == "WillDoBellBindHit")
                {
                    __instance.storeResult.SetValue(false);
                    __instance.Finish();
                    return;
                }
                else if (__instance.methodName.value == "ActivateVoidAcid")
                {
                    __instance.Finish();
                    return;
                }
                else if (__instance.methodName.value == "CanTakeDamage")
                {
                    bool result = false;
                    result |= Traverse.Create(Knight.HeroController.instance).Method("CanTakeDamage").GetValue<bool>();
                    __instance.storeResult.SetValue(result);
                    __instance.Finish();
                    return;
                }
                else if (__instance.methodName.value == "GetEntryGateName")
                {
                    string result = GameManager.instance.GetEntryGateName();
                    __instance.storeResult.SetValue(result);
                    __instance.Finish();

                    return;
                }
                else if (__instance.methodName.value == "AddSilk")
                {
                    __instance.parameters[0].UpdateValue();
                    __instance.parameters[1].UpdateValue();
                    HeroController.instance.AddSilk(__instance.parameters[0].intValue, __instance.parameters[1].boolValue);
                    __instance.Finish();
                    return;
                }
                else if (__instance.methodName.value == "EnterUpdraft" && PrepatcherPlugin.PlayerDataAccess.hasBrolly)
                {
                    // InfiniteAirJumpEnabled already observes Hornet's nested updraft count.
                    Knight.HeroController.instance.airDashed = false;
                    Knight.HeroController.instance.doubleJumped = false;
                }
                else if (__instance.methodName.value == "StartAnimationControlToIdle")
                {
                    HeroController.instance.StartAnimationControlToIdle();
                }
                else if (__instance.methodName.value == nameof(HeroController.AddToMaxSilkRegen))
                {
                    __instance.parameters[0].UpdateValue();
                    HeroController.instance.AddToMaxSilkRegen(__instance.parameters[0].intValue);
                    __instance.Finish();
                    return;
                }
                else if (__instance.methodName.value == nameof(HeroController.CocoonBroken))
                {
                    HeroController.instance.CocoonBroken();
                    __instance.Finish();
                    return;
                }
                else if (__instance.methodName.value == nameof(HeroController.AddGeo))
                {
                    HeroController.instance.AddGeo(__instance.parameters[0].intValue);
                    __instance.Finish();
                    return;
                }
                else if (__instance.methodName.value == nameof(HeroController.AddGeoQuietly))
                {
                    HeroController.instance.AddGeoQuietly(__instance.parameters[0].intValue);
                    __instance.Finish();
                    return;
                }
                else if (__instance.methodName.value == nameof(HeroController.AddGeoToCounter))
                {
                    HeroController.instance.AddGeoToCounter(__instance.parameters[0].intValue);
                    __instance.Finish();
                    return;
                }
            }
            if (__instance.behaviour.value == "GameManager")
            {
                if (__instance.methodName.value == "WarpToDreamGate")
                {
                    WarpToDreamGate(GameManager.instance);
                    __instance.Finish();
                    return;
                }
            }
        }

        GameObject ownerDefaultTarget = __instance.Fsm.GetOwnerDefaultTarget(__instance.gameObject);
        if (ownerDefaultTarget == null)
        {
            return;
        }

        __instance.component = PatchCallMethodProper.UsesHornet(__instance)
            ? HeroController.UnsafeInstance
            : ownerDefaultTarget.GetComponent(__instance.behaviour.Value) as MonoBehaviour;

        if (__instance.component == null)
        {
            __instance.LogWarning("CallMethodProper: " + ownerDefaultTarget.name + " missing behaviour: " + __instance.behaviour.Value);
            return;
        }

        if (__instance.cachedMethodInfo == null || !__instance.cachedMethodInfo.Name.Equals(__instance.methodName.Value))
        {
            __instance.errorString = string.Empty;
            if (!__instance.DoCache(__instance.component.GetType()))
            {
                Debug.LogError(__instance.errorString, __instance.Owner);
                __instance.Finish();
                return;
            }
        }

        object value = null;
        if (__instance.cachedParameterInfo.Length == 0)
        {
            try
            {
                value = __instance.cachedMethodInfo.Invoke(__instance.component, null);
            }
            catch (TargetException)//Catch Another Exception
            {
                value = __instance.cachedMethodInfo.Invoke(__instance.component.GetAnotherComponent(), null);
            }
            catch (Exception e)
            {
                Debug.LogError("CallMethodProper error on " + __instance.Fsm.OwnerName + " -> " + e, __instance.Owner);
            }
        }
        else
        {
            for (int i = 0; i < __instance.parameters.Length; i++)
            {
                FsmVar fsmVar = __instance.parameters[i];
                fsmVar.UpdateValue();
                __instance.parametersArray[i] = fsmVar.GetValue();
            }

            try
            {
                value = __instance.cachedMethodInfo.Invoke(__instance.component, __instance.parametersArray);
            }
            catch (TargetParameterCountException)
            {
                ParameterInfo[] array = __instance.cachedMethodInfo.GetParameters();
                Debug.LogErrorFormat(__instance.Owner, "Count did not match. Required: {0}, Was: {1}, Method: {2}", array.Length, __instance.parametersArray.Length, __instance.cachedMethodInfo.Name);
            }
            catch (TargetException)
            {
                value = __instance.cachedMethodInfo.Invoke(__instance.component.GetAnotherComponent(), __instance.parametersArray);
            }
            catch (Exception ex2)
            {
                Debug.LogError("CallMethodProper error on " + __instance.Fsm.OwnerName + " -> " + ex2, __instance.Owner);
            }
        }

        if (__instance.storeResult.Type != VariableType.Unknown)
        {
            __instance.storeResult.SetValue(value);
        }
    }



}
