// Used by the directory page for feedback, and again by the elevated MSI before writing service binaries.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

internal static class InstallFolder {
    const string StateKey = @"SOFTWARE\ReachRemote\InstallState\ReachRemote";
    const string Admins = "S-1-5-32-544";
    const string SystemAccount = "S-1-5-18";
    const string TrustedInstaller = "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern uint QueryDosDevice(string drive, StringBuilder target, int capacity);

    static bool Trusted(string sid) {
        return sid == Admins || sid == SystemAccount || sid == TrustedInstaller;
    }

    static DirectorySecurity NewPermissions() {
        var acl = new DirectorySecurity();
        acl.SetSecurityDescriptorSddlForm("O:BAD:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;GRGX;;;BU)");
        return acl;
    }

    static void CheckPermissions(DirectoryInfo dir, bool leaf) {
        if ((File.GetAttributes(dir.FullName) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Choose a directory without junctions or symbolic links.");
        DirectorySecurity acl = dir.GetAccessControl();
        var descriptor = new RawSecurityDescriptor(acl.GetSecurityDescriptorBinaryForm(), 0);
        if (descriptor.DiscretionaryAcl == null || !Trusted(acl.GetOwner(typeof(SecurityIdentifier)).Value))
            throw new IOException("Choose a directory managed by Windows or Administrators.");

        var forbidden = FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership |
                        FileSystemRights.DeleteSubdirectoriesAndFiles;
        if (dir.Parent != null) forbidden |= FileSystemRights.Delete | FileSystemRights.WriteAttributes;
        if (leaf) forbidden |= FileSystemRights.Write;
        foreach (FileSystemAccessRule rule in acl.GetAccessRules(true, true, typeof(SecurityIdentifier))) {
            if (rule.AccessControlType != AccessControlType.Allow || Trusted(rule.IdentityReference.Value))
                continue;
            if ((rule.PropagationFlags & PropagationFlags.InheritOnly) != 0) {
                if (!leaf || rule.IdentityReference.Value == "S-1-3-0") continue;
            }
            const int genericAllOrWrite = 0x10000000 | 0x40000000;
            if ((rule.FileSystemRights & forbidden) != 0 || ((int)rule.FileSystemRights & genericAllOrWrite) != 0)
                throw new IOException("Choose a directory where other users cannot replace the installed program.");
        }
    }

    static string RegisteredFolder() {
        using (var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
        using (var key = machine.OpenSubKey(StateKey))
            return key == null ? null : key.GetValue("InstallLocation") as string;
    }

    static void Check(string path, string registered, bool create) {
        // MSI directory properties end in a backslash. The caller appends a dot inside the quotes.
        if (path.EndsWith(@"\.", StringComparison.Ordinal)) path = path.Substring(0, path.Length - 1);
        path = path.TrimEnd('\\');
        if (path.Length < 4 || path[1] != ':' || path[2] != '\\' ||
            path.IndexOfAny(new[] {'"', '*', '?', '<', '>', '|', '/'}) >= 0 ||
            path.Substring(2).Contains(":") || !String.Equals(Path.GetFullPath(path), path, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose an absolute local folder.");
        var destination = new DirectoryInfo(path);
        var drive = new DriveInfo(destination.Root.FullName);
        var device = new StringBuilder(1024);
        if (drive.DriveType != DriveType.Fixed || drive.DriveFormat != "NTFS" ||
            QueryDosDevice(drive.Name.Substring(0, 2), device, device.Capacity) == 0 ||
            !device.ToString().StartsWith(@"\Device\", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose a local fixed NTFS drive.");
        var chain = new Stack<DirectoryInfo>();
        for (var dir = destination; dir != null; dir = dir.Parent) chain.Push(dir);
        foreach (var dir in chain) {
            if (!dir.Exists) {
                if (File.Exists(dir.FullName)) throw new IOException("A file already uses this path.");
                if (!create) continue;
                dir.Create(NewPermissions());
            }
            bool leaf = String.Equals(dir.FullName, destination.FullName, StringComparison.OrdinalIgnoreCase);
            CheckPermissions(dir, leaf);
            if (leaf && !String.Equals(path, (registered ?? "").TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) &&
                dir.EnumerateFileSystemInfos().Any())
                throw new IOException("Choose an empty application directory.");
        }
    }

    static int Main(string[] args) {
        try {
            if (args.Length == 2 && args[0] == "check") Check(args[1], RegisteredFolder(), false);
            else if (args.Length == 3 && args[0] == "prepare")
                Check(args[1], args[2].Substring(0, args[2].Length - 1), true);
            else return 2;
            return 0;
        } catch (Exception e) {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
    }
}
