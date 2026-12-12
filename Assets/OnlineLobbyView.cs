using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;

internal sealed partial class OnlineLobbyView : IDisposable
{
    const string CodeField = "LobbyJoinCode";
    const string HostOnlineButton = "LobbyHostOnline";
    const string JoinOnlineButton = "LobbyJoinOnline";
    const string CopyButton = "LobbyCopyCode";
    const string ResumeButton = "LobbyResume";
    const string LeaveButton = "LobbyLeave";
    const float Padding = 24;
    const float Gap = 12;

    readonly OnlineLobbyTheme theme = new();
    readonly Func<Task> hostOnline;
    readonly Func<string, Task> joinOnline;
    readonly Action leave;
    readonly Action resume;
    readonly PenguinPreferences preferences;

    string code = "";
    string copiedCode;
    float copiedUntil;
    Vector2 scroll;
    readonly List<string> focusOrder = new();
    string keyboardFocus;
    string pendingFieldFocus;
    string keyboardActivation;
    bool revealFocus;
    float scrollHeight;

#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
    const string DirectButton = "LobbyDirect";
    const string AddressField = "LobbyAddress";
    const string PortField = "LobbyPort";
    const string HostDirectButton = "LobbyHostDirect";
    const string JoinDirectButton = "LobbyJoinDirect";

    readonly Func<ushort, bool> hostDirect;
    readonly Func<string, ushort, bool> joinDirect;
    readonly bool allowDirect;
    string address = "127.0.0.1";
    string portText = OnlineCabinSession.DefaultPort.ToString(CultureInfo.InvariantCulture);
    string inputError = "";
    bool showDirect;
#endif

    public OnlineLobbyView(Func<ushort, bool> hostDirect, Func<string, ushort, bool> joinDirect,
        Func<Task> hostOnline, Func<string, Task> joinOnline, Action leave, Action resume, bool allowDirect,
        PenguinPreferences preferences)
    {
        this.hostOnline = hostOnline;
        this.joinOnline = joinOnline;
        this.leave = leave;
        this.resume = resume;
        this.preferences = preferences;
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
        this.hostDirect = hostDirect;
        this.joinDirect = joinDirect;
        this.allowDirect = allowDirect;
#endif
    }

    public void DrawCourse(CabinCourse course, int gatesCleared, bool hosting)
    {
        theme.Initialize();
        const float left = 16;
        float width = Mathf.Min(350, Screen.width - left * 2);
        if (width <= 0) return;

        string title, detail;
        if (gatesCleared >= course.GateCount)
        {
            title = "Course complete";
            detail = hosting ? "R to return everyone to the boarding bay" : "The host can reset for another run";
        }
        else
        {
            title = course.GateName(gatesCleared);
            detail = $"Gate {gatesCleared + 1} of {course.GateCount}";
            if (hosting) detail += "   ·   R to reset";
        }

        var panel = new Rect(left, 16, width, 70);
        GUI.Box(panel, GUIContent.none, theme.Panel);
        GUI.Label(new Rect(panel.x + 14, panel.y + 9, width - 28, 23), title, theme.Section);
        GUI.Label(new Rect(panel.x + 14, panel.y + 34, width - 28, 32), detail, theme.Muted);
    }

    public void Draw(bool ready, bool busy, bool connected, bool hosting, string hostedCode, string message,
        bool statusIsError = true)
    {
        theme.Initialize();
        theme.DrawBackdrop(new Rect(0, 0, Screen.width, Screen.height));
        float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 800f), .82f, 1.35f);
        float screenWidth = Screen.width / scale;
        float screenHeight = Screen.height / scale;
        if (screenWidth < 230 || screenHeight < 110) return;
        if (settingsOpen)
        {
            DrawSettings(screenWidth, screenHeight, scale);
            return;
        }
        float width = Mathf.Min(460, screenWidth - 32);
        float contentWidth = width - Padding * 2;
        bool showCode = ready && hosting && !string.IsNullOrEmpty(hostedCode);
        bool stacked = contentWidth < 324;
        string status = message;
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
        if (inputError.Length > 0 && !busy)
        {
            status = inputError;
            statusIsError = true;
        }
#endif
        bool showStatus = !ready && !string.IsNullOrEmpty(status);
        GUIStyle statusStyle = busy || !statusIsError ? theme.Status : theme.Error;
        float statusHeight = showStatus
            ? Mathf.Max(36, statusStyle.CalcHeight(new GUIContent(status), contentWidth - 14)) + Gap
            : 0;
        float sectionHeight = ready ? (showCode ? 190 : 106) : busy ? (connected ? 48 : 0) : 136;
        if (!ready && !busy && stacked) sectionHeight += 54;
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
        if (!ready && !busy && allowDirect) sectionHeight += 42;
        if (!ready && !busy && allowDirect && showDirect) sectionHeight += stacked ? 204 : 150;
#endif
        float desiredHeight = 192 + statusHeight + sectionHeight;
        float panelHeight = Mathf.Min(desiredHeight, screenHeight - 32);
        float panelX = screenWidth >= 900 ? Mathf.Clamp(screenWidth * .065f, 24, 110) : (screenWidth - width) * .5f;
        var panel = new Rect(panelX, (screenHeight - panelHeight) * .5f, width, panelHeight);

        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = previousMatrix * Matrix4x4.Scale(new Vector3(scale, scale, 1));
        GUI.Box(panel, GUIContent.none, theme.Panel);
        bool scrollable = desiredHeight > panelHeight;
        scrollHeight = scrollable ? panelHeight - 4 : 0;
        UpdateKeyboard(ready, busy, connected, showCode);
        if (scrollable)
        {
            var scrollRect = new Rect(panel.x + 2, panel.y + 2, panel.width - 4, panel.height - 4);
            scroll = GUI.BeginScrollView(scrollRect, scroll, new Rect(0, 0, width - 18, desiredHeight - 4),
                false, true);
            contentWidth -= 14;
        }

        Action action = null;
        float left = scrollable ? Padding - 2 : panel.x + Padding;
        float top = scrollable ? Padding - 2 : panel.y + Padding;
        GUI.Label(Row(left, ref top, contentWidth, 54), "PenguinCar", theme.Title);
        GUI.Label(Row(left, ref top, contentWidth, 28),
            ready ? "Press Esc in-game to reopen the lobby." : "Play online with up to three friends.", theme.Subtitle);
        top += 16;
        if (showStatus)
        {
            GUI.Label(Row(left, ref top, contentWidth, statusHeight - Gap), status, statusStyle);
            top += Gap;
        }

        if (ready)
            action = DrawReady(left, ref top, contentWidth, showCode, hostedCode, hosting);
        else if (busy)
        {
            if (connected && Button(LeaveButton, Row(left, ref top, contentWidth, 46), "Disconnect", theme.Secondary))
                action = leave;
        }
        else
            action = DrawConnect(left, ref top, contentWidth, stacked);

        if (Button(SettingsButton, Row(left, ref top, contentWidth, 40, 10), "Settings", theme.Secondary))
            action = OpenSettings;
        if (scrollable) GUI.EndScrollView();
        ApplyFieldFocus();
        GUI.matrix = previousMatrix;
        action?.Invoke();
    }

    void ApplyFieldFocus()
    {
        if (pendingFieldFocus != null)
        {
            if (pendingFieldFocus.Length == 0) GUIUtility.keyboardControl = 0;
            else GUI.FocusControl(pendingFieldFocus);
            pendingFieldFocus = null;
        }
    }

    Action DrawReady(float left, ref float top, float width, bool showCode, string hostedCode, bool hosting)
    {
        if (showCode)
        {
            GUI.Label(Row(left, ref top, width, 23), "Share this join code", theme.Section);
            Rect codeRow = Row(left, ref top, width, 54);
            float copyWidth = Mathf.Min(116, width * .42f);
            GUI.Label(new Rect(codeRow.x, codeRow.y, width - copyWidth - Gap, 54), hostedCode, theme.DisplayCode);
            bool copied = copiedCode == hostedCode && Time.unscaledTime < copiedUntil;
            if (Button(CopyButton, new Rect(codeRow.xMax - copyWidth, codeRow.y + 4, copyWidth, 46),
                copied ? "Copied" : "Copy code", theme.Secondary))
            {
                GUIUtility.systemCopyBuffer = hostedCode;
                copiedCode = hostedCode;
                copiedUntil = Time.unscaledTime + 2;
            }
            top += Gap;
        }

        Action action = Button(ResumeButton, Row(left, ref top, width, 46), "Enter Course", theme.Primary) ? resume : null;
        top += 8;
        if (Button(LeaveButton, Row(left, ref top, width, 40), hosting ? "End session" : "Disconnect", theme.Tertiary))
            action = leave;
        return action;
    }

    Action DrawConnect(float left, ref float top, float width, bool stacked)
    {
        Action action = null;
        if (Button(HostOnlineButton, Row(left, ref top, width, 46), "Host Online", theme.Primary))
            action = () => RunOnline(hostOnline);
        top += 18;

        GUI.Label(Row(left, ref top, width, 23), "Join code", theme.Section);
        Rect field = Row(left, ref top, width, 46);
        const float joinWidth = 128;
        Rect joinButton = stacked
            ? Row(left, ref top, width, 46, 8)
            : new Rect(field.xMax - joinWidth, field.y, joinWidth, field.height);
        if (!stacked) field.width -= joinWidth + Gap;

        code = Field(CodeField, field, code, 16, theme.CodeInput);
        if (Button(JoinOnlineButton, joinButton, "Join by Code", theme.Secondary, !string.IsNullOrWhiteSpace(code)))
            action = () => RunOnline(() => joinOnline(code));

#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
        if (!allowDirect) return action;

        top += 6;
        bool directWasOpen = showDirect;
        if (Button(DirectButton, Row(left, ref top, width, 38), (showDirect ? "−  " : "+  ") + "Direct IP / LAN",
            theme.Tertiary))
        {
            showDirect = !showDirect;
            inputError = "";
        }
        if (directWasOpen)
        {
            Action directAction = DrawDirect(left, ref top, width, stacked);
            if (directAction != null) action = directAction;
        }
#endif
        return action;
    }

#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
    Action DrawDirect(float left, ref float top, float width, bool stacked)
    {
        top += 6;
        float portWidth = 82;
        float addressWidth = width - portWidth - Gap;
        float portX = left + addressWidth + Gap;
        GUI.Label(new Rect(left, top, addressWidth, 22), "Host address", theme.Section);
        GUI.Label(new Rect(portX, top, portWidth, 22), "UDP port", theme.Section);
        top += 22;
        address = Field(AddressField, new Rect(left, top, addressWidth, 46), address, 255, theme.Input);
        portText = Field(PortField, new Rect(portX, top, portWidth, 46), portText, 5, theme.CodeInput);
        top += 46 + Gap;

        float buttonWidth = stacked ? width : (width - Gap) * .5f;
        Rect host = new Rect(left, top, buttonWidth, 46);
        Rect join = stacked ? new Rect(left, top + 54, width, 46) : new Rect(host.xMax + Gap, top, buttonWidth, 46);
        Action action = Button(HostDirectButton, host, "Host by IP", theme.Secondary) ? () => ConnectDirect(true) : null;
        if (Button(JoinDirectButton, join, "Join by IP", theme.Secondary))
            action = () => ConnectDirect(false);
        return action;
    }
#endif

    void RunOnline(Func<Task> connect)
    {
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
        inputError = "";
#endif
        _ = connect();
    }

#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
    void ConnectDirect(bool host)
    {
        if (!ushort.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out ushort port) || port == 0)
        {
            inputError = "Enter a UDP port from 1 to 65535.";
            return;
        }
        if (!host && string.IsNullOrWhiteSpace(address))
        {
            inputError = "Enter the host’s address.";
            return;
        }
        inputError = "";
        if (host) hostDirect(port);
        else joinDirect(address, port);
    }
#endif

    void UpdateKeyboard(bool ready, bool busy, bool connected, bool showCode)
    {
        focusOrder.Clear();
        if (ready)
        {
            if (showCode) focusOrder.Add(CopyButton);
            focusOrder.Add(ResumeButton);
            focusOrder.Add(LeaveButton);
        }
        else if (!busy)
        {
            focusOrder.Add(HostOnlineButton);
            focusOrder.Add(CodeField);
            if (!string.IsNullOrWhiteSpace(code)) focusOrder.Add(JoinOnlineButton);
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
            if (allowDirect)
            {
                focusOrder.Add(DirectButton);
                if (showDirect)
                {
                    focusOrder.Add(AddressField);
                    focusOrder.Add(PortField);
                    focusOrder.Add(HostDirectButton);
                    focusOrder.Add(JoinDirectButton);
                }
            }
#endif
        }
        else if (connected) focusOrder.Add(LeaveButton);
        focusOrder.Add(SettingsButton);
        NavigateKeyboard();
    }

    void NavigateKeyboard()
    {
        keyboardActivation = null;
        if (keyboardFocus != null && !focusOrder.Contains(keyboardFocus))
            SetKeyboardFocus(null);

        Event current = Event.current;
        if (current.type != EventType.KeyDown || focusOrder.Count == 0) return;
        if (current.keyCode == KeyCode.Tab)
        {
            int currentIndex = focusOrder.IndexOf(keyboardFocus);
            int next = currentIndex < 0
                ? (current.shift ? focusOrder.Count - 1 : 0)
                : (currentIndex + (current.shift ? -1 : 1) + focusOrder.Count) % focusOrder.Count;
            SetKeyboardFocus(focusOrder[next]);
            revealFocus = true;
            current.Use();
            return;
        }

        bool enter = current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter;
        if (enter && keyboardFocus == CodeField && !string.IsNullOrWhiteSpace(code))
            keyboardActivation = JoinOnlineButton;
        else if ((enter || current.keyCode == KeyCode.Space) && keyboardFocus != null && !IsField(keyboardFocus))
            keyboardActivation = keyboardFocus;
        if (keyboardActivation != null) current.Use();
    }

    void SetKeyboardFocus(string name)
    {
        keyboardFocus = name;
        pendingFieldFocus = IsField(name) ? name : "";
    }

    static bool IsField(string name) =>
#if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
        name == AddressField || name == PortField ||
#endif
        name == CodeField;

    bool Button(string name, Rect rect, string label, GUIStyle style, bool enabled = true)
    {
        if (enabled)
        {
            TrackFocus(name, rect);
            if (keyboardFocus == name && Event.current.type == EventType.Repaint)
            {
                var outline = new Rect(rect.x - 3, rect.y - 3, rect.width + 6, rect.height + 6);
                GUI.DrawTexture(outline, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                    OnlineLobbyTheme.Accent, 2, 11);
            }
        }
        bool wasEnabled = GUI.enabled;
        GUI.enabled = wasEnabled && enabled;
        bool clicked = GUI.Button(rect, label, style);
        GUI.enabled = wasEnabled;
        return enabled && (clicked || keyboardActivation == name);
    }

    string Field(string name, Rect rect, string value, int maxLength, GUIStyle style)
    {
        TrackFocus(name, rect);
        GUI.SetNextControlName(name);
        return GUI.TextField(rect, value, maxLength, style);
    }

    void TrackFocus(string name, Rect rect)
    {
        Event current = Event.current;
        if (current.type == EventType.MouseDown && current.button == 0 && rect.Contains(current.mousePosition))
            SetKeyboardFocus(name);

        if (!revealFocus || keyboardFocus != name) return;
        revealFocus = false;
        if (scrollHeight <= 0) return;
        if (rect.yMin < scroll.y) scroll.y = rect.yMin - 4;
        if (rect.yMax > scroll.y + scrollHeight) scroll.y = rect.yMax - scrollHeight + 4;
    }

    static Rect Row(float left, ref float top, float width, float height, float spaceBefore = 0)
    {
        top += spaceBefore;
        var rect = new Rect(left, top, width, height);
        top += height;
        return rect;
    }

    public void Dispose() => theme.Dispose();
}
