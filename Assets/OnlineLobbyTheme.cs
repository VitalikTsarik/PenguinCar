using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class OnlineLobbyTheme : IDisposable
{
    public const float ControlHeight = 48f;
    public const float PanelRadius = 20f;

    public static readonly Color Accent = new Color32(255, 195, 106, 255);
    public static readonly Color Text = new Color32(238, 246, 255, 255);
    public static readonly Color MutedText = new Color32(161, 181, 202, 255);
    public static readonly Color ErrorText = new Color32(255, 174, 166, 255);

    static readonly Color DarkText = new Color32(32, 24, 21, 255);
    static readonly Color Focus = new Color32(255, 217, 153, 255);
    static readonly Color PanelTop = new Color32(22, 33, 48, 253);
    static readonly Color PanelBottom = new Color32(13, 23, 36, 253);
    static readonly Color Edge = new Color32(56, 75, 96, 255);
    static readonly Color Field = new Color32(11, 20, 32, 255);
    static readonly Color SecondaryFill = new Color32(38, 55, 74, 255);
    static readonly Color SecondaryHover = new Color32(49, 69, 92, 255);
    static readonly Color SecondaryDown = new Color32(30, 45, 63, 255);
    static readonly Color PrimaryHover = new Color32(255, 216, 145, 255);
    static readonly Color PrimaryDown = new Color32(231, 160, 76, 255);

    readonly List<Texture2D> textures = new();
    Texture2D backdrop;

    public GUIStyle Title { get; private set; }
    public GUIStyle Subtitle { get; private set; }
    public GUIStyle Section { get; private set; }
    public GUIStyle Body { get; private set; }
    public GUIStyle Muted { get; private set; }
    public GUIStyle Status { get; private set; }
    public GUIStyle Error { get; private set; }
    public GUIStyle Primary { get; private set; }
    public GUIStyle Secondary { get; private set; }
    public GUIStyle Tertiary { get; private set; }
    public GUIStyle Input { get; private set; }
    public GUIStyle CodeInput { get; private set; }
    public GUIStyle DisplayCode { get; private set; }
    public GUIStyle Panel { get; private set; }
    public GUIStyle Divider { get; private set; }
    public GUIStyle SettingValue { get; private set; }
    public GUIStyle SettingValueMuted { get; private set; }

    public void Initialize()
    {
        if (Panel != null) return;

        Title = Label(42, Text, bold: true);
        Subtitle = Label(16, MutedText, wrap: true);
        Section = Label(17, Text, bold: true);
        Body = Label(16, Text, wrap: true);
        Muted = Label(15, MutedText, wrap: true);
        SettingValue = Label(16, Text, bold: true);
        SettingValue.alignment = TextAnchor.MiddleCenter;
        SettingValueMuted = Label(16, MutedText);
        SettingValueMuted.alignment = TextAnchor.MiddleCenter;

        Status = Label(15, Text, wrap: true);
        ApplySurface(Status, 8, Bake(8, SecondaryDown, Edge));
        Status.padding = new RectOffset(12, 12, 9, 9);
        Error = Label(15, ErrorText, wrap: true);
        Color errorFill = new Color32(53, 36, 46, 255);
        ApplySurface(Error, 8, Bake(8, errorFill, new Color32(117, 69, 78, 255)));
        Error.padding = new RectOffset(12, 12, 9, 9);

        Primary = Button(17, DarkText);
        ApplySurface(Primary, 9,
            Bake(9, Accent, new Color32(255, 212, 144, 255)),
            Bake(9, PrimaryHover, PrimaryHover),
            Bake(9, PrimaryDown, new Color32(255, 195, 106, 255)),
            Bake(9, PrimaryHover, new Color32(255, 250, 233, 255), 3));
        Secondary = Button(16, Text);
        ApplySurface(Secondary, 9,
            Bake(9, SecondaryFill, Edge),
            Bake(9, SecondaryHover, new Color32(95, 119, 146, 255)),
            Bake(9, SecondaryDown, Edge),
            Bake(9, SecondaryFill, Focus, 2));
        Tertiary = Button(15, MutedText);
        Tertiary.alignment = TextAnchor.MiddleLeft;
        Tertiary.padding = new RectOffset(4, 4, 0, 0);
        ApplySurface(Tertiary, 8, Bake(8, PanelBottom, new Color32(38, 53, 71, 255)),
            Bake(8, SecondaryDown, SecondaryDown),
            Bake(8, SecondaryHover, Edge),
            Bake(8, SecondaryDown, Focus, 2));
        Tertiary.hover.textColor = Text;
        Tertiary.focused.textColor = Text;

        Input = new GUIStyle(GUI.skin.textField)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 17,
            margin = new RectOffset(),
            padding = new RectOffset(12, 12, 0, 0),
            stretchWidth = true
        };
        ApplySurface(Input, 8, Bake(8, Field, Edge),
            Bake(8, Field, new Color32(103, 134, 168, 255)), null,
            Bake(8, Field, Focus, 2));
        SetTextStates(Input, Text);
        CodeInput = new GUIStyle(Input) { fontSize = 20, fontStyle = FontStyle.Bold };
        DisplayCode = Label(33, Accent, bold: true);
        DisplayCode.alignment = TextAnchor.MiddleCenter;
        ApplySurface(DisplayCode, 9, Bake(9, Field, Edge));
        DisplayCode.padding = new RectOffset(10, 10, 10, 10);

        Panel = new GUIStyle { padding = new RectOffset(24, 24, 24, 24) };
        ApplySurface(Panel, (int)PanelRadius,
            Bake((int)PanelRadius, PanelTop, new Color32(62, 85, 109, 255), 1, PanelBottom));
        Divider = new GUIStyle { fixedHeight = 1 };
        Divider.normal.background = Bake(0, Edge, Edge, 0);
        backdrop = BakeBackdrop();
    }

    public void DrawBackdrop(Rect screen)
    {
        Initialize();
        if (Event.current.type == EventType.Repaint)
            GUI.DrawTexture(screen, backdrop, ScaleMode.StretchToFill);
    }

    static GUIStyle Label(int size, Color color, bool bold = false, bool wrap = false)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = size,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            margin = new RectOffset(),
            padding = new RectOffset(),
            wordWrap = wrap
        };
        SetTextStates(style, color);
        return style;
    }

    static GUIStyle Button(int size, Color color)
    {
        var style = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = size,
            fontStyle = FontStyle.Bold,
            margin = new RectOffset(),
            padding = new RectOffset(12, 12, 0, 0)
        };
        SetTextStates(style, color);
        return style;
    }

    static void SetTextStates(GUIStyle style, Color color)
    {
        style.normal.textColor = style.onNormal.textColor = color;
        style.hover.textColor = style.onHover.textColor = color;
        style.active.textColor = style.onActive.textColor = color;
        style.focused.textColor = style.onFocused.textColor = color;
    }

    static void ApplySurface(GUIStyle style, int radius, Texture2D normal, Texture2D hover = null,
        Texture2D down = null, Texture2D focus = null)
    {
        int slice = radius + 1;
        style.border = new RectOffset(slice, slice, slice, slice);
        style.normal.background = style.onNormal.background = normal;
        style.hover.background = style.onHover.background = hover ? hover : normal;
        style.active.background = style.onActive.background = down ? down : normal;
        style.focused.background = style.onFocused.background = focus ? focus : normal;
    }

    Texture2D Bake(int radius, Color top, Color stroke, float strokeWidth = 1, Color? bottom = null)
    {
        // Nine-slice keeps the stroke and corners intact when controls widen.
        int size = 2 * (radius + 1) + 10;
        float half = size * .5f;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            Color fill = Color.Lerp(bottom ?? top, top, y / (float)(size - 1));
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2(Mathf.Abs(x + .5f - half), Mathf.Abs(y + .5f - half));
                point -= Vector2.one * (half - 1 - radius);
                float distance = Vector2.Max(point, Vector2.zero).magnitude +
                    Mathf.Min(Mathf.Max(point.x, point.y), 0) - radius;
                Color pixel = strokeWidth > 0
                    ? Color.Lerp(stroke, fill, Mathf.Clamp01(-distance - strokeWidth + .5f))
                    : fill;
                pixel.a *= Mathf.Clamp01(.5f - distance);
                pixels[y * size + x] = pixel;
            }
        }

        return BuildTexture(size, size, pixels);
    }

    Texture2D BakeBackdrop()
    {
        const int width = 128;
        var pixels = new Color32[width];
        for (int x = 0; x < width; x++)
        {
            float t = Mathf.SmoothStep(0, 1, x / (float)(width - 1));
            pixels[x] = new Color(0.027f, 0.061f, 0.110f, Mathf.Lerp(.85f, .08f, t));
        }
        return BuildTexture(width, 1, pixels);
    }

    Texture2D BuildTexture(int width, int height, Color32[] pixels)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        textures.Add(texture);
        return texture;
    }

    public void Dispose()
    {
        foreach (var texture in textures)
            UnityEngine.Object.Destroy(texture);
        textures.Clear();
        Panel = null;
        backdrop = null;
    }
}
