using System.IO;
using UnityEngine;
using UnityEngine.Sprites;

public sealed partial class SoloMenu
{
    private static readonly Color32 Background = new Color32(25, 35, 29, 255);
    private static readonly Color32 Sidebar = new Color32(19, 28, 23, 255);
    private static readonly Color32 Panel = new Color32(32, 46, 37, 255);
    private static readonly Color32 Raised = new Color32(42, 59, 47, 255);
    private static readonly Color32 Hover = new Color32(57, 76, 57, 255);
    private static readonly Color32 Line = new Color32(77, 95, 71, 255);
    private static readonly Color32 Accent = new Color32(173, 219, 180, 255);
    private static readonly Color32 AccentHover = new Color32(199, 236, 196, 255);
    private static readonly Color32 Copper = new Color32(232, 179, 111, 255);
    private static readonly Color32 CopperHover = new Color32(249, 203, 140, 255);
    private static readonly Color32 Text = new Color32(249, 242, 222, 255);
    private static readonly Color32 Secondary = new Color32(198, 207, 182, 255);
    private static readonly Color32 DarkText = new Color32(28, 40, 28, 255);
    private static readonly Color32 ButtonShadow = new Color32(13, 23, 17, 255);
    private static readonly Color32 ButtonLip = new Color32(113, 135, 98, 155);
    private static readonly Color32 PrimaryLip = new Color32(246, 255, 224, 205);

    private enum ActionArt { None = -1, Medkit, Sun, Moon, Wallet, Favorite, Anchor, Blueprint, Reset }

    private Font interfaceFont;
    private Texture2D iconAtlas;
    private Texture2D actionAtlas;
    private Texture2D headerWash;
    private Texture2D[] themeTextures;
    private GUIStyle shell, card, smallRound;
    private GUIStyle brand, title, section, body, muted, small, wrappedSmall, centered, rightSmall, rightAccent, warning, balance, itemTitle;
    private GUIStyle buttonText, buttonDark, navText, navDark, input, inputCenter, sliderTrack, sliderThumb;
    private GUIStyle groupLabel;
    private GUIStyle navDarkRight;

    private void InitTheme()
    {
        if (shell != null)
            return;

        interfaceFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 16);
        iconAtlas = LoadIconAtlas("MuckFieldKit.Icons");
        actionAtlas = LoadIconAtlas("MuckFieldKit.Actions");
        headerWash = CreateHeaderWash();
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
        groupLabel = Label(11, Copper, true);
        navDarkRight = Label(12, DarkText, true, TextAnchor.MiddleRight);
        wrappedSmall = Label(13, Secondary);
        wrappedSmall.wordWrap = true;
        centered = Label(13, Text, false, TextAnchor.MiddleCenter);
        rightSmall = Label(12, Secondary, false, TextAnchor.MiddleRight);
        rightAccent = Label(14, Accent, true, TextAnchor.MiddleRight);
        warning = Label(12, Copper);
        balance = Label(45, Copper, true);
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
        if (actionAtlas != null)
            Destroy(actionAtlas);
        if (headerWash != null)
            Destroy(headerWash);
    }

    private Texture2D LoadIconAtlas(string name)
    {
        using (Stream stream = typeof(SoloMenu).Assembly.GetManifestResourceStream(name))
        {
            if (stream != null)
            {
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
                        return texture;
                    Destroy(texture);
                }
            }
            Logger.LogWarning("Could not load Field Kit artwork: " + name);
            return null;
        }
    }

    private static Texture2D CreateHeaderWash()
    {
        const int width = 64;
        const int height = 16;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float across = (float)x / (width - 1);
            float fade = Mathf.Sin((float)y / (height - 1) * Mathf.PI);
            Color tint = Color.Lerp(Accent, Copper, across);
            tint.a = .13f * Mathf.Sin(across * Mathf.PI) * fade;
            pixels[y * width + x] = tint;
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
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
        if (Event.current.type == EventType.Repaint)
            GUI.DrawTexture(new Rect(212, 19, 720, 81), headerWash);
        Paint(new Rect(218, 26, 62, 62), card, Line);
        Paint(new Rect(219, 27, 60, 60), card, Sidebar);
        DrawTabArt(tab, new Rect(222, 30, 54, 54));
        GUI.Label(new Rect(296, 24, 431, 45), label, title);
        GUI.Label(new Rect(298, 69, 632, 22), description, muted);
        Fill(new Rect(219, 100, 713, 1), Line);
        float sheen = MotionProgress(pageStarted, TabDuration, Time.realtimeSinceStartup, reduceMotion.Value);
        Fill(new Rect(219, 100, Mathf.Lerp(27f, 74f, sheen), 2), Copper);
    }

    private void DrawTabArt(int index, Rect rect)
    {
        DrawAtlasIcon(index >= 7 ? actionAtlas : iconAtlas,
            index == 7 ? (int)ActionArt.Blueprint : index == 8 ? (int)ActionArt.Favorite : index == 9 ? (int)ActionArt.Anchor : index + 1, rect);
    }

    private void DrawMark()
    {
        float intro = MotionProgress(entryStarted, EntryDuration, Time.realtimeSinceStartup, reduceMotion.Value);
        float lift = (1f - intro) * 5f;
        Paint(new Rect(19, 20, 53, 53), card, Color.Lerp(Hover, Raised, intro));
        DrawAtlasIcon(iconAtlas, 0, new Rect(19, 20 + lift, 53, 53));
    }

    private static void DrawAtlasIcon(Texture2D atlas, int tile, Rect rect)
    {
        if (Event.current.type != EventType.Repaint || atlas == null)
            return;
        var uv = new Rect((tile % 4) * .25f, tile < 4 ? .5f : 0f, .25f, .5f);
        Color previous = GUI.color;
        if (!GUI.enabled)
            GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * .55f);
        GUI.DrawTextureWithTexCoords(rect, atlas, uv);
        GUI.color = previous;
    }

    private void Card(Rect rect, string label)
    {
        Paint(rect, card, Panel);
        GUI.Label(new Rect(rect.x + 16, rect.y + 13, rect.width - 32, 24), label, section);
    }

    private bool Button(Rect rect, string label, bool primary = false, bool nav = false,
        ActionArt art = ActionArt.None, bool warm = false)
    {
        bool hovering = GUI.enabled && rect.Contains(Event.current.mousePosition);
        float hover = AnimateControl(buttonHover, rect, hovering ? 1f : 0f, 0f);
        Color color = primary ? Color.Lerp(warm ? Copper : Accent, warm ? CopperHover : AccentHover, hover) :
            Color.Lerp(Raised, Hover, hover);
        if (!GUI.enabled)
            color = Color.Lerp(Panel, Raised, .55f);
        bool pressed = hovering && Input.GetMouseButton(0);
        Rect face = new Rect(rect.x, rect.y + (pressed ? 1f : 0f), rect.width, rect.height - 1f);
        Paint(new Rect(rect.x, rect.y + 2f, rect.width, rect.height - 1f), smallRound, ButtonShadow);
        Paint(face, smallRound, color);
        if (GUI.enabled && !pressed)
            Fill(new Rect(face.x + 7f, face.y + 1f, face.width - 14f, 1f), primary ? PrimaryLip : ButtonLip);
        Rect textRect = nav ? new Rect(face.x + 15, face.y, face.width - 30, face.height) : face;
        GUIStyle style = nav ? (primary ? navDark : navText) : (primary && GUI.enabled ? buttonDark : buttonText);
        if (art != ActionArt.None)
        {
            float size = Mathf.Min(27f, face.height - 5f);
            float left = face.center.x - size / 2f;
            if (label.Length != 0)
            {
                float textWidth = style.CalcSize(new GUIContent(label)).x;
                left = Mathf.Max(face.x + 6f, face.center.x - (size + 4f + textWidth) / 2f);
                textRect = new Rect(left + size + 4f, face.y, Mathf.Min(textWidth + 2f, face.xMax - left - size - 7f), face.height);
            }
            DrawAtlasIcon(actionAtlas, (int)art, new Rect(left, face.center.y - size / 2f, size, size));
        }
        if (label.Length != 0)
            GUI.Label(textRect, label, style);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    private bool EnabledButton(Rect rect, string label, bool primary, bool enabled, ActionArt art = ActionArt.None)
    {
        bool previous = GUI.enabled;
        GUI.enabled = previous && enabled;
        bool clicked = Button(rect, label, primary, art: art);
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

    private bool Toggle(Rect rect, string label, string shortcut, bool active, ActionArt art = ActionArt.None)
    {
        bool clicked = Button(rect, "");
        float textWidth = shortcut.Length == 0 ? rect.width - 53f : rect.width - 76f;
        float iconWidth = art == ActionArt.None ? 0f : 32f;
        if (art != ActionArt.None)
            DrawAtlasIcon(actionAtlas, (int)art, new Rect(rect.x + 10f, rect.center.y - 13f, 26f, 26f));
        GUI.Label(new Rect(rect.x + 12 + iconWidth, rect.y, textWidth - iconWidth, rect.height), label, body);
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
