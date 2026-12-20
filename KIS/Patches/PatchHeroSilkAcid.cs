using KIS;

[HarmonyPatch(typeof(HeroSilkAcid), "Update", MethodType.Normal)]
public class Patch_HeroSilkAcid_Update : GeneralPatch
{
    public static void Prefix(ref bool __state)
    {
        __state = false;
        if (!KnightInSilksong.IsKnight) return;
        var pd = PlayerData.instance;
        var knight = Knight.HeroController.SilentInstance;
        if (pd != null && pd.silk <= 0 && KnightAcidMaggotController.HasSoul(knight))
        {
            pd.silk = 1;
            __state = true;
        }
    }

    public static void Postfix(bool __state)
    {
        if (__state && PlayerData.instance != null)
        {
            PlayerData.instance.silk = 0;
        }
    }
}
