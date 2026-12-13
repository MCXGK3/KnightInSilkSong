using GlobalEnums;
using GlobalSettings;
using Silksong.ModMenu;
using Silksong.ModMenu.Elements;
using Silksong.ModMenu.Internal;
using TeamCherry.Localization;
using UnityEngine.UI;
using static KIS.SyncManager;

namespace KIS.Compatibility;

public class EntryLine
{
    static PlayerData hd => PlayerData.instance;
    static Knight.PlayerData kd => Knight.PlayerData.instance;
    public class HornetVariableInfo
    {
        public LocalisedString name;
        public Type type;
        public Func<object, int?, object> saver;
        public Func<object, int?, object> loader;
        public List<object> display_values;
        //只在saver和loader都为false时使用
        public List<object> store_values;
        public string id;

        public object Display2Store(object o, int? index)
        {
            if (saver == null && store_values == null)
            {
                throw new Exception($"You must set either saver or store_values");
            }
            index ??= display_values?.IndexOf(o);
            if (saver != null)
            {
                return saver(o, index);
            }
            else
            {
                return store_values[index.Value];
            }
        }
        public object Store2Display(object o, int? index)
        {
            if (loader == null && display_values == null)
            {
                throw new Exception($"You must set either loader or display_values");
            }
            index ??= store_values?.IndexOf(o);
            if (loader != null)
            {
                return loader(o, index);
            }
            else
            {
                if (index == null)
                {
                    $"{name}:index error".LogWarning();
                    return null;
                }
                try
                {
                    return display_values[index.Value];
                }
                catch
                {
                    $"{name} {index.Value}".LogWarning();
                    return null;
                }

            }
        }

    }
    public class KnightVariableInfo
    {
        public LocalisedString name;
        public Type type;
        public Func<object, int?, object> saver;
        public Func<object, int?, object> loader;
        public List<object> display_values;
        public List<object> store_values;
        public string id;
        public object Display2Store(object o, int? index)
        {
            if (saver == null && store_values == null)
            {
                throw new Exception($"You must set either saver or store_values");
            }
            index ??= display_values?.IndexOf(o);
            if (saver != null)
            {
                return saver(o, index);
            }
            else
            {
                return store_values[index.Value];
            }
        }
        public object Store2Display(object o, int? index)
        {
            if (loader == null && display_values == null)
            {
                throw new Exception($"You must set either loader or display_values");
            }
            index ??= store_values?.FindIndex((e) => e.Equals(o));
            if (loader != null)
            {
                return loader(o, index);
            }
            else
            {
                if (index == null)
                {
                    $"{name.ToString()}:index error".LogWarning();
                    return null;
                }
                try
                {
                    return display_values[index.Value];
                }
                catch
                {
                    $"{name} {index.Value} {o} ".LogWarning();
                    $"{o.GetType()} {store_values[0].GetType()}".LogWarning();
                    foreach (var value in store_values)
                    {
                        $"{value} \n".LogWarning();
                    }
                    return null;
                }

            }
        }
    }
    public static HornetVariableInfo GeneralHornetInfo<T>(string id, LocalisedString? name = null, List<object> display_values = null, List<object> store_values = null, Func<object, int?, object> saver = null, Func<object, int?, object> loader = null)
    {
        Type type = typeof(T);
        display_values ??= type == typeof(bool) ? [MoreLanguge.Yes, MoreLanguge.No] : null;
        store_values ??= type == typeof(bool) ? [true, false] : null;
        return new HornetVariableInfo()
        {
            name = name ?? new LocalisedString("", id),
            type = type,
            saver = saver,
            loader = loader,
            display_values = display_values,
            store_values = store_values,
            id = id
        };
    }
    public static HornetVariableInfo ToolHornetInfo(Tool tool, LocalisedString? name = null)
    {
        return new HornetVariableInfo()
        {
            name = name ?? tool.Localize(),
            type = typeof(bool),
            saver = null,
            loader = null,
            display_values = [MoreLanguge.Yes, MoreLanguge.No],
            store_values = [true, false],
            id = FromTool.prefix + tool.GetToolName()
        };
    }
    public static List<HornetVariableInfo> AcceptableHornetVariables = new List<HornetVariableInfo>()
    {
        GeneralHornetInfo<bool>(nameof(hd.hasDash),new("UI","INV_NAME_SKILL_SPRINT")),
        GeneralHornetInfo<bool>(nameof(hd.hasWalljump),new("UI","INV_NAME_WALLJUMP")),
        GeneralHornetInfo<bool>(nameof(hd.hasDoubleJump),new("UI","INV_NAME_DRESS_DJ")),
        GeneralHornetInfo<bool>(nameof(hd.hasHarpoonDash),new("UI","INV_NAME_SKILL_HARPOON")),
        GeneralHornetInfo<bool>(nameof(hd.hasNeedleThrow),new("UI","INV_NAME_SKILL_THROW")),
        GeneralHornetInfo<bool>(nameof(hd.hasSilkCharge),new("UI","INV_NAME_SKILL_SILKDASH")),
        GeneralHornetInfo<bool>(nameof(hd.hasParry),new("UI","INV_NAME_SKILL_PARRY")),
        GeneralHornetInfo<bool>(nameof(hd.hasSilkBossNeedle),new("UI","INV_NAME_SKILL_SILKBOSS_NEEDLE")),
        GeneralHornetInfo<bool>(nameof(hd.hasThreadSphere),new("UI","INV_NAME_SKILL_SPHERE")),
        GeneralHornetInfo<bool>(nameof(hd.hasSilkBomb),new("UI","INV_NAME_SKILL_SILKBOMB")),
        GeneralHornetInfo<int>(nameof(hd.maxHealthBase),LangKey.MM_MAX_HEALTH_BASE.Localize(),display_values: [5,6,7,8,9,10],store_values:[5,6,7,8,9,10]),
        GeneralHornetInfo<int>(nameof(hd.nailUpgrades),LangKey.MM_NAIL_UPGRADES.Localize(), display_values: [0, 1, 2, 3, 4],store_values:[5,6,7,8,9,10]),
        GeneralHornetInfo<bool>(nameof(hd.hasNeedolin),new("UI","INV_NAME_SKILL_NEEDOLIN")),
        GeneralHornetInfo<bool>(nameof(hd.UnlockedFastTravelTeleport),new("UI","INV_NAME_SKILL_BELLBEAST_MELODY")),
        GeneralHornetInfo<int>(nameof(hd.permadeathMode),new("MainMenu","MODE_STEEL"),
                            display_values:[MoreLanguge.On,MoreLanguge.Off],
                            store_values:[PermadeathModes.On, PermadeathModes.Off]),
        GeneralHornetInfo<bool>(nameof(hd.bossRushMode),LangKey.MM_BOSSRUSH_MODE.Localize()),
        GeneralHornetInfo<bool>(nameof(hd.HasBoundCrestUpgrader),new("UI","INV_NAME_SKILL_EVAHEAL")),
        GeneralHornetInfo<bool>(nameof(hd.hasChargeSlash),new("UI","INV_NAME_SKILL_CHARGESLASH")),
        GeneralHornetInfo<int>(FromUnlockedSlots.CheckKey,LangKey.MM_UNLOCK_SLOTS.Localize()),

    }.Concat(Enum.GetValues(typeof(Tool)).Cast<Tool>().Where(tool => (int)tool > (int)Tool.Silk_Boss_Needle).Select(tool => ToolHornetInfo(tool))).ToList();

    public static KnightVariableInfo GeneralKnightInfo<T>(string id, LocalisedString? name = null, List<object> display_values = null, List<object> store_values = null, Func<object, int?, object> saver = null, Func<object, int?, object> loader = null)
    {
        var type = typeof(T);
        display_values ??= type == typeof(bool) ? [MoreLanguge.Yes, MoreLanguge.No] : null;
        store_values ??= type == typeof(bool) ? [true, false] : null;
        return new KnightVariableInfo()
        {
            name = name ?? new LocalisedString("", id),
            type = type,
            saver = saver,
            loader = loader,
            display_values = display_values,
            store_values = store_values,
            id = id
        };
    }
    public static KnightVariableInfo CharmKnightInfo(Charm charm, LocalisedString? name = null)
    {
        return new KnightVariableInfo()
        {
            name = name ?? charm.Localize(),
            type = typeof(bool),
            display_values = [MoreLanguge.Yes, MoreLanguge.No],
            store_values = [true, false],
            saver = null,
            loader = null,
            id = charm.GetCharmName()
        };
    }
    public static List<KnightVariableInfo> AcceptableKnightVariables =
    [
        GeneralKnightInfo<bool>(nameof(kd.hasDash),LangKey.DASH_NAME.Localize()),
        GeneralKnightInfo<bool>(nameof(kd.hasShadowDash),LangKey.SHADOWDASH_NAME.Localize()),
        GeneralKnightInfo<bool>(nameof(kd.hasWalljump),LangKey.DEBUG_WALL_JUMP_NAME.Localize()),
        GeneralKnightInfo<bool>(nameof(kd.hasDoubleJump),LangKey.DEBUG_DOUBLE_JUMP_NAME.Localize()),
        GeneralKnightInfo<bool>(nameof(kd.hasSuperDash),LangKey.DEBUG_SUPER_DASH_NAME.Localize()),

        GeneralKnightInfo<int>(nameof(kd.fireballLevel),LangKey.DEBUG_FIREBALL_NAME.Localize(),display_values:[0,1,2],store_values:[0,1,2]),
        GeneralKnightInfo<int>(nameof(kd.quakeLevel),LangKey.DEBUG_QUAKE_NAME.Localize(),display_values:[0,1,2],store_values:[0,1,2]),
        GeneralKnightInfo<int>(nameof(kd.screamLevel),LangKey.DEBUG_SCREAM_NAME.Localize(),display_values:[0,1,2],store_values:[0,1,2]),

        GeneralKnightInfo<int>(nameof(kd.MPReserveMax),LangKey.SOUL_ORB.Localize(),display_values:[0,1,2,3],store_values:[0,33,66,99]),
        GeneralKnightInfo<int>(nameof(kd.maxHealthBase),LangKey.MM_MAX_HEALTH_BASE.Localize(),display_values:[5,6,7,8,9],store_values:[5,6,7,8,9]),
        GeneralKnightInfo<int>(nameof(kd.nailSmithUpgrades),LangKey.MM_KNIGHT_NAIL_UPGRADES.Localize()),

        GeneralKnightInfo<bool>(nameof(kd.hasDreamNail),LangKey.DEBUG_DREAM_NAIL_NAME.Localize()),
        GeneralKnightInfo<bool>(nameof(kd.hasDreamGate),LangKey.DEBUG_DREAM_GATE_NAME.Localize()),
        GeneralKnightInfo<int>(nameof(kd.permadeathMode),new("MainMenu","MODE_STEEL"),display_values:[MoreLanguge.On,MoreLanguge.Off], store_values:[1,0]),
        GeneralKnightInfo<bool>(nameof(kd.bossRushMode),LangKey.MM_BOSSRUSH_MODE.Localize()),
        GeneralKnightInfo<bool>(nameof(kd.salubraBlessing),LangKey.SALUBRA_NAME.Localize()),
        GeneralKnightInfo<bool>(nameof(kd.hasCyclone),LangKey.DEBUG_CYCLONE_NAME.Localize()),
        GeneralKnightInfo<bool>(nameof(kd.hasDashSlash),LangKey.DEBUG_GREAT_SLASH_NAME.Localize()),
        GeneralKnightInfo<bool>(nameof(kd.hasUpwardSlash),LangKey.DEBUG_DASH_SLASH_NAME.Localize()),

        GeneralKnightInfo<bool>(nameof(kd.hasMap),LangKey.MAP_NAME.Localize()),
        GeneralKnightInfo<int>(nameof(kd.charmSlots),LangKey.CHARMSLOT_NAME.Localize(),display_values:[3,4,5,6,7,8,9,10,11],store_values:[3,4,5,6,7,8,9,10,11]),

        .. Enum.GetValues(typeof(Charm)).Cast<Charm>().Select(charm => CharmKnightInfo(charm)),
        GeneralKnightInfo<int>(nameof(kd.royalCharmState),LangKey.MM_ROYAL_CHARM_STATE.Localize(),
                                        display_values:[LangKey.WHITE_FRAGMENT.Localize()+"-1",
                                                        LangKey.WHITE_FRAGMENT.Localize()+"-2",
                                                        LangKey.KING_SOUL.Localize(),
                                                        LangKey.VOID_HEART.Localize()],
                                        store_values:[1,2,3,4]),
        GeneralKnightInfo<int>(nameof(kd.grimmChildLevel),LangKey.MM_GRIMM_CHARM_STATE.Localize(),
                                        display_values:[LangKey.GRIMM_CHILD.Localize()+"-1",
                                                        LangKey.GRIMM_CHILD.Localize()+"-2",
                                                        LangKey.GRIMM_CHILD.Localize()+"-3",
                                                        LangKey.GRIMM_CHILD.Localize()+"-4",
                                                        LangKey.CAREFREE_MELODY.Localize(),
                                                        ],
                                        store_values:[1,2,3,4,5])

    ];
    public static void SetStableTextSize(Text text, int size)
    {
        if (text == null) return;
        var change_scale_com = text.GetComponent<ChangeTextFontScaleOnHandHeld>();
        if (change_scale_com != null) change_scale_com.enabled = false;
        text.fontSize = size;
    }
    List<EntryLine> current_lines;
    internal FreeGroup parentgroup;
    internal GridGroup line;
    ScrollContent scroll;
    TextButton up;
    TextButton down;
    Action update_action;
    internal int index_int = 0;
    TextButton index;
    TextButton hornet;
    HornetVariableInfo current_hornet_info = null;
    TextButton hornet_value;
    object current_hornet_value = null;
    TextButton mode;
    SyncMode? current_mode = null;
    TextButton knight;
    KnightVariableInfo current_knight_info = null;
    TextButton knight_value;
    object current_knight_value = null;
    TextButton add;
    TextButton delete;
    int font_size = 30;
    bool error = false;
    private static readonly Queue<EntryLine> availableLines = new();
    private static readonly SyncMode[] syncModes = (SyncMode[])Enum.GetValues(typeof(SyncMode));
    private static TextButton[] optionButtons;

    static GridGroup OptionsBlock
    {
        get
        {
            if (field == null)
            {
                field = new(5);
                field.HorizontalSpacing = SpacingConstants.HSPACE_MEDIUM / 2;
                int count = Math.Max(AcceptableHornetVariables.Count, AcceptableKnightVariables.Count) + 1;
                optionButtons = new TextButton[count];
                for (int i = 0; i < optionButtons.Length; i++)
                {
                    TextButton button = new("option");
                    optionButtons[i] = button;
                    field.Add(button);
                }
                field.Visibility.VisibleSelf = false;
            }
            return field;
        }
    }
    internal static TextButton current_selected_button = null;
    internal static EntryLine current_editing_entry = null;
    internal enum LineButtonMode
    {
        HORNET_VARIABLE,
        MODE,
        KNIGHT_VARIABLE,
        HORNET_VALUE,
        KNIGHT_VALUE
    }

    static void SelectLineButton(TextButton button, EntryLine line, LineButtonMode mode)
    {
        if (current_selected_button == button)
        {
            UnSelectLine();
        }
        else
        {
            SelectLine(line);
            current_selected_button = button;
            if (!line.parentgroup.Contains(OptionsBlock))
            {
                line.parentgroup.Add(OptionsBlock, new Vector2(0, -SpacingConstants.VSPACE_SMALL));
            }
            int count = optionButtons.Length;
            int button_font_size = 30;
            switch (mode)
            {
                case LineButtonMode.HORNET_VARIABLE:
                    for (int i = 0; i < count; i++)
                    {
                        var text_button = optionButtons[i];
                        if (i < AcceptableHornetVariables.Count)
                        {
                            var now_info = AcceptableHornetVariables[i];
                            var now_index = i;
                            text_button.ButtonText.text = AcceptableHornetVariables[i].name.ToString();
                            SetStableTextSize(text_button.ButtonText, button_font_size);
                            text_button.Visibility.VisibleSelf = true;
                            text_button.OnSubmit = () => SelectOptionsButton(mode, now_info, now_index);
                            SetOptionSelection(text_button, current_editing_entry.current_hornet_info == AcceptableHornetVariables[i]);
                        }
                        else if (i == AcceptableHornetVariables.Count)
                        {
                            text_button.ButtonText.text = MoreLanguge.None;
                            SetStableTextSize(text_button.ButtonText, button_font_size);
                            text_button.Visibility.VisibleSelf = true;
                            text_button.OnSubmit = () => SelectOptionsButton(mode, null, AcceptableHornetVariables.Count);
                            SetOptionSelection(text_button, current_editing_entry.current_hornet_info == null);
                        }
                        else
                        {
                            text_button.Visibility.VisibleSelf = false;
                        }
                    }
                    break;
                case LineButtonMode.KNIGHT_VARIABLE:
                    for (int i = 0; i < count; i++)
                    {
                        var text_button = optionButtons[i];
                        if (i < AcceptableKnightVariables.Count)
                        {
                            var now_info = AcceptableKnightVariables[i];
                            var now_index = i;
                            text_button.ButtonText.text = AcceptableKnightVariables[i].name.ToString();
                            text_button.Visibility.VisibleSelf = true;
                            SetStableTextSize(text_button.ButtonText, button_font_size);
                            text_button.OnSubmit = () => SelectOptionsButton(mode, now_info, now_index);
                            SetOptionSelection(text_button, current_editing_entry.current_knight_info == AcceptableKnightVariables[i]);
                        }
                        else if (i == AcceptableKnightVariables.Count)
                        {
                            text_button.ButtonText.text = MoreLanguge.None;
                            SetStableTextSize(text_button.ButtonText, button_font_size);
                            text_button.Visibility.VisibleSelf = true;
                            text_button.OnSubmit = () => SelectOptionsButton(mode, null, AcceptableKnightVariables.Count);
                            SetOptionSelection(text_button, current_editing_entry.current_knight_info == null);
                        }
                        else
                        {
                            text_button.Visibility.VisibleSelf = false;
                        }
                    }
                    break;
                case LineButtonMode.MODE:
                    for (int i = 0; i < count; i++)
                    {
                        var text_button = optionButtons[i];
                        if (i < syncModes.Length)
                        {
                            var now_mode = syncModes[i];
                            var now_index = i;
                            text_button.ButtonText.text = ((LangKey)Enum.Parse(typeof(LangKey), "SYNC_MODE_" + now_mode.ToString())).Localize();
                            text_button.Visibility.VisibleSelf = true;
                            SetStableTextSize(text_button.ButtonText, button_font_size);
                            text_button.OnSubmit = () => SelectOptionsButton(mode, now_mode, now_index);
                            SetOptionSelection(text_button, current_editing_entry.current_mode == now_mode);
                        }
                        else
                        {
                            text_button.Visibility.VisibleSelf = false;
                        }
                    }
                    break;
                case LineButtonMode.HORNET_VALUE:
                    var hornetInfo = line.current_hornet_info;
                    RenderValueOptions(mode, hornetInfo?.display_values, hornetInfo?.store_values,
                        line.current_hornet_value, hornetInfo != null, "hornet");
                    break;
                case LineButtonMode.KNIGHT_VALUE:
                    var knightInfo = line.current_knight_info;
                    RenderValueOptions(mode, knightInfo?.display_values, knightInfo?.store_values,
                        line.current_knight_value, knightInfo != null, "knight");
                    break;
            }
            // Configure the pooled buttons before activating them for the new picker.
            OptionsBlock.Visibility.VisibleSelf = true;
        }
        line.ApplyRuleConstraints();

    }
    private static void RenderValueOptions(LineButtonMode mode, List<object> displayValues,
        List<object> storeValues, object selectedValue, bool hasField, string character)
    {
        for (int i = 0; i < optionButtons.Length; i++)
        {
            var button = optionButtons[i];
            if (hasField && i < displayValues.Count)
            {
                var displayValue = displayValues[i];
                var storeValue = storeValues[i];
                int optionIndex = i;
                button.ButtonText.text = displayValue.ToString();
                button.Visibility.VisibleSelf = true;
                SetStableTextSize(button.ButtonText, 30);
                button.OnSubmit = () => SelectOptionsButton(mode, storeValue, optionIndex);
                SetOptionSelection(button, selectedValue != null && Equals(storeValue, selectedValue));
            }
            else if (!hasField && i == 0)
            {
                button.ButtonText.text = MoreLanguge.None;
                button.Visibility.VisibleSelf = true;
                SetStableTextSize(button.ButtonText, 30);
                button.OnSubmit = null;
                SetOptionSelection(button, true);
            }
            else
            {
                button.Visibility.VisibleSelf = false;
            }
        }

        if (!hasField)
        {
            $"Error: current {character} variable is null".LogWarning();
        }
    }

    private static void SetOptionSelection(TextButton button, bool selected)
    {
        button.State = selected ? ElementState.TRUE : ElementState.FALSE;
        button.Interactable = !selected;
    }

    static void SelectOptionsButton(LineButtonMode mode, object value, int index)
    {
        if (OptionsBlock == null || current_selected_button == null)
        {
            return;
        }
        switch (mode)
        {
            case LineButtonMode.HORNET_VARIABLE:
                current_editing_entry.current_hornet_info = (HornetVariableInfo)value;
                current_editing_entry.current_hornet_value = null;
                // current_editing_entry.hornet.ButtonText.text = current_editing_entry.current_hornet_info.name.ToString();
                break;
            case LineButtonMode.KNIGHT_VARIABLE:
                current_editing_entry.current_knight_info = (KnightVariableInfo)value;
                current_editing_entry.current_knight_value = null;
                // current_editing_entry.knight.ButtonText.text = current_editing_entry.current_knight_info.name.ToString();
                break;
            case LineButtonMode.MODE:
                current_editing_entry.current_mode = (SyncMode)value;
                // current_editing_entry.mode.ButtonText.text = current_editing_entry.current_mode.ToString();
                break;
            case LineButtonMode.HORNET_VALUE:
                current_editing_entry.current_hornet_value = current_editing_entry.current_hornet_info.Display2Store(value, index);
                // current_editing_entry.hornet_value.ButtonText.text = value.ToString();
                break;
            case LineButtonMode.KNIGHT_VALUE:
                current_editing_entry.current_knight_value = current_editing_entry.current_knight_info.Display2Store(value, index);
                // current_editing_entry.knight_value.ButtonText.text = value.ToString();
                break;
        }
        current_editing_entry.error = false;
        current_editing_entry.ApplyRuleConstraints();
        current_editing_entry.update_action?.Invoke();
        OptionsBlock.Visibility.VisibleSelf = false;
        UnSelectLine();
        return;
    }
    static void SelectLine(EntryLine line)
    {
        if (current_editing_entry != null)
        {
            UnSelectLine();
        }
        current_editing_entry = line;
        line.index.State = ElementState.TRUE;
        line.index.Interactable = false;
        line.ApplyRuleConstraints();
    }
    internal static void UnSelectLine()
    {
        if (current_editing_entry == null) return;
        if (current_editing_entry.parentgroup.Contains(OptionsBlock))
        {
            current_editing_entry.parentgroup.Remove(OptionsBlock);
            OptionsBlock.Visibility.VisibleSelf = false;
        }
        current_editing_entry.index.State = ElementState.DEFAULT;
        current_editing_entry.index.Interactable = true;
        current_selected_button = null;
        current_editing_entry = null;
    }
    internal void SetEditingEnabled(bool enabled)
    {
        index.Interactable = enabled;
        hornet.Interactable = enabled;
        hornet_value.Interactable = enabled;
        mode.Interactable = enabled;
        knight.Interactable = enabled;
        knight_value.Interactable = enabled;
        add.Interactable = enabled;
        delete.Interactable = enabled;
        if (enabled)
        {
            ApplyRuleConstraints();
        }
    }

    public EntryLine()
    {
        line = new(8);
        line.HorizontalSpacing = SpacingConstants.HSPACE_MEDIUM * 4 / 11;
        line.VerticalSpacing = SpacingConstants.VSPACE_SMALL;
        index = new("index");
        line.Add(index);
        SetStableTextSize(index.ButtonText, font_size);
        index.OnSubmit = () => SelectLine(this);

        hornet = new("hornet");
        SetStableTextSize(hornet.ButtonText, font_size);
        line.Add(hornet);
        hornet.OnSubmit = () => SelectLineButton(hornet, this, LineButtonMode.HORNET_VARIABLE);
        // hornet.MenuButton.image.color = new Color(0.5f, 0.8f, 1f);

        hornet_value = new("value");
        SetStableTextSize(hornet_value.ButtonText, font_size);
        line.Add(hornet_value);
        hornet_value.OnSubmit = () => SelectLineButton(hornet_value, this, LineButtonMode.HORNET_VALUE);
        // hornet_value.MenuButton.image.color = new Color(0.5f, 0.8f, 1f);

        mode = new("mode");
        SetStableTextSize(mode.ButtonText, font_size);
        line.Add(mode);
        mode.OnSubmit = () => SelectLineButton(mode, this, LineButtonMode.MODE);
        // mode.MenuButton.image.color = new Color(0.5f, 0.8f, 1f);

        knight = new("knight");
        SetStableTextSize(knight.ButtonText, font_size);
        line.Add(knight);
        knight.OnSubmit = () => SelectLineButton(knight, this, LineButtonMode.KNIGHT_VARIABLE);
        // knight.MenuButton.image.color = new Color(0.5f, 0.8f, 1f);

        knight_value = new("value");
        SetStableTextSize(knight_value.ButtonText, font_size);
        line.Add(knight_value);
        knight_value.OnSubmit = () => SelectLineButton(knight_value, this, LineButtonMode.KNIGHT_VALUE);
        // knight_value.MenuButton.image.color = new Color(0.5f, 0.8f, 1f);


        add = new(LangKey.MM_ADD.Localize());
        SetStableTextSize(add.ButtonText, font_size);
        add.SetMainColor(Color.green);
        add.ApplyDefaultColors = false;
        add.OnSubmit = () => Spawn(scroll, scroll.entities.IndexOf(parentgroup) + 1, current_lines, up, down, update_action);
        delete = new(LangKey.MM_DELETE.Localize());
        delete.ApplyDefaultColors = false;
        SetStableTextSize(delete.ButtonText, font_size);
        delete.SetMainColor(Color.red);
        delete.OnSubmit = () => Recycle();
        line.Add(add);
        line.Add(delete);
        line.Visibility.VisibleSelf = false;
        parentgroup = new();
        parentgroup.Add(line, Vector2.zero);
        availableLines.Enqueue(this);
    }
    internal bool Validate()
    {
        bool missingHornetField = current_hornet_info == null;
        bool missingHornetValue = current_hornet_value == null;
        bool missingKnightField = current_knight_info == null;
        bool missingKnightValue = current_knight_value == null;
        bool invalidHornetField = false;
        bool invalidHornetValue = false;
        bool invalidMode = false;
        bool invalidKnightField = false;
        bool invalidKnightValue = false;

        switch (current_mode)
        {
            case SyncMode.EQUAL:
                invalidHornetField = invalidKnightField = missingHornetField || missingKnightField ||
                    current_hornet_info.type != current_knight_info.type;
                break;
            case SyncMode.CONTRIBUTE:
                invalidHornetField = missingHornetField;
                invalidHornetValue = missingHornetValue;
                invalidKnightField = missingKnightField;
                break;
            case SyncMode.SET:
                invalidKnightField = missingKnightField;
                invalidKnightValue = missingKnightValue;
                if (!invalidKnightField && !invalidKnightValue)
                {
                    invalidHornetField = invalidHornetValue = missingHornetField != missingHornetValue;
                }
                break;
            default:
                invalidMode = true;
                break;
        }

        SetValidationColor(hornet, invalidHornetField);
        SetValidationColor(hornet_value, invalidHornetValue);
        SetValidationColor(mode, invalidMode);
        SetValidationColor(knight, invalidKnightField);
        SetValidationColor(knight_value, invalidKnightValue);
        error = invalidHornetField || invalidHornetValue || invalidMode || invalidKnightField || invalidKnightValue;
        return !error;
    }

    private static void SetValidationColor(TextButton button, bool invalid)
    {
        if (invalid)
        {
            button.SetMainColor(Color.red);
        }
        else
        {
            button.MaybeApplyDefaultColors();
        }
    }

    public static EntryLine Spawn(ScrollContent scroll, List<EntryLine> lines, TextButton up, TextButton down, Action updateAction)
    {
        return EntryLine.Spawn(scroll, scroll.AllEntities().Count(), lines, up, down, updateAction);
    }
    public static EntryLine Spawn(ScrollContent scroll, int index, List<EntryLine> lines, TextButton up, TextButton down, Action updateAction)
    {
        if (index < 0 || index > scroll.AllEntities().Count())
        {
            $"Spawn EntryLine at {index} Error".LogWarning();
            return null;
        }
        if (availableLines.Count == 0)
        {
            new EntryLine();
        }
        var entry_line = availableLines.Dequeue();
        entry_line.line.Visibility.VisibleSelf = true;
        entry_line.up = up;
        entry_line.down = down;
        entry_line.update_action = updateAction;
        entry_line.scroll = scroll;
        entry_line.current_lines = lines;
        scroll.Insert(index, entry_line.parentgroup, (_) => entry_line.GetHeight(), (_) => SpacingConstants.VSPACE_SMALL / 2);
        lines.Insert(index, entry_line);
        UpdateFrom(lines, index);
        entry_line.current_hornet_info = null;
        entry_line.current_hornet_value = null;
        entry_line.current_mode = null;
        entry_line.current_knight_info = null;
        entry_line.current_knight_value = null;
        entry_line.ApplyRuleConstraints();
        return entry_line;
    }
    public void Recycle()
    {
        this.line.Visibility.VisibleSelf = false;
        UnSelectLine();
        scroll.Remove(this.parentgroup);
        current_lines.Remove(this);
        availableLines.Enqueue(this);
        UpdateFrom(current_lines, index_int - 1);
    }
    internal void Init(SyncBaseInfo baseInfo)
    {
        current_hornet_info = AcceptableHornetVariables.Find((info) => info.id == baseInfo.hdPath);
        current_knight_info = AcceptableKnightVariables.Find((info) => info.id == baseInfo.kdPath);
        current_mode = Enum.TryParse(typeof(SyncMode), baseInfo.operation, out object mode) ? (SyncMode)mode : null;
        current_hornet_value = current_hornet_info == null ? null : baseInfo.hdValue;
        current_knight_value = current_knight_info == null ? null : baseInfo.kdValue;
        ApplyRuleConstraints();
    }
    internal SyncBaseInfo SaveToBaseInfo()
    {
        if (!Validate())
        {
            $"Validate ERROR, Please Check".LogWarning();
            return null;
        }
        string hd_path = current_hornet_info == null ? null : current_hornet_info.id;
        string kd_path = current_knight_info == null ? null : current_knight_info.id;
        object hd_value = current_hornet_info == null ? null : current_hornet_value;
        object kd_value = current_knight_info == null ? null : current_knight_value;
        return new(hd_path, hd_value, kd_path, kd_value, current_mode.Value);
    }
    internal static void UpdateFrom(List<EntryLine> lines, int index)
    {
        for (int i = Math.Max(0, index); i < lines.Count; i++)
        {
            lines[i].UpdateIndex(i + 1);
        }
    }
    internal void UpdateIndex(int index)
    {
        this.index.ButtonText.text = index.ToString();
        this.index_int = index;
    }
    internal float GetHeight()
    {
        if (!(current_editing_entry == this && OptionsBlock.Visibility.VisibleSelf))
        {
            return SpacingConstants.VSPACE_SMALL;
        }
        int visibleOptions = 0;
        foreach (var button in optionButtons)
        {
            if (button.Visibility.VisibleSelf)
            {
                visibleOptions++;
            }
        }
        return SpacingConstants.VSPACE_SMALL +
            Mathf.CeilToInt((float)visibleOptions / OptionsBlock.Columns) * OptionsBlock.VerticalSpacing;
    }
    internal void DisableAndClearField(LineButtonMode mode)
    {
        switch (mode)
        {
            case LineButtonMode.HORNET_VARIABLE:
                hornet.Interactable = false;
                current_hornet_info = null;
                hornet.State = ElementState.FALSE;
                break;
            case LineButtonMode.HORNET_VALUE:
                hornet_value.Interactable = false;
                current_hornet_value = null;
                hornet_value.State = ElementState.FALSE;
                break;
            case LineButtonMode.MODE:
                this.mode.Interactable = false;
                current_mode = null;
                this.mode.State = ElementState.FALSE;
                break;
            case LineButtonMode.KNIGHT_VARIABLE:
                knight.Interactable = false;
                current_knight_info = null;
                knight.State = ElementState.FALSE;
                break;
            case LineButtonMode.KNIGHT_VALUE:
                knight_value.Interactable = false;
                current_knight_value = null;
                knight_value.State = ElementState.FALSE;
                break;
            default:
                break;
        }
    }
    internal void UpdateButtonText()
    {
        if (current_hornet_info == null)
        {
            hornet.ButtonText.text = "hornet";
            hornet.State = ElementState.DEFAULT;
        }
        else
        {
            hornet.ButtonText.text = current_hornet_info.name;
            hornet.State = ElementState.TRUE;
        }
        if (current_hornet_value == null)
        {
            hornet_value.ButtonText.text = "value";
            hornet_value.State = ElementState.DEFAULT;
        }
        else
        {
            hornet_value.ButtonText.text = current_hornet_info.Store2Display(current_hornet_value, null).ToString();
            hornet_value.State = ElementState.TRUE;
        }

        if (current_mode == null)
        {
            mode.ButtonText.text = "mode";
            mode.State = ElementState.DEFAULT;
        }
        else
        {
            mode.ButtonText.text = ((LangKey)Enum.Parse(typeof(LangKey), "SYNC_MODE_" + current_mode.ToString())).Localize();
            mode.State = ElementState.TRUE;
        }

        if (current_knight_info == null)
        {
            knight.ButtonText.text = "knight";
            knight.State = ElementState.DEFAULT;
        }
        else
        {
            knight.ButtonText.text = current_knight_info.name;
            knight.State = ElementState.TRUE;
        }
        if (current_knight_value == null)
        {
            knight_value.ButtonText.text = "value";
            knight_value.State = ElementState.DEFAULT;
        }
        else
        {
            knight_value.ButtonText.text = current_knight_info.Store2Display(current_knight_value, null).ToString();
            knight_value.State = ElementState.TRUE;
        }
        if (!error)
        {
            hornet.MaybeApplyDefaultColors();
            hornet_value.MaybeApplyDefaultColors();
            mode.MaybeApplyDefaultColors();
            knight.MaybeApplyDefaultColors();
            knight_value.MaybeApplyDefaultColors();
        }


    }
    internal void EnableButton(LineButtonMode mode)
    {
        switch (mode)
        {
            case LineButtonMode.HORNET_VARIABLE:
                hornet.Interactable = true;
                hornet.State = ElementState.DEFAULT;
                break;
            case LineButtonMode.HORNET_VALUE:
                hornet_value.Interactable = true;
                hornet_value.State = ElementState.DEFAULT;
                break;
            case LineButtonMode.MODE:
                this.mode.Interactable = true;
                this.mode.State = ElementState.DEFAULT;
                break;
            case LineButtonMode.KNIGHT_VARIABLE:
                knight.Interactable = true;
                knight.State = ElementState.DEFAULT;
                break;
            case LineButtonMode.KNIGHT_VALUE:
                knight_value.Interactable = true;
                knight_value.State = ElementState.DEFAULT;
                break;
            default:
                break;
        }
    }
    internal void ApplyRuleConstraints()
    {
        EnableButton(LineButtonMode.MODE);
        switch (current_mode)
        {
            case SyncMode.CONTRIBUTE:
                EnableButton(LineButtonMode.HORNET_VARIABLE);
                EnableButton(LineButtonMode.HORNET_VALUE);
                EnableButton(LineButtonMode.KNIGHT_VARIABLE);
                DisableAndClearField(LineButtonMode.KNIGHT_VALUE);
                break;
            case SyncMode.EQUAL:
                EnableButton(LineButtonMode.HORNET_VARIABLE);
                DisableAndClearField(LineButtonMode.HORNET_VALUE);
                EnableButton(LineButtonMode.KNIGHT_VARIABLE);
                DisableAndClearField(LineButtonMode.KNIGHT_VALUE);
                break;
            case SyncMode.SET:
            case null:
            default:
                EnableButton(LineButtonMode.HORNET_VARIABLE);
                EnableButton(LineButtonMode.HORNET_VALUE);
                EnableButton(LineButtonMode.KNIGHT_VARIABLE);
                EnableButton(LineButtonMode.KNIGHT_VALUE);
                break;
        }
        if (current_hornet_info == null)
        {
            DisableAndClearField(LineButtonMode.HORNET_VALUE);
        }
        if (current_knight_info == null)
        {
            DisableAndClearField(LineButtonMode.KNIGHT_VALUE);
        }
        this.up.Interactable = false;
        this.down.Interactable = false;
        if (current_editing_entry != null && current_editing_entry == this)
        {
            if (current_editing_entry.index_int > 1)
            {
                current_editing_entry.up.Interactable = true;
            }
            if (current_editing_entry.index_int < current_editing_entry.current_lines.Count)
            {
                current_editing_entry.down.Interactable = true;
            }
        }
        UpdateButtonText();
    }
}
