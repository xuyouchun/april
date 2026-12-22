/*
 *  April.Ide.Core.dll
 *
 *  FileActions: what the menus do with the file of a document: show it in the file manager of the system, copy its path.
 */

using System;
using System.Forms.Platform;
using April.DevTools.Processes;

public static class FileActions
{
    private static bool IsWindows => System.IO.Path.DirectorySeparatorChar == '\\';

    // The full path as the system writes it (the IDE keeps "/").
    public static string NativePath(string path)
    {
        string full = System.IO.Path.GetFullPath(path);
        return IsWindows ? full.Replace('/', '\\') : full;
    }

    // Puts the path of the file on the clipboard.
    public static void CopyPath(string path)
    {
        Host.SetClipboardText(NativePath(path));
        IdeLog.Write("path copied: " + NativePath(path));
    }

    // Shows the folder of the file in the file manager of the system, with the file selected (where the system can).
    public static void Reveal(string path)
    {
        string full = NativePath(path);
        System.Diagnostics.ProcessStartInfo info = IsWindows
            ? new System.Diagnostics.ProcessStartInfo("explorer.exe", "/select,\"" + full + "\"")
            : new System.Diagnostics.ProcessStartInfo("xdg-open", "\"" + System.IO.Path.GetDirectoryName(full) + "\"");
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        IdeLog.Write("reveal: " + info.FileName + " " + info.Arguments);

        try
        {
            System.Diagnostics.Process.Start(info);
        }
        catch (Exception e)
        {
            IdeLog.Write("reveal failed", e);
        }
    }
}
