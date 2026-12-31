using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32.SafeHandles;

// One new private directory and one new file. Pin directory names, check
// volume/file IDs across the writer-to-reader handoff, and delete by handle.
internal sealed class RepairFile : IDisposable
{
    const uint ReadAttributes = 0x80, DeleteAccess = 0x10000, NoFollow = 0x00200000, DirectoryFlag = 0x02000000;
    readonly List<SafeFileHandle> parents = new List<SafeFileHandle>();
    readonly string directory;
    readonly string file;
    Identity? ownDirectory, ownFile;
    internal bool Cleaned { get; private set; }

    [StructLayout(LayoutKind.Sequential)]
    struct FileData
    {
        internal FileAttributes Attributes;
        internal System.Runtime.InteropServices.ComTypes.FILETIME Created, Accessed, Changed;
        internal uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
    }

    struct Identity
    {
        internal uint Volume, High, Low;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SecurityAttributes
    {
        internal uint Size;
        internal IntPtr Descriptor;
        internal int Inherit;
    }

    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern bool CreateDirectoryW(string path, ref SecurityAttributes security);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern SafeFileHandle CreateFileW(string path, uint access, FileShare sharing, IntPtr security,
        FileMode mode, uint flags, IntPtr template);
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool GetFileInformationByHandle(SafeFileHandle file, out FileData status);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern uint GetFinalPathNameByHandleW(SafeFileHandle file, StringBuilder buffer, uint size, uint flags);
    [DllImport("kernel32.dll", ExactSpelling=true)]
    static extern bool SetFileInformationByHandle(SafeFileHandle file, int kind, ref int disposition, uint size);

    static Identity Inspect(SafeFileHandle handle, string path, bool folder)
    {
        FileData data;
        var actual = new StringBuilder(512);
        uint length = GetFinalPathNameByHandleW(handle, actual, (uint)actual.Capacity, 0);
        if (length == 0 || length >= actual.Capacity ||
            !actual.ToString().Equals(@"\\?\" + path, StringComparison.OrdinalIgnoreCase) ||
            !GetFileInformationByHandle(handle, out data) || data.Attributes.HasFlag(FileAttributes.ReparsePoint) ||
            data.Attributes.HasFlag(FileAttributes.Directory) != folder || (!folder && data.Links != 1))
            throw new RepairError("临时路径或文件身份无法确认。");
        return new Identity { Volume = data.Volume, High = data.IndexHigh, Low = data.IndexLow };
    }

    // CreateDirectoryW returns failure if anything already exists under this
    // name. Install the protected DACL atomically, never on a reused directory.
    static void CreatePrivate(string path)
    {
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(true, false);
        using (var user = WindowsIdentity.GetCurrent())
        {
            security.SetOwner(user.User);
            foreach (var sid in new[] { user.User, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                                       new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null) })
                security.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        }
        var pin = GCHandle.Alloc(security.GetSecurityDescriptorBinaryForm(), GCHandleType.Pinned);
        try
        {
            var attributes = new SecurityAttributes { Size = (uint)Marshal.SizeOf<SecurityAttributes>(), Descriptor = pin.AddrOfPinnedObject() };
            if (!CreateDirectoryW(path, ref attributes)) throw new RepairError("未能创建专用临时目录。");
        }
        finally { pin.Free(); }
    }

    Identity Pin(string path)
    {
        // Attribute-only opens do not participate in Windows share checks.
        // Include FILE_TRAVERSE so an ancestor cannot be renamed underneath us.
        var handle = CreateFileW(path, ReadAttributes | 0x20, FileShare.ReadWrite, IntPtr.Zero,
            FileMode.Open, NoFollow | DirectoryFlag, IntPtr.Zero);
        parents.Add(handle);
        if (handle.IsInvalid) throw new RepairError("临时目录不可访问。");
        return Inspect(handle, path, true);
    }

    internal RepairFile(string local)
    {
        if (String.IsNullOrWhiteSpace(local) || local.StartsWith(@"\\") || !Path.IsPathRooted(local) ||
            new DriveInfo(Path.GetPathRoot(local)).DriveType != DriveType.Fixed)
            throw new RepairError("请确认本地应用数据目录位于可写的固定磁盘。");
        var root = new DirectoryInfo(local);
        directory = Path.Combine(root.FullName, "HuntMusic.Runtime-" + Guid.NewGuid().ToString("N"));
        file = Path.Combine(directory, RuntimeRepair.FileName);
        if (file.Length >= 260) throw new RepairError("临时目录过长，请改用微软官方手动入口。");
        try
        {
            var chain = new Stack<string>();
            for (var node = root; node.Parent != null; node = node.Parent) chain.Push(node.FullName);
            foreach (string path in chain) Pin(path);
            CreatePrivate(directory);
            ownDirectory = Pin(directory);
        }
        catch { Dispose(); throw; }
    }

    internal void Write(Action<Stream> write)
    {
        using (var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            ownFile = Inspect(output.SafeFileHandle, file, false);
            write(output);
            output.Flush(true);
        }
    }

    internal FileStream Lock()
    {
        var read = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        try
        {
            Recheck(read);
            return read;
        }
        catch { read.Dispose(); throw; }
    }

    internal void Recheck(FileStream read)
    {
        if (!ownFile.HasValue || !ownFile.Value.Equals(Inspect(read.SafeFileHandle, file, false)) ||
            !String.Equals(read.Name, file, StringComparison.OrdinalIgnoreCase) ||
            Directory.GetFileSystemEntries(directory).Length != 1)
            throw new RepairError("临时文件或所在目录已变化。");
    }

    static bool Remove(string path, bool folder, Identity? expected)
    {
        if (!expected.HasValue) return true;
        try
        {
            using (var handle = CreateFileW(path, ReadAttributes | DeleteAccess, FileShare.None, IntPtr.Zero,
                FileMode.Open, NoFollow | (folder ? DirectoryFlag : 0), IntPtr.Zero))
            {
                if (handle.IsInvalid || !expected.Value.Equals(Inspect(handle, path, folder))) return false;
                int delete = 1;
                return SetFileInformationByHandle(handle, 4, ref delete, sizeof(int)); // FileDispositionInfo
            }
        }
        catch { return false; }
    }

    public void Dispose()
    {
        if (parents.Count == 0) return;
        Cleaned = Remove(file, false, ownFile);
        parents[parents.Count - 1].Dispose();
        Cleaned &= Remove(directory, true, ownDirectory);
        for (int i = parents.Count - 2; i >= 0; i--) parents[i].Dispose();
        parents.Clear();
    }
}
