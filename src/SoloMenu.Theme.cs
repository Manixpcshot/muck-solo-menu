using System.IO;
using UnityEngine;
using UnityEngine.Sprites;

public sealed partial class SoloMenu
{
    private static readonly Color32 Background = new Color32(20, 33, 40, 255);
    private static readonly Color32 Sidebar = new Color32(15, 26, 34, 255);
    private static readonly Color32 Panel = new Color32(25, 43, 50, 255);
    private static readonly Color32 Raised = new Color32(33, 55, 62, 255);
    private static readonly Color32 Hover = new Color32(43, 71, 76, 255);
    private static readonly Color32 Line = new Color32(57, 87, 91, 255);
    private static readonly Color32 Accent = new Color32(158, 234, 205, 255);
    private static readonly Color32 AccentHover = new Color32(194, 248, 224, 255);
    private static readonly Color32 Copper = new Color32(246, 184, 115, 255);
    private static readonly Color32 Text = new Color32(247, 241, 220, 255);
    private static readonly Color32 Secondary = new Color32(181, 207, 204, 255);
    private static readonly Color32 DarkText = new Color32(17, 38, 40, 255);
    private static readonly Color32 ButtonShadow = new Color32(10, 23, 29, 255);
    private static readonly Color32 ButtonLip = new Color32(86, 124, 125, 185);
    private static readonly Color32 PrimaryLip = new Color32(225, 253, 231, 220);

    private Font interfaceFont;
    private Texture2D iconAtlas;
    private Texture2D[] themeTextures;
    private GUIStyle shell, card, smallRound;
    private GUIStyle brand, title, section, body, muted, small, wrappedSmall, centered, rightSmall, rightAccent, warning, balance, itemTitle;
    private GUIStyle buttonText, buttonDark, navText, navDark, input, inputCenter, sliderTrack, sliderThumb;

    private void InitTheme()
    {
        if (shell != null)
            return;

        interfaceFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 16);
        LoadIconAtlas();
        themeTextures = new[] { RoundedTexture(16), RoundedTexture(10), RoundedTexture(6) };
        shell = Shape(themeTextures[0], 16);
        card = Shape(themeTextures[1], 10);
        smallRound = Shape(themeTextures[2], 6);

        brand = Label(21, Text, true);
        title = Label(33, Text, true);
        section = Label(17, Text, true);
        body = Label(14, Text);
        muted = Label(14, Secondary);
        small = Label(12, Secondary);
        wrappedSmall = Label(13, Secondary);
        wrappedSmall.wordWrap = true;
        centered = Label(13, Text, false, TextAnchor.MiddleCenter);
        rightSmall = Label(12, Secondary, false, TextAnchor.MiddleRight);
        rightAccent = Label(14, Accent, true, TextAnchor.MiddleRight);
        warning = Label(12, Copper);
        balance = Label(45, Accent, true);
        itemTitle = Label(15, Text, true);
        itemTitle.wordWrap = true;
        buttonText = Label(13, Text, true, TextAnchor.MiddleCenter);
        buttonDark = Label(13, DarkText, true, TextAnchor.MiddleCenter);
        navText = Label(15, Text, true);
        navDark = Label(15, DarkText, true);
        input = new GUIStyle(GUI.skin.textField)
        {
            font = interfaceFont,
            fontSize = 14,
            padding = new RectOffset(10, 10, 0, 0),
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip
        };
        foreach (GUIStyleState state in new[] { input.normal, input.hover, input.active, input.focused,
            input.onNormal, input.onHover, input.onActive, input.onFocused })
        {
            state.background = null;
            state.textColor = Text;
        }
        inputCenter = new GUIStyle(input) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        sliderTrack = new GUIStyle { fixedHeight = 12 };
        sliderThumb = new GUIStyle { fixedWidth = 12, fixedHeight = 12 };
    }

    private GUIStyle Label(int size, Color color, bool bold = false, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            font = interfaceFont,
            fontSize = size,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            alignment = anchor,
            clipping = TextClipping.Clip,
            padding = new RectOffset()
        };
        style.normal.textColor = color;
        return style;
    }

    private static Texture2D RoundedTexture(int radius)
    {
        int size = 2 * radius + 1;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = new Vector2(x - radius, y - radius).magnitude;
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(radius + .4f - distance) * 255);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static GUIStyle Shape(Texture2D texture, int radius)
    {
        var style = new GUIStyle { border = new RectOffset(radius, radius, radius, radius) };
        style.normal.background = texture;
        return style;
    }

    private void DestroyTheme()
    {
        if (themeTextures != null)
            foreach (Texture2D texture in themeTextures)
                Destroy(texture);
        if (interfaceFont != null)
            Destroy(interfaceFont);
        if (iconAtlas != null)
            Destroy(iconAtlas);
    }

    private void LoadIconAtlas()
    {
        using (Stream stream = typeof(SoloMenu).Assembly.GetManifestResourceStream("MuckFieldKit.Icons"))
        {
            if (stream == null)
            {
                Logger.LogWarning("Field Kit icon atlas was not embedded.");
                return;
            }
            using (var bytes = new MemoryStream())
            {
                stream.CopyTo(bytes);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
                if (ImageConversion.LoadImage(texture, bytes.ToArray(), true))
                    iconAtlas = texture;
                else
                {
                    Destroy(texture);
                    Logger.LogWarning("Field Kit icon atlas could not be decoded.");
                }
            }
        }
    }

    private static void Fill(Rect rect, Color color)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Color previous = GUI.color;
        color.a *= previous.a;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private static void Paint(Rect rect, GUIStyle shape, Color color)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Color previous = GUI.color;
        color.a *= previous.a;
        GUI.color = color;
        shape.Draw(rect, GUIContent.none, false, false, false, false);
        GUI.color = previous;
    }

    private void Heading(string label, string description)
    {
        GUI.Label(new Rect(218, 26, 714, 42), label, title);
        GUI.Label(new Rect(220, 72, 709, 22), description, muted);
        Fill(new Rect(219, 100, 713, 1), Line);
        float sheen = MotionProgress(pageStarted, TabDuration, Time.realtimeSinceStartup, reduceMotion.Value);
        Fill(new Rect(219, 100, Mathf.Lerp(27f, 74f, sheen), 2), Accent);
    }

    private void DrawMark()
    {
        float intro = MotionProgress(entryStarted, EntryDuration, Time.realtimeSinceStartup, reduceMotion.Value);
        float lift = (1f - intro) * 5f;
        Paint(new Rect(19, 20, 53, 53), card, Color.Lerp(Hover, Raised, intro));
        DrawAtlasIcon(0, new Rect(19, 20 + lift, 53, 53));
    }

    private void DrawAtlasIcon(int tile, Rect rect)
    {
        if (Event.current.type != EventType.Repaint || iconAtlas == null)
            return;
        var uv = new Rect((tile % 4) * .25f, tile < 4 ? .5f : 0f, .25f, .5f);
        GUI.DrawTextureWithTexCoords(rect, iconAtlas, uv);
    }

    private void Card(Rect rect, string label)
    {
        Paint(rect, card, Panel);
        GUI.Label(new Rect(rect.x + 16, rect.y + 13, rect.width - 32, 24), label, section);
    }

    private bool Button(Rect rect, string label, bool primary = false, bool nav = false)
    {
        bool hovering = GUI.enabled && rect.Contains(Event.current.mousePosition);
        float hover = AnimateControl(buttonHover, rect, hovering ? 1f : 0f, 0f);
        Color color = primary ? Color.Lerp(Accent, AccentHover, hover) : Color.Lerp(Raised, Hover, hover);
        if (!GUI.enabled)
            color = Color.Lerp(Panel, Raised, .55f);
        bool pressed = hovering && Input.GetMouseButton(0);
        Rect face = new Rect(rect.x, rect.y + (pressed ? 1f : 0f), rect.width, rect.height - 1f);
        Paint(new Rect(rect.x, rect.y + 2f, rect.width, rect.height - 1f), smallRound, ButtonShadow);
        Paint(face, smallRound, color);
        if (GUI.enabled && !pressed)
            Fill(new Rect(face.x + 7f, face.y + 1f, face.width - 14f, 1f), primary ? PrimaryLip : ButtonLip);
        Rect textRect = nav ? new Rect(face.x + 15, face.y, face.width - 30, face.height) : face;
        if (label.Length != 0)
            GUI.Label(textRect, label, nav ? (primary ? navDark : navText) : (primary && GUI.enabled ? buttonDark : buttonText));
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    private bool EnabledButton(Rect rect, string label, bool primary, bool enabled)
    {
        bool previous = GUI.enabled;
        GUI.enabled = previous && enabled;
        bool clicked = Button(rect, label, primary);
        GUI.enabled = previous;
        return clicked;
    }

    private string Field(Rect rect, string value, int length, string name, bool number)
    {
        bool focused = GUI.GetNameOfFocusedControl() == name;
        Paint(rect, smallRound, focused ? Accent : Line);
        Paint(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), smallRound, Panel);
        GUI.SetNextControlName(name);
        string entered = GUI.TextField(rect, value, length, number ? inputCenter : input);
        if (!number)
            return entered;
        foreach (char character in entered)
            if (character < '0' || character > '9')
                return value;
        return entered;
    }

    private bool Toggle(Rect rect, string label, string shortcut, bool active)
    {
        bool clicked = Button(rect, "");
        float textWidth = shortcut.Length == 0 ? rect.width - 53f : rect.width - 76f;
        GUI.Label(new Rect(rect.x + 12, rect.y, textWidth, rect.height), label, body);
        GUI.Label(new Rect(rect.xMax - 95, rect.y, 38, rect.height), shortcut, rightSmall);
        var track = new Rect(rect.xMax - 46, rect.y + (rect.height - 18) / 2f, 35, 18);
        float position = AnimateControl(togglePosition, rect, active ? 1f : 0f, active ? 1f : 0f);
        Paint(track, smallRound, Color.Lerp(Line, Accent, position));
        Paint(new Rect(track.x + Mathf.Lerp(3f, 19f, position), track.y + 3, 13, 12), smallRound,
            Color.Lerp(Text, DarkText, position));
        return clicked ? !active : active;
    }

    private float Slider(Rect rect, float value, float min, float max, Color? color = null)
    {
        value = GUI.HorizontalSlider(rect, value, min, max, sliderTrack, sliderThumb);
        float progress = Mathf.InverseLerp(min, max, value);
        float x = Mathf.Lerp(rect.x, rect.xMax - 12, progress);
        Fill(new Rect(rect.x, rect.y + 5, rect.width, 3), Line);
        Fill(new Rect(rect.x, rect.y + 5, (x + 6) - rect.x, 3), color ?? Accent);
        Paint(new Rect(x, rect.y, 12, 12), smallRound, color ?? Accent);
        return value;
    }

    private static void DrawSprite(Rect target, Sprite icon)
    {
        if (Event.current.type != EventType.Repaint || icon == null)
            return;
        Vector4 uv = DataUtility.GetOuterUV(icon);
        Rect source = icon.rect;
        float scale = Mathf.Min(target.width / source.width, target.height / source.height);
        float width = source.width * scale;
        float height = source.height * scale;
        var centeredRect = new Rect(target.center.x - width / 2f, target.center.y - height / 2f, width, height);
        GUI.DrawTextureWithTexCoords(centeredRect, icon.texture, new Rect(uv.x, uv.y, uv.z - uv.x, uv.w - uv.y));
    }
}
