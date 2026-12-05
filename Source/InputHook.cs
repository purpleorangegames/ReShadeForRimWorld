using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using HarmonyLib;
using Waylith.Windowing;

namespace ReShadeForRimWorld;

// The game uses Dear ImGui only to draw, it never feeds it input. These patches on the game's window input bridge
// give ImGui the mouse and keyboard, and keep the game from seeing what the overlay used.
[HarmonyPatch]
public static class InputHook
{
    private const string Bridge = "RimWorldWaylith.WindowInputBridge";

    // the game's own scroll scale
    private static readonly double PixelsPerNotch = OperatingSystem.IsMacOS() ? 30 : 10;
    private static readonly double LinesPerNotch = OperatingSystem.IsMacOS() ? 3 : 1;

    private static bool OverlayWantsMouse => Overlay.Open && ImGui.GetIO().WantCaptureMouse;
    private static bool OverlayWantsKeyboard => Overlay.Open && (ImGui.GetIO().WantCaptureKeyboard || ImGui.GetIO().WantTextInput);

    // ImGui works in framebuffer pixels, the same as the event's physical position
    private static void MoveMouse(ScaledPoint position)
    {
        PixelPoint p = position.Physical;
        ImGui.GetIO().AddMousePosEvent((float)p.X, (float)p.Y);
    }

    [HarmonyPatch(Bridge, "OnPointerMoved"), HarmonyPostfix]
    public static void PointerMoved(in PointerEvent e)
    {
        if (e.Kind == PointerKind.Mouse || e.IsPrimary)
        {
            MoveMouse(e.Position);
        }
    }

    [HarmonyPatch(Bridge, "OnPointerPressed"), HarmonyPrefix]
    public static bool PointerPressed(in PointerEvent e) => Button(in e, true);

    [HarmonyPatch(Bridge, "OnPointerReleased"), HarmonyPrefix]
    public static bool PointerReleased(in PointerEvent e) => Button(in e, false);

    private static bool Button(in PointerEvent e, bool pressed)
    {
        if (!Overlay.Open || e.Button is not PointerButton button || button > PointerButton.Forward)
        {
            return true;
        }
        bool captured = OverlayWantsMouse;
        AddMods(e.Modifiers);
        MoveMouse(e.Position);
        ImGui.GetIO().AddMouseButtonEvent((int)button, pressed);
        // releases always reach the game so nothing stays held
        return !(captured && pressed);
    }

    [HarmonyPatch(Bridge, "OnScrolled"), HarmonyPrefix]
    public static bool Scrolled(in ScrollEvent e)
    {
        if (!Overlay.Open)
        {
            return true;
        }
        bool captured = OverlayWantsMouse;
        double notch = e.Delta.Unit == ScrollUnit.Lines ? LinesPerNotch : PixelsPerNotch;
        ImGui.GetIO().AddMouseWheelEvent((float)(e.Delta.X / notch), (float)(e.Delta.Y / notch));
        return !captured;
    }

    [HarmonyPatch(Bridge, "OnKeyDown"), HarmonyPrefix]
    public static bool KeyDown(in KeyEvent e, ref bool __result)
    {
        if (Key(e.Physical, true, e.IsRepeat, e.Modifiers))
        {
            return true;
        }
        __result = true;
        return false;
    }

    [HarmonyPatch(Bridge, "OnKeyUp"), HarmonyPrefix]
    public static bool KeyUp(in KeyEvent e, ref bool __result)
    {
        if (Key(e.Physical, false, false, e.Modifiers))
        {
            return true;
        }
        __result = true;
        return false;
    }

    // true when the game should get the key too
    private static bool Key(PhysicalKey key, bool down, bool repeat, Modifiers mods)
    {
        Runtime rt = ReShadeMod.Runtime;
        if (rt == null)
        {
            return true;
        }
        Settings s = rt.Settings;
        int code = KeyCodes.Code(key);
        bool press = down && !repeat;
        if (Overlay.WaitingForKey != 0 && press && code != 0)
        {
            if (key != PhysicalKey.Escape)
            {
                if (Overlay.WaitingForKey == 1)
                {
                    s.OverlayKey = code;
                }
                else
                {
                    s.ScreenshotKey = code;
                }
                s.Save();
            }
            Overlay.WaitingForKey = 0;
            return false;
        }
        if (code != 0 && code == s.OverlayKey && !OverlayWantsTextOnly())
        {
            if (press)
            {
                Overlay.Open = !Overlay.Open;
            }
            return false;
        }
        if (code != 0 && code == s.ScreenshotKey && !OverlayWantsTextOnly())
        {
            if (press)
            {
                ReShadeMod.TakeScreenshot();
            }
            return false;
        }
        if (!Overlay.Open)
        {
            return true;
        }
        bool captured = OverlayWantsKeyboard;
        ImGuiKey k = KeyCodes.ImGui(key);
        AddMods(mods);
        if (k != ImGuiKey.None)
        {
            ImGui.GetIO().AddKeyEvent(k, down);
        }
        return !(captured && down);
    }

    // while typing in a text box, the overlay and screenshot keys are just keys
    private static bool OverlayWantsTextOnly() => Overlay.Open && ImGui.GetIO().WantTextInput;

    [HarmonyPatch(Bridge, "OnTextInput"), HarmonyPrefix]
    public static bool TextInput(in TextInputEvent e)
    {
        if (!Overlay.Open)
        {
            return true;
        }
        bool captured = OverlayWantsKeyboard;
        foreach (Rune r in e.Text.EnumerateRunes())
        {
            ImGui.GetIO().AddInputCharacter((uint)r.Value);
        }
        return !captured;
    }

    // draws the overlay into the game's ImGui frame, right before it is rendered
    [HarmonyPatch("RimWorldWaylith.Imgui.ImGuiHost", "EndFrame"), HarmonyPrefix]
    public static void EndFrame()
    {
        try
        {
            EnsureClipboard();
            Overlay.Draw();
        }
        catch (Exception e)
        {
            ReShadeMod.Runtime?.Feature.Say("[ReShade] overlay error: " + e);
            Overlay.Open = false;
        }
    }

    private static void AddMods(Modifiers mods)
    {
        var io = ImGui.GetIO();
        io.AddKeyEvent(ImGuiKey.Mod_Ctrl, (mods & Modifiers.Control) != 0);
        io.AddKeyEvent(ImGuiKey.Mod_Shift, (mods & Modifiers.Shift) != 0);
        io.AddKeyEvent(ImGuiKey.Mod_Alt, (mods & Modifiers.Alt) != 0);
        io.AddKeyEvent(ImGuiKey.Mod_Super, (mods & Modifiers.Super) != 0);
    }

    // copy and paste in text boxes go through the game's clipboard support
    private static bool clipboardSet;
    private static byte[] clipboardText = new byte[1];
    private static GCHandle clipboardHandle;

    private static unsafe void EnsureClipboard()
    {
        if (clipboardSet)
        {
            return;
        }
        clipboardSet = true;
        ImGuiPlatformIOPtr pio = ImGui.GetPlatformIO();
        if (pio.Platform_GetClipboardTextFn == 0)
        {
            pio.Platform_GetClipboardTextFn = (nint)(delegate* unmanaged[Cdecl]<nint, byte*>)&GetClipboard;
        }
        if (pio.Platform_SetClipboardTextFn == 0)
        {
            pio.Platform_SetClipboardTextFn = (nint)(delegate* unmanaged[Cdecl]<nint, byte*, void>)&SetClipboard;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static unsafe byte* GetClipboard(nint ctx)
    {
        string text = UnityEngine.GUIUtility.systemCopyBuffer ?? "";
        if (clipboardHandle.IsAllocated)
        {
            clipboardHandle.Free();
        }
        clipboardText = Encoding.UTF8.GetBytes(text + "\0");
        clipboardHandle = GCHandle.Alloc(clipboardText, GCHandleType.Pinned);
        return (byte*)clipboardHandle.AddrOfPinnedObject();
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static unsafe void SetClipboard(nint ctx, byte* text)
    {
        UnityEngine.GUIUtility.systemCopyBuffer = Marshal.PtrToStringUTF8((nint)text) ?? "";
    }
}
