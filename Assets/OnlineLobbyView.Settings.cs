using System;
using UnityEngine;

internal sealed partial class OnlineLobbyView
{
    const string SettingsButton = "LobbySettings";
    const string DoneButton = "SettingsDone";
    const string DefaultsButton = "SettingsDefaults";
    const string WindowMode = "Window mode";
    const string VSync = "VSync";
    const string FrameLimit = "Frame rate limit";
    const string GraphicsQuality = "Graphics quality";
    const string MasterVolume = "Master volume";
    const string MouseSensitivity = "Mouse sensitivity";
    const string InvertY = "Invert vertical look";
    static readonly GUIContent QualityNote =
        new("Graphics quality adjusts render scale, shadows and ambient occlusion.");

    static readonly string[] SettingsTabs = { "Graphics", "Audio", "Controls" };
    bool settingsOpen;
    int settingsTab;
    Vector2 lobbyScroll;

    void OpenSettings()
    {
        settingsOpen = true;
        lobbyScroll = scroll;
        scroll = Vector2.zero;
        SetKeyboardFocus(SettingsTabs[settingsTab]);
    }

    void CloseSettings()
    {
        settingsOpen = false;
        scroll = lobbyScroll;
        SetKeyboardFocus(SettingsButton);
    }

    void DrawSettings(float screenWidth, float screenHeight, float scale)
    {
        float width = Mathf.Min(510, screenWidth - 32);
        float contentWidth = width - Padding * 2;
        bool stacked = contentWidth < 335;
        float rowHeight = stacked ? 72 : 54;
        int rows = settingsTab == 0 ? 4 : settingsTab;
        float qualityNoteHeight = theme.Muted.CalcHeight(QualityNote, contentWidth - 14) + 10;
        float noteHeight = settingsTab == 0 ? qualityNoteHeight : 0;
        const float headerHeight = 60;
        const float tabsHeight = 50;
        const float footerHeight = 42;
        float sharedHeight = Padding * 2 + headerHeight + tabsHeight + footerHeight;
        float desiredHeight = sharedHeight + rows * rowHeight + noteHeight;
        float panelHeight = Mathf.Min(desiredHeight, screenHeight - 32);
        float y = Mathf.Max(16, (screenHeight - (sharedHeight + 4 * rowHeight + qualityNoteHeight)) * .5f);
        var panel = new Rect((screenWidth - width) * .5f, y, width, panelHeight);
        bool scrollable = desiredHeight > panelHeight;
        scrollHeight = scrollable ? panelHeight - 4 : 0;

        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = previousMatrix * Matrix4x4.Scale(new Vector3(scale, scale, 1));
        GUI.Box(panel, GUIContent.none, theme.Panel);
        UpdateSettingsKeyboard();
        Action action = null;
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
        {
            Event.current.Use();
            action = CloseSettings;
        }

        if (scrollable)
        {
            var scrollRect = new Rect(panel.x + 2, panel.y + 2, width - 4, panelHeight - 4);
            scroll = GUI.BeginScrollView(scrollRect, scroll, new Rect(0, 0, width - 18, desiredHeight - 4),
                false, true);
            contentWidth -= 14;
        }
        float left = scrollable ? Padding - 2 : panel.x + Padding;
        float top = scrollable ? Padding - 2 : panel.y + Padding;
        GUI.Label(new Rect(left, top, contentWidth - 72, 50), "Settings", theme.Title);
        if (Button(DoneButton, new Rect(left + contentWidth - 72, top + 5, 72, 40), "Done", theme.Secondary))
            action = CloseSettings;
        top += headerHeight;

        const float tabGap = 6;
        float tabWidth = (contentWidth - tabGap * 2) / 3;
        for (int i = 0; i < SettingsTabs.Length; i++)
        {
            var tabRect = new Rect(left + i * (tabWidth + tabGap), top, tabWidth, 40);
            if (!Button(SettingsTabs[i], tabRect, SettingsTabs[i], i == settingsTab ? theme.Primary : theme.Secondary))
                continue;
            int selected = i;
            action = () =>
            {
                settingsTab = selected;
                scroll = Vector2.zero;
            };
        }
        top += tabsHeight;

        bool changed;
        switch (settingsTab)
        {
            case 0:
                changed = DrawGraphics(left, ref top, contentWidth, rowHeight, stacked);
                GUI.Label(Row(left, ref top, contentWidth, noteHeight), QualityNote, theme.Muted);
                break;
            case 1:
                changed = DrawStepper(MasterVolume, Row(left, ref top, contentWidth, rowHeight),
                    preferences.VolumePercent + "%", ref preferences.VolumePercent, 0, 100, 5, stacked);
                break;
            default:
                changed = DrawStepper(MouseSensitivity, Row(left, ref top, contentWidth, rowHeight),
                    preferences.SensitivityPercent + "%", ref preferences.SensitivityPercent, 20, 200, 10, stacked);
                changed |= DrawToggle(InvertY, Row(left, ref top, contentWidth, rowHeight),
                    ref preferences.InvertY, "On", "Off", stacked);
                break;
        }

        if (Button(DefaultsButton, Row(left, ref top, contentWidth, 38, 4), "Restore defaults", theme.Tertiary))
            action = preferences.RestoreDefaults;
        if (scrollable) GUI.EndScrollView();
        ApplyFieldFocus();
        GUI.matrix = previousMatrix;
        if (changed) preferences.SaveAndApply();
        action?.Invoke();
    }

    bool DrawGraphics(float left, ref float top, float width, float height, bool stacked)
    {
        bool changed = DrawToggle(WindowMode, Row(left, ref top, width, height), ref preferences.Fullscreen,
            "Borderless", "Windowed", stacked);
        int rate = PenguinPreferences.FrameRates[preferences.FrameLimit];
        changed |= DrawToggle(VSync, Row(left, ref top, width, height), ref preferences.VSync, "On", "Off", stacked);
        string rateLabel = preferences.VSync ? "Synced" : rate < 0 ? "Unlimited" : rate + " FPS";
        changed |= DrawStepper(FrameLimit, Row(left, ref top, width, height), rateLabel, ref preferences.FrameLimit,
            0, PenguinPreferences.FrameRates.Length - 1, 1, stacked, !preferences.VSync);
        changed |= DrawStepper(GraphicsQuality, Row(left, ref top, width, height),
            PenguinPreferences.QualityNames[preferences.GraphicsQuality], ref preferences.GraphicsQuality,
            0, PenguinPreferences.QualityNames.Length - 1, 1, stacked);
        return changed;
    }

    Rect DrawSettingLabel(string label, Rect row, bool stacked)
    {
        float controlWidth = stacked ? row.width : 196;
        GUI.Label(new Rect(row.x, row.y, stacked ? row.width : row.width - controlWidth - 8, stacked ? 26 : 40),
            label, theme.Section);
        return new Rect(row.xMax - controlWidth, row.y + (stacked ? 28 : 0), controlWidth, 40);
    }

    bool DrawToggle(string label, Rect row, ref bool value, string on, string off, bool stacked)
    {
        if (!Button(label, DrawSettingLabel(label, row, stacked), value ? on : off, theme.Secondary))
            return false;
        value = !value;
        return true;
    }

    bool DrawStepper(string label, Rect row, string valueLabel, ref int value, int min, int max, int step,
        bool stacked, bool enabled = true)
    {
        Rect control = DrawSettingLabel(label, row, stacked);
        float buttonWidth = Mathf.Min(40, control.width * .21f);
        var down = new Rect(control.x, control.y, buttonWidth, control.height);
        var up = new Rect(control.xMax - buttonWidth, control.y, buttonWidth, control.height);
        GUI.Label(new Rect(down.xMax, control.y, up.xMin - down.xMax, control.height), valueLabel,
            enabled ? theme.SettingValue : theme.SettingValueMuted);
        bool lower = Button(label + "-", down, step > 1 ? "−" : "‹", theme.Secondary, enabled && value > min);
        bool higher = Button(label + "+", up, step > 1 ? "+" : "›", theme.Secondary, enabled && value < max);
        value = Mathf.Clamp(value + (higher ? step : lower ? -step : 0), min, max);
        return lower || higher;
    }

    void UpdateSettingsKeyboard()
    {
        focusOrder.Clear();
        focusOrder.Add(DoneButton);
        focusOrder.AddRange(SettingsTabs);
        switch (settingsTab)
        {
            case 0:
                focusOrder.Add(WindowMode);
                focusOrder.Add(VSync);
                if (!preferences.VSync)
                    AddStepperFocus(FrameLimit, preferences.FrameLimit, 0, PenguinPreferences.FrameRates.Length - 1);
                AddStepperFocus(GraphicsQuality, preferences.GraphicsQuality, 0, PenguinPreferences.QualityNames.Length - 1);
                break;
            case 1:
                AddStepperFocus(MasterVolume, preferences.VolumePercent, 0, 100);
                break;
            default:
                AddStepperFocus(MouseSensitivity, preferences.SensitivityPercent, 20, 200);
                focusOrder.Add(InvertY);
                break;
        }
        focusOrder.Add(DefaultsButton);
        NavigateKeyboard();
    }

    void AddStepperFocus(string label, int value, int min, int max)
    {
        if (value > min) focusOrder.Add(label + "-");
        if (value < max) focusOrder.Add(label + "+");
    }
}
