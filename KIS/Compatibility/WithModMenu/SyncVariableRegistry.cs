using GlobalEnums;
using TeamCherry.Localization;
using static KIS.SyncManager;

namespace KIS.Compatibility;

public class SyncVariableInfo
{
    public LocalisedString name;
    public Type type;
    public List<object> display_values;
    public List<object> store_values;
    public string id;

    public object Store2Display(object value)
    {
        if (value == null || display_values == null || store_values == null)
        {
            return value;
        }
        int index = store_values.FindIndex(e => Equals(e, value));
        if (index < 0 || index >= display_values.Count)
        {
            $"{name}: index error for value {value}".LogWarning();
            return value;
        }
        return display_values[index];
    }
}

public static class SyncVariableRegistry
{
    private static PlayerData hd => PlayerData.instance;
    private static Knight.PlayerData kd => Knight.PlayerData.instance;

    public static SyncVariableInfo CreateInfo<T>(
        string id,
        LocalisedString? name = null,
        List<object> displayValues = null,
        List<object> storeValues = null)
    {
        Type type = typeof(T);
        displayValues ??= type == typeof(bool) ? [MoreLanguge.Yes, MoreLanguge.No] : null;
        storeValues ??= type == typeof(bool) ? [true, false] : null;
        return new SyncVariableInfo
        {
            name = name ?? new LocalisedString("", id),
            type = type,
            display_values = displayValues,
            store_values = storeValues,
            id = id
        };
    }

    public static SyncVariableInfo ToolHornetInfo(Tool tool, LocalisedString? name = null)
    {
        return CreateInfo<bool>(FromTool.prefix + tool.GetToolName(), name ?? tool.Localize());
    }

    public static SyncVariableInfo CharmKnightInfo(Charm charm, LocalisedString? name = null)
    {
        return CreateInfo<bool>(charm.GetCharmName(), name ?? charm.Localize());
    }

    public static readonly List<SyncVariableInfo> AcceptableHornetVariables = new List<SyncVariableInfo>
    {
        CreateInfo<bool>(nameof(hd.hasDash), new("UI", "INV_NAME_SKILL_SPRINT")),
        CreateInfo<bool>(nameof(hd.hasWalljump), new("UI", "INV_NAME_WALLJUMP")),
        CreateInfo<bool>(nameof(hd.hasDoubleJump), new("UI", "INV_NAME_DRESS_DJ")),
        CreateInfo<bool>(nameof(hd.hasHarpoonDash), new("UI", "INV_NAME_SKILL_HARPOON")),
        CreateInfo<bool>(nameof(hd.hasNeedleThrow), new("UI", "INV_NAME_SKILL_THROW")),
        CreateInfo<bool>(nameof(hd.hasSilkCharge), new("UI", "INV_NAME_SKILL_SILKDASH")),
        CreateInfo<bool>(nameof(hd.hasParry), new("UI", "INV_NAME_SKILL_PARRY")),
        CreateInfo<bool>(nameof(hd.hasSilkBossNeedle), new("UI", "INV_NAME_SKILL_SILKBOSS_NEEDLE")),
        CreateInfo<bool>(nameof(hd.hasThreadSphere), new("UI", "INV_NAME_SKILL_SPHERE")),
        CreateInfo<bool>(nameof(hd.hasSilkBomb), new("UI", "INV_NAME_SKILL_SILKBOMB")),
        CreateInfo<int>(FromSilkMax.CheckKey, LangKey.MM_SILK_MAX.Localize(),
            displayValues: ["0~2", "3~5", "6~8", "9+"], storeValues: [0, 33, 66, 99]),
        CreateInfo<int>(nameof(hd.maxHealthBase), LangKey.MM_MAX_HEALTH_BASE.Localize(),
            displayValues: [5, 6, 7, 8, 9, 10], storeValues: [5, 6, 7, 8, 9, 10]),
        CreateInfo<int>(nameof(hd.nailUpgrades), LangKey.MM_NAIL_UPGRADES.Localize(),
            displayValues: [0, 1, 2, 3, 4], storeValues: [0, 1, 2, 3, 4]),
        CreateInfo<bool>(nameof(hd.hasNeedolin), new("UI", "INV_NAME_SKILL_NEEDOLIN")),
        CreateInfo<bool>(nameof(hd.UnlockedFastTravelTeleport), new("UI", "INV_NAME_SKILL_BELLBEAST_MELODY")),
        CreateInfo<bool>(nameof(hd.hasNeedolinMemoryPowerup), new("UI", "INV_NAME_SKILL_MEMORY_MELODY")),
        CreateInfo<int>(nameof(hd.permadeathMode), new("MainMenu", "MODE_STEEL"),
            displayValues: [MoreLanguge.On, MoreLanguge.Off],
            storeValues: [PermadeathModes.On, PermadeathModes.Off]),
        CreateInfo<bool>(nameof(hd.bossRushMode), LangKey.MM_BOSSRUSH_MODE.Localize()),
        CreateInfo<bool>(nameof(hd.HasBoundCrestUpgrader), new("UI", "INV_NAME_SKILL_EVAHEAL")),
        CreateInfo<bool>(nameof(hd.hasChargeSlash), new("UI", "INV_NAME_SKILL_CHARGESLASH")),
        CreateInfo<int>(FromUnlockedSlots.CheckKey, LangKey.MM_UNLOCK_SLOTS.Localize())
    }
    .Concat(Enum.GetValues(typeof(Tool)).Cast<Tool>()
        .Where(tool => (int)tool > (int)Tool.Silk_Boss_Needle)
        .Select(tool => ToolHornetInfo(tool)))
    .ToList();

    public static readonly List<SyncVariableInfo> AcceptableKnightVariables =
    [
        CreateInfo<bool>(nameof(kd.hasDash), LangKey.DASH_NAME.Localize()),
        CreateInfo<bool>(nameof(kd.hasShadowDash), LangKey.SHADOWDASH_NAME.Localize()),
        CreateInfo<bool>(nameof(kd.hasWalljump), LangKey.DEBUG_WALL_JUMP_NAME.Localize()),
        CreateInfo<bool>(nameof(kd.hasDoubleJump), LangKey.DEBUG_DOUBLE_JUMP_NAME.Localize()),
        CreateInfo<bool>(nameof(kd.hasSuperDash), LangKey.DEBUG_SUPER_DASH_NAME.Localize()),

        CreateInfo<int>(nameof(kd.fireballLevel), LangKey.DEBUG_FIREBALL_NAME.Localize(),
            displayValues: [0, 1, 2], storeValues: [0, 1, 2]),
        CreateInfo<int>(nameof(kd.quakeLevel), LangKey.DEBUG_QUAKE_NAME.Localize(),
            displayValues: [0, 1, 2], storeValues: [0, 1, 2]),
        CreateInfo<int>(nameof(kd.screamLevel), LangKey.DEBUG_SCREAM_NAME.Localize(),
            displayValues: [0, 1, 2], storeValues: [0, 1, 2]),

        CreateInfo<int>(nameof(kd.MPReserveMax), LangKey.SOUL_ORB.Localize(),
            displayValues: [0, 1, 2, 3], storeValues: [0, 33, 66, 99]),
        CreateInfo<int>(nameof(kd.maxHealthBase), LangKey.MM_MAX_HEALTH_BASE.Localize(),
            displayValues: [5, 6, 7, 8, 9], storeValues: [5, 6, 7, 8, 9]),
        CreateInfo<int>(nameof(kd.nailSmithUpgrades), LangKey.MM_KNIGHT_NAIL_UPGRADES.Localize(),
            displayValues: [0, 1, 2, 3, 4], storeValues: [0, 1, 2, 3, 4]),

        CreateInfo<bool>(nameof(kd.hasDreamNail), LangKey.DEBUG_DREAM_NAIL_NAME.Localize()),
        CreateInfo<bool>(nameof(kd.hasDreamGate), LangKey.DEBUG_DREAM_GATE_NAME.Localize()),
        CreateInfo<bool>(nameof(kd.dreamNailUpgraded), LangKey.DEBUG_AWOKEN_DREAM_NAIL_NAME.Localize()),
        CreateInfo<int>(nameof(kd.permadeathMode), new("MainMenu", "MODE_STEEL"),
            displayValues: [MoreLanguge.On, MoreLanguge.Off], storeValues: [1, 0]),
        CreateInfo<bool>(nameof(kd.bossRushMode), LangKey.MM_BOSSRUSH_MODE.Localize()),
        CreateInfo<bool>(nameof(kd.salubraBlessing), LangKey.SALUBRA_NAME.Localize()),
        CreateInfo<bool>(nameof(kd.hasCyclone), LangKey.DEBUG_CYCLONE_NAME.Localize()),
        CreateInfo<bool>(nameof(kd.hasDashSlash), LangKey.DEBUG_GREAT_SLASH_NAME.Localize()),
        CreateInfo<bool>(nameof(kd.hasUpwardSlash), LangKey.DEBUG_DASH_SLASH_NAME.Localize()),

        CreateInfo<bool>(nameof(kd.hasMap), LangKey.MAP_NAME.Localize()),
        CreateInfo<int>(nameof(kd.charmSlots), LangKey.CHARMSLOT_NAME.Localize(),
            displayValues: [3, 4, 5, 6, 7, 8, 9, 10, 11], storeValues: [3, 4, 5, 6, 7, 8, 9, 10, 11]),

        .. Enum.GetValues(typeof(Charm)).Cast<Charm>().Select(charm => CharmKnightInfo(charm)),
        CreateInfo<int>(nameof(kd.royalCharmState), LangKey.MM_ROYAL_CHARM_STATE.Localize(),
            displayValues: [
                LangKey.WHITE_FRAGMENT.Localize() + "-1",
                LangKey.WHITE_FRAGMENT.Localize() + "-2",
                LangKey.KING_SOUL.Localize(),
                LangKey.VOID_HEART.Localize()
            ],
            storeValues: [1, 2, 3, 4]),
        CreateInfo<int>(nameof(kd.grimmChildLevel), LangKey.MM_GRIMM_CHARM_STATE.Localize(),
            displayValues: [
                LangKey.GRIMM_CHILD.Localize() + "-1",
                LangKey.GRIMM_CHILD.Localize() + "-2",
                LangKey.GRIMM_CHILD.Localize() + "-3",
                LangKey.GRIMM_CHILD.Localize() + "-4",
                LangKey.CAREFREE_MELODY.Localize()
            ],
            storeValues: [1, 2, 3, 4, 5])
    ];
}
