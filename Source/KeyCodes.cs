using System.Collections.Generic;
using Brutal.ImGuiApi;
using Waylith.Windowing;

namespace ReShadeForRimWorld;

// ReShade.ini keeps keys as GLFW key numbers (F2 is 291), from before 1.7 dropped GLFW,
// so saved keys still work. This maps the game's keys to those numbers and to ImGui's keys
public static class KeyCodes
{
    private static readonly Dictionary<PhysicalKey, (int code, ImGuiKey imgui)> keys = new();
    private static readonly Dictionary<int, PhysicalKey> byCode = new();

    static KeyCodes()
    {
        for (int i = 0; i < 26; i++)
        {
            Add((PhysicalKey)((int)PhysicalKey.KeyA + i), 65 + i, ImGuiKey.A + i);
        }
        for (int i = 0; i < 10; i++)
        {
            Add((PhysicalKey)((int)PhysicalKey.Digit0 + i), 48 + i, ImGuiKey._0 + i);
            Add((PhysicalKey)((int)PhysicalKey.Numpad0 + i), 320 + i, ImGuiKey.Keypad0 + i);
        }
        for (int i = 0; i < 24; i++)
        {
            Add((PhysicalKey)((int)PhysicalKey.F1 + i), 290 + i, ImGuiKey.F1 + i);
        }
        Add(PhysicalKey.Space, 32, ImGuiKey.Space);
        Add(PhysicalKey.Quote, 39, ImGuiKey.Apostrophe);
        Add(PhysicalKey.Comma, 44, ImGuiKey.Comma);
        Add(PhysicalKey.Minus, 45, ImGuiKey.Minus);
        Add(PhysicalKey.Period, 46, ImGuiKey.Period);
        Add(PhysicalKey.Slash, 47, ImGuiKey.Slash);
        Add(PhysicalKey.Semicolon, 59, ImGuiKey.Semicolon);
        Add(PhysicalKey.Equal, 61, ImGuiKey.Equal);
        Add(PhysicalKey.BracketLeft, 91, ImGuiKey.LeftBracket);
        Add(PhysicalKey.Backslash, 92, ImGuiKey.Backslash);
        Add(PhysicalKey.BracketRight, 93, ImGuiKey.RightBracket);
        Add(PhysicalKey.Backquote, 96, ImGuiKey.GraveAccent);
        Add(PhysicalKey.IntlBackslash, 161, ImGuiKey.None);
        Add(PhysicalKey.Escape, 256, ImGuiKey.Escape);
        Add(PhysicalKey.Enter, 257, ImGuiKey.Enter);
        Add(PhysicalKey.Tab, 258, ImGuiKey.Tab);
        Add(PhysicalKey.Backspace, 259, ImGuiKey.Backspace);
        Add(PhysicalKey.Insert, 260, ImGuiKey.Insert);
        Add(PhysicalKey.Delete, 261, ImGuiKey.Delete);
        Add(PhysicalKey.ArrowRight, 262, ImGuiKey.RightArrow);
        Add(PhysicalKey.ArrowLeft, 263, ImGuiKey.LeftArrow);
        Add(PhysicalKey.ArrowDown, 264, ImGuiKey.DownArrow);
        Add(PhysicalKey.ArrowUp, 265, ImGuiKey.UpArrow);
        Add(PhysicalKey.PageUp, 266, ImGuiKey.PageUp);
        Add(PhysicalKey.PageDown, 267, ImGuiKey.PageDown);
        Add(PhysicalKey.Home, 268, ImGuiKey.Home);
        Add(PhysicalKey.End, 269, ImGuiKey.End);
        Add(PhysicalKey.CapsLock, 280, ImGuiKey.CapsLock);
        Add(PhysicalKey.ScrollLock, 281, ImGuiKey.ScrollLock);
        Add(PhysicalKey.NumLock, 282, ImGuiKey.NumLock);
        Add(PhysicalKey.PrintScreen, 283, ImGuiKey.PrintScreen);
        Add(PhysicalKey.Pause, 284, ImGuiKey.Pause);
        Add(PhysicalKey.NumpadDecimal, 330, ImGuiKey.KeypadDecimal);
        Add(PhysicalKey.NumpadDivide, 331, ImGuiKey.KeypadDivide);
        Add(PhysicalKey.NumpadMultiply, 332, ImGuiKey.KeypadMultiply);
        Add(PhysicalKey.NumpadSubtract, 333, ImGuiKey.KeypadSubtract);
        Add(PhysicalKey.NumpadAdd, 334, ImGuiKey.KeypadAdd);
        Add(PhysicalKey.NumpadEnter, 335, ImGuiKey.KeypadEnter);
        Add(PhysicalKey.NumpadEqual, 336, ImGuiKey.KeypadEqual);
        Add(PhysicalKey.ShiftLeft, 340, ImGuiKey.LeftShift);
        Add(PhysicalKey.ControlLeft, 341, ImGuiKey.LeftCtrl);
        Add(PhysicalKey.AltLeft, 342, ImGuiKey.LeftAlt);
        Add(PhysicalKey.MetaLeft, 343, ImGuiKey.LeftSuper);
        Add(PhysicalKey.ShiftRight, 344, ImGuiKey.RightShift);
        Add(PhysicalKey.ControlRight, 345, ImGuiKey.RightCtrl);
        Add(PhysicalKey.AltRight, 346, ImGuiKey.RightAlt);
        Add(PhysicalKey.MetaRight, 347, ImGuiKey.RightSuper);
        Add(PhysicalKey.ContextMenu, 348, ImGuiKey.Menu);
    }

    private static void Add(PhysicalKey key, int code, ImGuiKey imgui)
    {
        keys[key] = (code, imgui);
        byCode[code] = key;
    }

    // 0 for keys that can't be saved
    public static int Code(PhysicalKey key) => keys.TryGetValue(key, out var k) ? k.code : 0;

    public static ImGuiKey ImGui(PhysicalKey key) => keys.TryGetValue(key, out var k) ? k.imgui : ImGuiKey.None;

    public static string Name(int code)
    {
        if (code <= 0)
        {
            return "None";
        }
        if (!byCode.TryGetValue(code, out PhysicalKey key))
        {
            return "Key " + code;
        }
        string name = key.ToString();
        return name.StartsWith("Key") && name.Length == 4 ? name.Substring(3) : name.StartsWith("Digit") ? name.Substring(5) : name;
    }
}
