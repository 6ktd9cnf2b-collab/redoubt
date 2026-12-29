using Godot;
using System;
using System.Runtime.InteropServices;

public partial class Lobby
{
    private bool? requestedFullscreen;
    private Vector2I? requestedWindowSize;
    private ulong displayDeadline, retryDisplayAt;
    private ulong startupUntil;

    internal static bool IsFullscreen(Window window) =>
        window.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint="sel_registerName")]
    private static extern nint RegisterSelector(string name);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint="objc_msgSend")]
    private static extern void SendWindowAction(nint window, nint selector, nint sender);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint="objc_msgSend")]
    private static extern nuint ReadWindowProperty(nint window, nint selector);

    private static bool NativeFullscreen(nint handle) =>
        (ReadWindowProperty(handle, RegisterSelector("styleMask")) & (1u << 14)) != 0; // NSWindowStyleMaskFullScreen

    private static nint NativeWindow(Window window) =>
        !OperatingSystem.IsMacOS() || DisplayServer.GetName()=="headless" ? 0 :
        (nint)DisplayServer.WindowGetNativeHandle(DisplayServer.HandleType.WindowHandle, window.GetWindowId());

    private static bool NativeOrReportedFullscreen(Window window)
    {
        var handle=NativeWindow(window);
        return handle==0 ? IsFullscreen(window) : NativeFullscreen(handle);
    }

    private void WatchStartup(Window window)
    {
        if (!IsFullscreen(window) || NativeWindow(window)==0) return;
        // The project can ask for fullscreen before AppKit shows the window.
        // On launch Godot already reports Fullscreen, even if AppKit ignored it.
        startupUntil=Time.GetTicksMsec()+1000;
        window.TitlebarChanged += () => startupUntil=0;
        RequestDisplay(true);
    }

    private void RequestDisplay(bool fullscreen, Vector2I? size=null)
    {
        requestedFullscreen=fullscreen;
        requestedWindowSize=size;
        displayDeadline=Time.GetTicksMsec()+4000;
    }

    private void AdvanceDisplay()
    {
        if (requestedFullscreen is not bool target) return;
        var window=GetWindow();
        ulong now=Time.GetTicksMsec();
        var handle=NativeWindow(window);
        bool fullscreen=IsFullscreen(window);
        if (now>=displayDeadline)
        {
            GD.PushWarning($"Fensterwechsel nicht bestätigt. Aktueller Modus {window.Mode} {window.Size}.");
            requestedWindowSize=null;
        }
        else if (handle!=0)
        {
            // AppKit changes styleMask at the beginning of a transition.
            // With toggleFullScreen: Godot updates Mode only at its end.
            // Assigning Window.Mode here would publish the result too early.
            bool native=NativeFullscreen(handle);
            if (now<startupUntil) return;
            // Only the initial request uses Godot's optimistic Mode. Recover
            // a missed launch before applying any queued reverse request.
            bool missedStartup=startupUntil!=0 && fullscreen && !native;
            if (native!=fullscreen && !missedStartup) return;
            if (native!=target || missedStartup)
            {
                if (now<retryDisplayAt) return;
                startupUntil=missedStartup ? now+1000 : 0;
                retryDisplayAt=now+250;
                SendWindowAction(handle,RegisterSelector("toggleFullScreen:"),0);
                return;
            }
        }
        else if (fullscreen!=target)
        {
            window.Mode=target ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
            return;
        }

        startupUntil=0;
        requestedFullscreen=null;
        retryDisplayAt=0;
        if (!target && requestedWindowSize is Vector2I size)
        {
            if (window.Mode==Window.ModeEnum.Maximized) window.Mode=Window.ModeEnum.Windowed;
            window.Size=size;
            window.MoveToCenter();
        }
        requestedWindowSize=null;
        RefreshModes();
    }
}
