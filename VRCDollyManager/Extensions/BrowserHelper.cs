using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace VRCDollyManager.Extensions;

public static class BrowserHelper
{
    /// <summary>
    /// Opens the specified URL in the default web browser.
    /// </summary>
    /// <param name="url">The URL to open.</param>
    public static void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("URL cannot be null or empty.", nameof(url));

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error opening URL: {ex.Message}");
        }
    }

    public static void CopyToClipboard(string fileName, string jsonContent)
    {
        if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(jsonContent))
            throw new ArgumentNullException("File name or content cannot be null or empty.");

        // Define the path to the VRChat folder (Proton prefix-aware on Linux)
        string vrChatPath = DollyManagerFilePaths.GetVRChatFolder();

        // Ensure the VRChat directory exists
        if (!Directory.Exists(vrChatPath))
        {
            Directory.CreateDirectory(vrChatPath);
        }

        // Full file path within the VRChat directory
        string filePath = Path.Combine(vrChatPath, fileName);

        // Write the JSON content to the file (overwrite if it exists)
        File.WriteAllText(filePath, jsonContent);

        // Place the file on the clipboard as a file-drop, where supported.
        // (On Linux, clipboard file drops require XDND and are not portable; the file is saved for manual picking.)
        var copied = OperatingSystem.IsWindows() && SetClipboardFileDropList(filePath);

        Console.WriteLine($"File saved to {filePath}" + (copied ? " and copied to clipboard." : "."));
    }

    /// <summary>
    /// Puts a single file on the Windows clipboard as CF_HDROP
    /// (the equivalent of WinForms Clipboard.SetFileDropList).
    /// </summary>
    private static bool SetClipboardFileDropList(string path)
    {
        const uint CF_HDROP = 15;
        const uint GMEM_MOVEABLE = 0x0002;
        const int DropFilesHeaderSize = 20; // pFiles(4) + pt.x(4) + pt.y(4) + fNC(4) + fWide(4)

        var paths = path + "\0\0"; // Double-null terminated UTF-16 list
        var payload = Encoding.Unicode.GetBytes(paths);
        var hMem = GlobalAlloc(GMEM_MOVEABLE, (UIntPtr)(DropFilesHeaderSize + payload.Length));
        if (hMem == IntPtr.Zero)
            return false;

        var p = GlobalLock(hMem);
        if (p == IntPtr.Zero)
        {
            GlobalFree(hMem);
            return false;
        }

        Marshal.WriteInt32(p, 0, DropFilesHeaderSize); // pFiles: offset of the file list
        Marshal.WriteInt32(p, 12, 0);                  // fNC
        Marshal.WriteInt32(p, 16, 1);                  // fWide = TRUE (Unicode)
        Marshal.Copy(payload, 0, p + DropFilesHeaderSize, payload.Length);
        GlobalUnlock(hMem);

        if (!OpenClipboard(IntPtr.Zero))
        {
            GlobalFree(hMem);
            return false;
        }

        try
        {
            EmptyClipboard();
            // On success the clipboard owns the memory; free it only on failure.
            return SetClipboardData(CF_HDROP, hMem) != IntPtr.Zero;
        }
        finally
        {
            CloseClipboard();
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(IntPtr hWndNewOwner);

    [DllImport("user32.dll")]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

    [DllImport("user32.dll")]
    private static extern bool CloseClipboard();

    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalLock(IntPtr hMem);

    [DllImport("kernel32.dll")]
    private static extern bool GlobalUnlock(IntPtr hMem);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalFree(IntPtr hMem);
}
