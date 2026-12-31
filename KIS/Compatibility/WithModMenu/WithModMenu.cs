using BepInEx.Configuration;
using Silksong.ModMenu;
using Silksong.ModMenu.Elements;
using Silksong.ModMenu.Internal;
using Silksong.ModMenu.Models;
using Silksong.ModMenu.Plugin;
using Silksong.ModMenu.Screens;
using TeamCherry.Localization;
using KP = KIS.KnightInSilksong;

namespace KIS.Compatibility;

internal class ModMenuIgnoreAttribute : System.Attribute { }

enum SlotConfigState
{
    OK,
    FAIL,
    MODDED
}
[RequiresMod(ModMenuPlugin.Id)]
public class WithModMenu : ICompatibility
{
    public string ModId => ModMenuPlugin.Id;

    public string ModName => "ModMenu";

    static MenuElement GenerateLocalizedBoolElement(ConfigEntryBase entry, LocalisedString? name = null, LocalisedString? desc = null, LocalisedString? false_string = null, LocalisedString? true_string = null)
    {
        if (entry is not ConfigEntry<bool> bool_entry)
        {
            return null;
        }
        List<(bool, string)> options = [
            (false,false_string??MoreLanguge.Off),
            (true,true_string??MoreLanguge.On)
        ];
        ChoiceElement<bool> choiceElement = new ChoiceElement<bool>(name ?? bool_entry.LabelName(), ChoiceModels.ForNamedValues(options), desc ?? bool_entry.DescriptionLine());
        choiceElement.SynchronizeWith(bool_entry);
        return choiceElement;
    }
    static MenuElement GenerateLocalizedFloatElement(ConfigEntryBase entry, bool use_slider, LocalisedString? name = null, float? min = null, float? max = null, int? tick = null)
    {
        if (entry is not ConfigEntry<float> float_entry)
        {
            return null;
        }
        if (use_slider && (min != null && max != null))
        {
            var model = SliderModels.ForFloats(min.Value, max.Value, tick ?? 10);
            SliderElement<float> slider = new(name ?? entry.LabelName(), model);
            slider.SynchronizeWith<float>(float_entry);
            return slider;
        }
        ParserTextModel<float> textmodel = ((entry.Description.AcceptableValues is AcceptableValueRange<float> acceptableValueRange) ? TextModels.ForFloats(acceptableValueRange.MinValue, acceptableValueRange.MaxValue) : TextModels.ForFloats());
        TextInput<float> textInput = new TextInput<float>(entry.LabelName(), textmodel, entry.DescriptionLine());
        textInput.SynchronizeWith(float_entry);
        return textInput;
    }
    static MenuElement GenerateLocalizedKeyCodeElement(ConfigEntryBase entry, LocalisedString? name = null)
    {
        if (entry is not ConfigEntry<KeyCode> keycode_entry)
        {
            return null;
        }
        var e = new KeyBindElement(name ?? entry.LabelName());
        e.SynchronizeWith(keycode_entry);
        return e;
    }

    public void Init()
    {
        Registry.AddModMenu("KnightInSilksong", GenerateMenu);
        KP.Instance.self_hormony.PatchAll(typeof(WithModMenu));
    }
    [HarmonyPrefix]
    [HarmonyPatch(typeof(MenuElement), nameof(MenuElement.ClearGameObjectParent), MethodType.Normal)]
    public static bool MenuElement_ClearGameObjectParent_Prefix(MenuElement __instance)
    {
        __instance.Container.transform.SetParent(null, false);
        return false;
    }
    public void Update() { }

    private SelectableElement GenerateMenu()
    {
        ScrollingMenuScreen mainScreen = new("KnightInSilksong");
        mainScreen.Add(GenerateLocalizedBoolElement(KP.allowLog, LangKey.MM_ALLOW_LOG.Localize()));
        mainScreen.Add(GenerateLocalizedKeyCodeElement(KP.toggleButton, LangKey.MM_TOGGLE_BUTTON.Localize()));
        mainScreen.Add(GenerateLocalizedBoolElement(KP.apply_damage_scaling, LangKey.MM_APPLY_DAMAGE_SCALING.Localize()));
        mainScreen.Add(GenerateLocalizedBoolElement(KP.default_sync, LangKey.MM_DEFAULT_SYNC.Localize()));
        mainScreen.Add(GenerateLocalizedFloatElement(KP.knight_scaleX, true, LangKey.MM_KNIGHT_SCALE_X.Localize(), 1, 3, 11));
        mainScreen.Add(GenerateLocalizedFloatElement(KP.knight_scaleY, true, LangKey.MM_KNIGHT_SCALE_Y.Localize(), 1, 3, 11));

        mainScreen.Add(GenerateLocalizedBoolElement(KnightGameplayOptions.SingleWallJump, LangKey.MM_SINGLE_WALL_JUMP.Localize()));
        mainScreen.Add(GenerateLocalizedBoolElement(KnightGameplayOptions.PogoRings, LangKey.MM_POGO_RINGS.Localize()));
        mainScreen.Add(GenerateLocalizedBoolElement(KnightGameplayOptions.UpwardSuperDash, LangKey.MM_UPWARD_SUPER_DASH.Localize()));
        mainScreen.Add(GenerateLocalizedBoolElement(KnightGameplayOptions.AssistPlatforms, LangKey.MM_ASSIST_PLATFORMS.Localize()));

        PaginatedMenuScreen slotScreen = new("KIS-Save");
        for (int slot = 1; slot <= 4; slot++)
        {
            AddSlotPage(slotScreen, slot);
        }

        TextButton slotButton = new(LangKey.MM_SAVE_OPTIONS.Localize())
        {
            OnSubmit = () =>
            {
                MenuScreenNavigation.Show(slotScreen);
            }
        };
        mainScreen.Add(slotButton);

        TextButton menuButton = new("KnightInSilksong");
        menuButton.OnSubmit += () => MenuScreenNavigation.Show(mainScreen);
        return menuButton;
    }

    private static void AddSlotPage(PaginatedMenuScreen slotScreen, int slot)
    {
        var slotData = new SlotData(slot);
        float rulesHeight = 600f;
        float rulesWidth = 2200f;
        FreeGroup group = new();
        VariableVerticalGroup pageLayout = new();
        ScrollingPane pagePane = pageLayout.CreateScrollingPane(906f, 2400f);
        VariableVerticalGroup rulesGroup = new();
        ScrollingPane rulesPane = rulesGroup.CreateScrollingPane(
            rulesHeight,
            rulesWidth,
            new Color(0.1f, 0.1f, 0.1f, 0.5f),
            cullOffscreen: true,
            cullBuffer: SpacingConstants.VSPACE_SMALL * 2,
            keepActivePredicate: entity => EntryLine.current_editing_entry?.parentgroup == entity);
        group.Add(pagePane, Vector2.zero);
        pageLayout.Add(GenerateLocalizedBoolElement(slotData.sync, LangKey.MM_SYNC.Localize()), (_) => SpacingConstants.VSPACE_MEDIUM);
        GridGroup editButtons = new(5);
        editButtons.HorizontalSpacing = SpacingConstants.HSPACE_MEDIUM * 2 / 5;
        TextButton reload = new(LangKey.MM_RELOAD.Localize());
        EntryLine.SetStableTextSize(reload.ButtonText, 30);
        TextButton restoreDefaults = new(LangKey.MM_DEFAULT.Localize());
        EntryLine.SetStableTextSize(restoreDefaults.ButtonText, 30);
        TextButton edit = new(LangKey.MM_EDIT.Localize());
        edit.State = ElementState.FALSE;
        EntryLine.SetStableTextSize(edit.ButtonText, 68);
        TextButton add = new(LangKey.MM_ADD.Localize());
        EntryLine.SetStableTextSize(add.ButtonText, 30);
        TextButton clear = new(LangKey.MM_CLEAR.Localize());
        EntryLine.SetStableTextSize(clear.ButtonText, 30);
        editButtons.Add(reload);
        editButtons.Add(restoreDefaults);
        editButtons.Add(edit);
        editButtons.Add(add);
        editButtons.Add(clear);
        pageLayout.Add(editButtons, (_) => SpacingConstants.VSPACE_MEDIUM);
        pageLayout.Add(rulesPane, (_) => rulesHeight, (_) => SpacingConstants.VSPACE_SMALL / 2);
        TextButton up = new("↑");
        TextButton down = new("↓");
        TextButton validate = new(LangKey.MM_VALIDATE.Localize());
        TextButton save = new(LangKey.MM_SAVE.Localize());
        TextLabel state = new(LangKey.MM_STATE.Localize());
        up.Interactable = false;
        down.Interactable = false;
        void UpdateState(SlotConfigState status)
        {
            switch (status)
            {
                case SlotConfigState.FAIL:
                    state.Text.text = LangKey.MM_FAIL.Localize();
                    state.State = ElementState.INVALID;
                    validate.SetMainColor(Color.red);
                    break;
                case SlotConfigState.OK:
                    state.Text.text = LangKey.MM_OK.Localize();
                    state.State = ElementState.DEFAULT;
                    validate.SetMainColor(Color.green);
                    state.SetMainColor(Color.green);
                    break;
                case SlotConfigState.MODDED:
                    state.Text.text = LangKey.MM_MODDED.Localize();
                    validate.MaybeApplyDefaultColors();
                    state.State = ElementState.TRUE;
                    break;
                default:
                    break;
            }
        }

        List<EntryLine> rows = new();
        void MarkModified() => UpdateState(SlotConfigState.MODDED);

        void ClearRows()
        {
            EntryLine.UnSelectLine();
            for (int i = rows.Count - 1; i >= 0; i--)
            {
                rows[i].Recycle();
            }
        }

        void PopulateRows()
        {
            foreach (var rule in slotData.baseInfos)
            {
                var row = EntryLine.Spawn(rulesGroup, rows, up, down, MarkModified);
                row.Init(rule);
                row.ApplyRuleConstraints();
            }
        }

        slotData.LoadSyncConfig();
        PopulateRows();

        reload.OnSubmit = () =>
        {
            ClearRows();
            slotData.LoadSyncConfig();
            PopulateRows();
            MarkModified();
        };
        restoreDefaults.OnSubmit = () =>
        {
            ClearRows();
            slotData.baseInfos = SyncManager.DefaultConfig();
            PopulateRows();
            MarkModified();
        };
        add.OnSubmit = () =>
        {
            EntryLine.UnSelectLine();
            var row = EntryLine.Spawn(rulesGroup, rows, up, down, MarkModified);
            row.ApplyRuleConstraints();
            MarkModified();
        };
        clear.OnSubmit = () =>
        {
            ClearRows();
            MarkModified();
        };

        GridGroup actions = new(5);
        void MoveSelectedRow(int offset)
        {
            var row = EntryLine.current_editing_entry;
            int sourceIndex = row.index_int - 1;
            int targetIndex = sourceIndex + offset;
            rows.Remove(row);
            rulesGroup.Remove(row.parentgroup);
            rows.Insert(targetIndex, row);
            rulesGroup.Insert(targetIndex, row.parentgroup, _ => row.GetHeight(), _ => SpacingConstants.VSPACE_SMALL / 2);
            EntryLine.UpdateFrom(rows, Math.Min(sourceIndex, targetIndex));
            row.ApplyRuleConstraints();
        }

        up.OnSubmit = () => MoveSelectedRow(-1);
        down.OnSubmit = () => MoveSelectedRow(1);

        bool ValidateRows()
        {
            bool valid = true;
            foreach (var row in rows)
            {
                // Validate all rows to mark every invalid control.
                valid &= row.Validate();
            }
            return valid;
        }

        validate.OnSubmit = () => validate.SetMainColor(ValidateRows() ? Color.green : Color.red);
        save.OnSubmit = () =>
        {
            if (ValidateRows())
            {
                UpdateState(SlotConfigState.OK);
                slotData.baseInfos = new();
                foreach (var line in rows)
                {
                    slotData.baseInfos.Add(line.SaveToBaseInfo());
                }
                slotData.SaveSyncConfig();
            }
            else
            {
                UpdateState(SlotConfigState.FAIL);
            }
        };
        void UpdateEdit(bool enabled)
        {
            if (GameManager.instance.IsGameplayScene() && enabled) return;

            edit.State = enabled ? ElementState.TRUE : ElementState.FALSE;
            foreach (var button in new[] { reload, restoreDefaults, add, clear, up, down })
            {
                button.Interactable = enabled;
                button.State = enabled ? ElementState.DEFAULT : ElementState.FALSE;
            }

            EntryLine.UnSelectLine();
            foreach (var row in rows)
            {
                row.SetEditingEnabled(enabled);
            }
        }

        edit.OnSubmit = () => UpdateEdit(edit.State != ElementState.TRUE);

        actions.HorizontalSpacing = SpacingConstants.HSPACE_MEDIUM * 2 / 5;
        actions.Add(up);
        actions.Add(down);
        actions.Add(validate);
        actions.AddAt(0, 3, save);
        actions.AddAt(0, 4, state);

        pageLayout.Add(actions);
        slotScreen.AddPage(group);
        UpdateEdit(false);
        slotScreen.pageNumberModel.OnValueChanged += (value) =>
        {
            EntryLine.UnSelectLine();
            up.Interactable = false;
            down.Interactable = false;
        };
        slotScreen.OnGoBack += () => UpdateEdit(false);
    }
}
