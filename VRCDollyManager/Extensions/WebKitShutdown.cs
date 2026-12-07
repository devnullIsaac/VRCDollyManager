using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Serilog;

namespace VRCDollyManager.Extensions;

/// <summary>
/// WebKitGTK keeps its default web context (and its web/network processes) alive for the
/// lifetime of the process. When glibc's exit handlers later finalize it, WebKit asserts
/// and the process aborts. Stopping the context's processes tears down the web/network
/// processes, and HardExit bypasses the glibc atexit handlers that finalize the context.
/// </summary>
public static class WebKitShutdown
{
    public static void StopWebKitProcesses()
    {
        try
        {
            var context = WebKitWebContextGetDefault();
            if (context != IntPtr.Zero)
                WebKitWebContextStopProcesses(context);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Stopping WebKit processes failed");
        }
    }

    /// <summary>Terminates immediately, skipping atexit handlers (GLib/WebKit teardown asserts there).</summary>
    public static void HardExit(int code)
    {
        _exit(code);
    }

    [SupportedOSPlatform("linux")]
    [DllImport("libc", EntryPoint = "_exit", SetLastError = true)]
    private static extern void _exit(int status);

    [SupportedOSPlatform("linux")]
    [DllImport("libwebkit2gtk-4.1.so.0", EntryPoint = "webkit_web_context_get_default")]
    private static extern IntPtr WebKitWebContextGetDefault();

    [SupportedOSPlatform("linux")]
    [DllImport("libwebkit2gtk-4.1.so.0", EntryPoint = "webkit_web_context_stop_processes")]
    private static extern void WebKitWebContextStopProcesses(IntPtr context);
}
