// SHVLCHCK_SNDTRKEDTR
// Copyright 2026 A Pretty Cool Program: https://github.com/APrettyCoolProgram
// Distributed under the Apache 2.0 License: https://www.apache.org/licenses/LICENSE-2.0

using System.Diagnostics;
using System.Text;

namespace SHVLCHCK.Soundtrack.Editor;

/// <summary>What came back from a file dialog.</summary>
/// <param name="Path">The chosen file, or null when the dialog was cancelled or could not open.</param>
/// <param name="Error">Why no dialog could open, or null when it opened (even if it was cancelled).</param>
internal sealed record DialogResult(string? Path, string? Error = null)
{
    /// <summary>True when the user closed the dialog without choosing a file.</summary>
    public bool Cancelled => Path is null && Error is null;
}

/// <summary>
/// The operating system's own open and save dialogs. The interface has none, and a native dialog needs no extra package:
/// macOS asks AppleScript, Windows asks PowerShell, and Linux asks zenity or kdialog. A dialog blocks until it
/// closes, so call these off the UI thread.
/// </summary>
internal static class FileDialogs
{
    /// <summary>Asks where to save a file.</summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="folder">The folder to start in. A folder that does not exist is ignored.</param>
    /// <param name="fileName">The suggested file name, with its extension.</param>
    /// <param name="extension">The extension to offer, with its dot, such as ".SHVLCHCK_SNDTRK_project".</param>
    /// <param name="kind">What the extension means, such as "Soundtrack project".</param>
    public static DialogResult Save(string title, string folder, string fileName, string extension, string kind) =>
        Run(new Request(true, title, folder, fileName, extension, kind));

    /// <summary>Asks which file to open.</summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="folder">The folder to start in. A folder that does not exist is ignored.</param>
    /// <param name="extension">The extension to offer, with its dot, such as ".SHVLCHCK_SNDTRK_project".</param>
    /// <param name="kind">What the extension means, such as "Soundtrack project".</param>
    /// <param name="alsoExtension">Another extension to show, such as one an older version used, or empty.</param>
    public static DialogResult Open(string title, string folder, string extension, string kind, string alsoExtension = "") =>
        Run(new Request(false, title, folder, "", extension, kind, Also: alsoExtension));

    /// <summary>Asks which folder to use.</summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="folder">The folder to start in. A folder that does not exist is ignored.</param>
    public static DialogResult PickFolder(string title, string folder) =>
        Run(new Request(false, title, folder, "", "", "", IsFolder: true));

    private sealed record Request(
        bool Save, string Title, string Folder, string FileName, string Extension, string Kind, bool IsFolder = false, string Also = "")
    {
        public string StartFolder => Directory.Exists(Folder)
            ? Folder
            : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        public string Bare => Extension.TrimStart('.');

        public string AlsoBare => Also.Length == 0 ? Bare : Also.TrimStart('.');
    }

    private static DialogResult Run(Request request)
    {
        try
        {
            if (OperatingSystem.IsMacOS()) return Mac(request);
            if (OperatingSystem.IsWindows()) return Windows(request);
            return Linux(request);
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return new DialogResult(null, $"No file dialog could open: {e.Message}");
        }
    }

    // The values travel as arguments or environment variables and never as script text, so no file name can
    // change what a script does.
    private static DialogResult Mac(Request request)
    {
        const string Save = """
            on run argv
              set picked to choose file name with prompt (item 1 of argv) default name (item 2 of argv) default location ((POSIX file (item 3 of argv)) as alias)
              return POSIX path of picked
            end run
            """;
        const string Open = """
            on run argv
              set picked to choose file with prompt (item 1 of argv) of type {item 2 of argv, item 4 of argv} default location ((POSIX file (item 3 of argv)) as alias)
              return POSIX path of picked
            end run
            """;
        const string Folder = """
            on run argv
              set picked to choose folder with prompt (item 1 of argv) default location ((POSIX file (item 3 of argv)) as alias)
              return POSIX path of picked
            end run
            """;
        var info = Start("osascript");
        info.ArgumentList.Add("-e");
        info.ArgumentList.Add(request.IsFolder ? Folder : request.Save ? Save : Open);
        info.ArgumentList.Add(request.Title);
        info.ArgumentList.Add(request.Save ? request.FileName : request.Bare);
        info.ArgumentList.Add(request.StartFolder);
        info.ArgumentList.Add(request.AlsoBare);
        return Finish(info, request, cancelledExit: 1);
    }

    private static DialogResult Windows(Request request)
    {
        const string Script = """
            Add-Type -AssemblyName System.Windows.Forms
            [Console]::OutputEncoding = [System.Text.Encoding]::UTF8
            if ($env:SHVL_FOLDER_MODE -eq '1') {
              $dialog = New-Object System.Windows.Forms.FolderBrowserDialog
              $dialog.Description = $env:SHVL_TITLE
              $dialog.SelectedPath = $env:SHVL_FOLDER
              if ($dialog.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) { [Console]::Out.Write($dialog.SelectedPath) }
              exit
            }
            if ($env:SHVL_SAVE -eq '1') {
              $dialog = New-Object System.Windows.Forms.SaveFileDialog
              $dialog.FileName = $env:SHVL_NAME
              $dialog.OverwritePrompt = $true
            } else {
              $dialog = New-Object System.Windows.Forms.OpenFileDialog
              $dialog.CheckFileExists = $true
            }
            $dialog.Title = $env:SHVL_TITLE
            $dialog.InitialDirectory = $env:SHVL_FOLDER
            $dialog.DefaultExt = $env:SHVL_EXT
            $patterns = '*.' + $env:SHVL_EXT
            if ($env:SHVL_ALSO -ne $env:SHVL_EXT) { $patterns = $patterns + ';*.' + $env:SHVL_ALSO }
            $dialog.Filter = $env:SHVL_KIND + ' (' + $patterns + ')|' + $patterns + '|All files (*.*)|*.*'
            if ($dialog.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) { [Console]::Out.Write($dialog.FileName) }
            """;
        var info = Start("powershell");
        foreach (var argument in (string[])["-NoProfile", "-NonInteractive", "-STA", "-EncodedCommand",
            Convert.ToBase64String(Encoding.Unicode.GetBytes(Script))])
            info.ArgumentList.Add(argument);
        info.StandardOutputEncoding = Encoding.UTF8;
        info.Environment["SHVL_SAVE"] = request.Save ? "1" : "0";
        info.Environment["SHVL_FOLDER_MODE"] = request.IsFolder ? "1" : "0";
        info.Environment["SHVL_TITLE"] = request.Title;
        info.Environment["SHVL_FOLDER"] = request.StartFolder;
        info.Environment["SHVL_NAME"] = request.FileName;
        info.Environment["SHVL_EXT"] = request.Bare;
        info.Environment["SHVL_KIND"] = request.Kind;
        info.Environment["SHVL_ALSO"] = request.AlsoBare;
        return Finish(info, request, cancelledExit: null);
    }

    private static DialogResult Linux(Request request)
    {
        var start = Path.Combine(request.StartFolder, request.Save ? request.FileName : "");
        var zenity = Start("zenity");
        foreach (var argument in (string[])["--file-selection", $"--title={request.Title}", $"--filename={start}",
            .. request.IsFolder ? (string[])["--directory"]
                : [$"--file-filter={request.Kind} | *{request.Extension}{(request.Also.Length == 0 ? "" : $" *{request.Also}")}", "--file-filter=All files | *"]])
            zenity.ArgumentList.Add(argument);
        if (request.Save)
        {
            zenity.ArgumentList.Add("--save");
            zenity.ArgumentList.Add("--confirm-overwrite");
        }

        try
        {
            return Finish(zenity, request, cancelledExit: 1);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // Zenity is not installed. KDE has its own.
        }

        var kdialog = Start("kdialog");
        kdialog.ArgumentList.Add(request.IsFolder ? "--getexistingdirectory" : request.Save ? "--getsavefilename" : "--getopenfilename");
        kdialog.ArgumentList.Add(start);
        if (!request.IsFolder) kdialog.ArgumentList.Add($"*{request.Extension}{(request.Also.Length == 0 ? "" : $" *{request.Also}")}|{request.Kind}");
        kdialog.ArgumentList.Add("--title");
        kdialog.ArgumentList.Add(request.Title);
        return Finish(kdialog, request, cancelledExit: 1);
    }

    private static ProcessStartInfo Start(string program) => new(program)
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true,
    };

    private static DialogResult Finish(ProcessStartInfo info, Request request, int? cancelledExit)
    {
        using var process = Process.Start(info) ?? throw new InvalidOperationException($"{info.FileName} did not start.");
        var errors = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd().Trim('\r', '\n');
        process.WaitForExit();

        if (process.ExitCode != 0 && process.ExitCode != cancelledExit)
            return new DialogResult(null, $"The file dialog failed: {errors.Result.Trim()}");
        if (output.Length == 0 || process.ExitCode != 0) return new DialogResult(null);

        // Some dialogs leave off the extension that the file should have.
        var path = request.Save && Path.GetExtension(output).Length == 0 ? output + request.Extension : output;
        return new DialogResult(path);
    }
}
