// Validates and hardens the chosen Windows installation directory.
// Allows any local fixed NTFS/ReFS drive (including secondary data drives like D:\ or E:\
// whose root ACL grants Authenticated Users Modify) while blocking symlinks/junctions,
// non-empty user folders, temp/system paths, and locking down the leaf YoriDesk folder ACL.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Text;
using Microsoft.Win32;

internal static class InstallFolder {
    const string StateKey = @"SOFTWARE\YoriDesk\InstallState\YoriDesk";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern uint QueryDosDevice(string drive, StringBuilder target, int capacity);

    static DirectorySecurity NewPermissions(bool includeOwner) {
        var acl = new DirectorySecurity();
        string sddl = includeOwner
            ? "O:BAD:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;GRGX;;;BU)"
            : "D:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;GRGX;;;BU)";
        acl.SetSecurityDescriptorSddlForm(sddl);
        return acl;
    }

    static bool IsUnderPath(string candidate, string root) {
        if (string.IsNullOrEmpty(root)) return false;
        string normRoot = Path.GetFullPath(root).TrimEnd('\\');
        string normCand = Path.GetFullPath(candidate).TrimEnd('\\');
        return string.Equals(normCand, normRoot, StringComparison.OrdinalIgnoreCase) ||
               normCand.StartsWith(normRoot + "\\", StringComparison.OrdinalIgnoreCase);
    }

    static void RejectReparsePoints(DirectoryInfo destination) {
        var chain = new Stack<DirectoryInfo>();
        for (var dir = destination; dir != null; dir = dir.Parent) chain.Push(dir);
        foreach (var dir in chain) {
            if (!dir.Exists) continue;
            if ((File.GetAttributes(dir.FullName) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Choose a directory without junctions or symbolic links.");
        }
    }

    internal static string RegisteredFolder() {
        using (var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
        using (var key = machine.OpenSubKey(StateKey))
            return key == null ? null : key.GetValue("InstallLocation") as string;
    }

    internal static void Check(string path, string registered, bool create) {
        if (string.IsNullOrWhiteSpace(path))
            throw new IOException("Choose an absolute local folder.");
        // Normalize optional trailing "\." or "\".
        path = path.Trim();
        if (path.EndsWith(@"\.", StringComparison.Ordinal)) path = path.Substring(0, path.Length - 1);
        path = path.TrimEnd('\\');
        if (path.Length < 4 || !char.IsLetter(path[0]) || path[1] != ':' || path[2] != '\\' ||
            path.IndexOfAny(new[] { '"', '*', '?', '<', '>', '|', '/' }) >= 0 ||
            path.Substring(2).Contains(":") ||
            !String.Equals(Path.GetFullPath(path), path, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose an absolute local folder.");

        string windowsDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        if (IsUnderPath(path, windowsDir) || IsUnderPath(path, Path.GetTempPath()))
            throw new IOException("Do not install inside the Windows or Temp directory.");

        var destination = new DirectoryInfo(path);
        var drive = new DriveInfo(destination.Root.FullName);
        var device = new StringBuilder(1024);
        if (!drive.IsReady || drive.DriveType != DriveType.Fixed)
            throw new IOException("Choose a local fixed NTFS drive.");
        bool supportedFs = string.Equals(drive.DriveFormat, "NTFS", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(drive.DriveFormat, "ReFS", StringComparison.OrdinalIgnoreCase);
        if (!supportedFs ||
            QueryDosDevice(drive.Name.Substring(0, 2), device, device.Capacity) == 0 ||
            !device.ToString().StartsWith(@"\Device\", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose a local fixed NTFS drive.");

        var chain = new Stack<DirectoryInfo>();
        for (var dir = destination; dir != null; dir = dir.Parent) chain.Push(dir);
        foreach (var dir in chain) {
            if (File.Exists(dir.FullName))
                throw new IOException("A file already uses this path.");
        }
        RejectReparsePoints(destination);

        bool isRegistered = !string.IsNullOrEmpty(registered) &&
            String.Equals(path, registered.Trim().TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        bool isExistingYoriDir = destination.Exists && (
            File.Exists(Path.Combine(path, "YoriDesk.exe")) ||
            File.Exists(Path.Combine(path, "ReachRemote.exe")));

        if (destination.Exists && !isRegistered && !isExistingYoriDir &&
            destination.EnumerateFileSystemInfos().Any())
            throw new IOException("Choose a new or empty application directory.");

        if (!create) return;

        if (!destination.Exists) {
            Directory.CreateDirectory(path);
            destination = new DirectoryInfo(path);
        }
        RejectReparsePoints(destination);

        // Lock down the leaf YoriDesk folder so non-admin users cannot tamper with service binaries,
        // even when installed on a secondary data drive (D:\, E:\) whose root allows Authenticated Users Modify.
        try {
            destination.SetAccessControl(NewPermissions(true));
        } catch {
            try { destination.SetAccessControl(NewPermissions(false)); } catch { }
        }
    }
}
