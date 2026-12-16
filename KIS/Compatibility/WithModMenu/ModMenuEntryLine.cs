using Silksong.ModMenu;
using Silksong.ModMenu.Elements;
using UnityEngine.UI;
using static KIS.SyncManager;

namespace KIS.Compatibility;

public class EntryLine
{
    private const int DefaultFontSize = 30;

    public static void SetStableTextSize(Text text, int size)
    {
        if (text == null) return;
        var changeScale = text.GetComponent<ChangeTextFontScaleOnHandHeld>();
        if (changeScale != null) changeScale.enabled = false;
        text.fontSize = size;
    }

    List<EntryLine> current_lines;
    internal FreeGroup parentgroup;
    internal GridGroup line;
    VariableVerticalGroup scroll;
    TextButton up;
    TextButton down;
    Action update_action;
    internal int index_int = 0;

    TextButton index;
    TextButton hornet;
    SyncVariableInfo current_hornet_info = null;
    TextButton hornet_value;
    object current_hornet_value = null;
    TextButton mode;
    SyncMode? current_mode = null;
    TextButton knight;
    SyncVariableInfo current_knight_info = null;
    TextButton knight_value;
    object current_knight_value = null;
    TextButton add;
    TextButton delete;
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
                int count = Math.Max(
                    SyncVariableRegistry.AcceptableHornetVariables.Count,
                    SyncVariableRegistry.AcceptableKnightVariables.Count) + 1;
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
                line.scroll?.NotifyContentChanged();
            }

            switch (mode)
            {
                case LineButtonMode.HORNET_VARIABLE:
                    RenderOptions(
                        mode,
                        SyncVariableRegistry.AcceptableHornetVariables,
                        info => info.name.ToString(),
                        info => current_editing_entry.current_hornet_info == info,
                        includeNone: true,
                        isNoneSelected: current_editing_entry.current_hornet_info == null);
                    break;
                case LineButtonMode.KNIGHT_VARIABLE:
                    RenderOptions(
                        mode,
                        SyncVariableRegistry.AcceptableKnightVariables,
                        info => info.name.ToString(),
                        info => current_editing_entry.current_knight_info == info,
                        includeNone: true,
                        isNoneSelected: current_editing_entry.current_knight_info == null);
                    break;
                case LineButtonMode.MODE:
                    RenderOptions(
                        mode,
                        syncModes,
                        m => ((LangKey)Enum.Parse(typeof(LangKey), "SYNC_MODE_" + m.ToString())).Localize().ToString(),
                        m => current_editing_entry.current_mode == m,
                        includeNone: false,
                        isNoneSelected: false);
                    break;
                case LineButtonMode.HORNET_VALUE:
                    RenderValueOptions(mode, line.current_hornet_info, line.current_hornet_value, "hornet");
                    break;
                case LineButtonMode.KNIGHT_VALUE:
                    RenderValueOptions(mode, line.current_knight_info, line.current_knight_value, "knight");
                    break;
            }

            OptionsBlock.Visibility.VisibleSelf = true;
        }
        line.ApplyRuleConstraints();
    }

    private static void RenderOptions<T>(
        LineButtonMode mode,
        IReadOnlyList<T> items,
        Func<T, string> labelSelector,
        Func<T, bool> isSelected,
        bool includeNone,
        bool isNoneSelected)
    {
        for (int i = 0; i < optionButtons.Length; i++)
        {
            var button = optionButtons[i];
            if (i < items.Count)
            {
                var item = items[i];
                button.ButtonText.text = labelSelector(item);
                SetStableTextSize(button.ButtonText, DefaultFontSize);
                button.Visibility.VisibleSelf = true;
                button.OnSubmit = () => SelectOptionsButton(mode, item);
                SetOptionSelection(button, isSelected(item));
            }
            else if (includeNone && i == items.Count)
            {
                button.ButtonText.text = MoreLanguge.None;
                SetStableTextSize(button.ButtonText, DefaultFontSize);
                button.Visibility.VisibleSelf = true;
                button.OnSubmit = () => SelectOptionsButton(mode, null);
                SetOptionSelection(button, isNoneSelected);
            }
            else
            {
                button.Visibility.VisibleSelf = false;
            }
        }
    }

    private static void RenderValueOptions(LineButtonMode mode, SyncVariableInfo info, object selectedValue, string character)
    {
        var displayValues = info?.display_values;
        var storeValues = info?.store_values;
        bool hasOptions = displayValues != null && storeValues != null && displayValues.Count > 0;

        for (int i = 0; i < optionButtons.Length; i++)
        {
            var button = optionButtons[i];
            if (hasOptions && i < displayValues.Count && i < storeValues.Count)
            {
                var displayValue = displayValues[i];
                var storeValue = storeValues[i];
                button.ButtonText.text = displayValue.ToString();
                button.Visibility.VisibleSelf = true;
                SetStableTextSize(button.ButtonText, DefaultFontSize);
                button.OnSubmit = () => SelectOptionsButton(mode, storeValue);
                SetOptionSelection(button, selectedValue != null && Equals(storeValue, selectedValue));
            }
            else if (!hasOptions && i == 0)
            {
                button.ButtonText.text = MoreLanguge.None;
                button.Visibility.VisibleSelf = true;
                SetStableTextSize(button.ButtonText, DefaultFontSize);
                button.OnSubmit = null;
                SetOptionSelection(button, true);
            }
            else
            {
                button.Visibility.VisibleSelf = false;
            }
        }

        if (info == null)
        {
            $"Error: current {character} variable is null".LogWarning();
        }
    }

    private static void SetOptionSelection(TextButton button, bool selected)
    {
        button.State = selected ? ElementState.TRUE : ElementState.FALSE;
        button.Interactable = !selected;
    }

    static void SelectOptionsButton(LineButtonMode mode, object value)
    {
        if (OptionsBlock == null || current_selected_button == null)
        {
            return;
        }
        switch (mode)
        {
            case LineButtonMode.HORNET_VARIABLE:
                current_editing_entry.current_hornet_info = (SyncVariableInfo)value;
                current_editing_entry.current_hornet_value = null;
                break;
            case LineButtonMode.KNIGHT_VARIABLE:
                current_editing_entry.current_knight_info = (SyncVariableInfo)value;
                current_editing_entry.current_knight_value = null;
                break;
            case LineButtonMode.MODE:
                current_editing_entry.current_mode = (SyncMode)value;
                break;
            case LineButtonMode.HORNET_VALUE:
                current_editing_entry.current_hornet_value = value;
                break;
            case LineButtonMode.KNIGHT_VALUE:
                current_editing_entry.current_knight_value = value;
                break;
        }
        current_editing_entry.error = false;
        current_editing_entry.ApplyRuleConstraints();
        current_editing_entry.update_action?.Invoke();
        OptionsBlock.Visibility.VisibleSelf = false;
        UnSelectLine();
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
            current_editing_entry.scroll?.NotifyContentChanged();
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

        index = CreateLineButton("index", () => SelectLine(this));
        hornet = CreateLineButton("hornet", () => SelectLineButton(hornet, this, LineButtonMode.HORNET_VARIABLE));
        hornet_value = CreateLineButton("value", () => SelectLineButton(hornet_value, this, LineButtonMode.HORNET_VALUE));
        mode = CreateLineButton("mode", () => SelectLineButton(mode, this, LineButtonMode.MODE));
        knight = CreateLineButton("knight", () => SelectLineButton(knight, this, LineButtonMode.KNIGHT_VARIABLE));
        knight_value = CreateLineButton("value", () => SelectLineButton(knight_value, this, LineButtonMode.KNIGHT_VALUE));

        add = CreateLineButton(LangKey.MM_ADD.Localize(), () =>
        {
            Spawn(scroll, scroll.entities.IndexOf(parentgroup) + 1, current_lines, up, down, update_action);
            update_action?.Invoke();
        });
        add.SetMainColor(Color.green);
        add.ApplyDefaultColors = false;

        delete = CreateLineButton(LangKey.MM_DELETE.Localize(), () =>
        {
            var notify = update_action;
            Recycle();
            notify?.Invoke();
        });
        delete.SetMainColor(Color.red);
        delete.ApplyDefaultColors = false;

        line.Visibility.VisibleSelf = false;
        parentgroup = new();
        parentgroup.Add(line, Vector2.zero);
        availableLines.Enqueue(this);
    }

    private TextButton CreateLineButton(string label, Action onSubmit)
    {
        TextButton button = new(label);
        SetStableTextSize(button.ButtonText, DefaultFontSize);
        button.OnSubmit = onSubmit;
        line.Add(button);
        return button;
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

    public static EntryLine Spawn(VariableVerticalGroup scroll, List<EntryLine> lines, TextButton up, TextButton down, Action updateAction)
    {
        return Spawn(scroll, scroll.AllEntities().Count(), lines, up, down, updateAction);
    }

    public static EntryLine Spawn(VariableVerticalGroup scroll, int index, List<EntryLine> lines, TextButton up, TextButton down, Action updateAction)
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
        var entryLine = availableLines.Dequeue();
        entryLine.line.Visibility.VisibleSelf = true;
        entryLine.up = up;
        entryLine.down = down;
        entryLine.update_action = updateAction;
        entryLine.scroll = scroll;
        entryLine.current_lines = lines;
        scroll.Insert(index, entryLine.parentgroup, _ => entryLine.GetHeight(), _ => SpacingConstants.VSPACE_SMALL / 2);
        lines.Insert(index, entryLine);
        UpdateFrom(lines, index);
        entryLine.current_hornet_info = null;
        entryLine.current_hornet_value = null;
        entryLine.current_mode = null;
        entryLine.current_knight_info = null;
        entryLine.current_knight_value = null;
        entryLine.error = false;
        entryLine.ApplyRuleConstraints();
        return entryLine;
    }

    public void Recycle()
    {
        line.Visibility.VisibleSelf = false;
        UnSelectLine();
        scroll.Remove(parentgroup);
        current_lines.Remove(this);
        availableLines.Enqueue(this);
        UpdateFrom(current_lines, index_int - 1);
    }

    internal void Init(SyncBaseInfo baseInfo)
    {
        current_hornet_info = SyncVariableRegistry.AcceptableHornetVariables.Find(info => info.id == baseInfo.hdPath);
        current_knight_info = SyncVariableRegistry.AcceptableKnightVariables.Find(info => info.id == baseInfo.kdPath);
        current_mode = Enum.TryParse(typeof(SyncMode), baseInfo.operation, out object parsedMode) ? (SyncMode)parsedMode : null;
        current_hornet_value = current_hornet_info == null ? null : baseInfo.hdValue;
        current_knight_value = current_knight_info == null ? null : baseInfo.kdValue;
        ApplyRuleConstraints();
    }

    internal SyncBaseInfo SaveToBaseInfo()
    {
        if (!Validate())
        {
            "Validate ERROR, Please Check".LogWarning();
            return null;
        }
        string hdPath = current_hornet_info?.id;
        string kdPath = current_knight_info?.id;
        object hdValue = current_hornet_info == null ? null : current_hornet_value;
        object kdValue = current_knight_info == null ? null : current_knight_value;
        return new(hdPath, hdValue, kdPath, kdValue, current_mode.Value);
    }

    internal static void UpdateFrom(List<EntryLine> lines, int index)
    {
        for (int i = Math.Max(0, index); i < lines.Count; i++)
        {
            lines[i].UpdateIndex(i + 1);
        }
    }

    internal void UpdateIndex(int newIndex)
    {
        index.ButtonText.text = newIndex.ToString();
        index_int = newIndex;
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

    internal void DisableAndClearField(LineButtonMode targetMode)
    {
        switch (targetMode)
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
                mode.Interactable = false;
                current_mode = null;
                mode.State = ElementState.FALSE;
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
        }
    }

    internal void UpdateButtonText()
    {
        SetFieldButtonText(hornet, current_hornet_info != null, current_hornet_info?.name.ToString(), "hornet");
        SetFieldButtonText(hornet_value, current_hornet_value != null,
            current_hornet_value != null ? current_hornet_info?.Store2Display(current_hornet_value)?.ToString() : null, "value");
        SetFieldButtonText(mode, current_mode != null,
            current_mode.HasValue ? ((LangKey)Enum.Parse(typeof(LangKey), "SYNC_MODE_" + current_mode.Value.ToString())).Localize().ToString() : null, "mode");
        SetFieldButtonText(knight, current_knight_info != null, current_knight_info?.name.ToString(), "knight");
        SetFieldButtonText(knight_value, current_knight_value != null,
            current_knight_value != null ? current_knight_info?.Store2Display(current_knight_value)?.ToString() : null, "value");

        if (!error)
        {
            hornet.MaybeApplyDefaultColors();
            hornet_value.MaybeApplyDefaultColors();
            mode.MaybeApplyDefaultColors();
            knight.MaybeApplyDefaultColors();
            knight_value.MaybeApplyDefaultColors();
        }
    }

    private static void SetFieldButtonText(TextButton button, bool hasValue, string text, string placeholder)
    {
        if (hasValue && text != null)
        {
            button.ButtonText.text = text;
            button.State = ElementState.TRUE;
        }
        else
        {
            button.ButtonText.text = placeholder;
            button.State = ElementState.DEFAULT;
        }
    }

    internal void EnableButton(LineButtonMode targetMode)
    {
        TextButton target = targetMode switch
        {
            LineButtonMode.HORNET_VARIABLE => hornet,
            LineButtonMode.HORNET_VALUE => hornet_value,
            LineButtonMode.MODE => mode,
            LineButtonMode.KNIGHT_VARIABLE => knight,
            LineButtonMode.KNIGHT_VALUE => knight_value,
            _ => null
        };
        if (target != null)
        {
            target.Interactable = true;
            target.State = ElementState.DEFAULT;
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
        up.Interactable = false;
        down.Interactable = false;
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
