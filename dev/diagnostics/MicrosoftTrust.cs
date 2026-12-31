using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

[assembly:DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

// Check the signer *selected by WinVerifyTrust*, not an arbitrary embedded
// certificate. This installer has CN=.NET, O=Microsoft Corporation.
internal static class MicrosoftTrust
{
    [StructLayout(LayoutKind.Sequential)]
    struct FileInfoW
    {
        internal uint Size;
        internal IntPtr Path, File, KnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct TrustData
    {
        internal uint Size;
        internal IntPtr Policy, Sip;
        internal uint Ui, Revocation, Choice;
        internal IntPtr File;
        internal uint StateAction;
        internal IntPtr State, Url;
        internal uint Flags, Context;
        internal IntPtr SignatureSettings;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ProviderCertHead
    {
        internal uint Size;
        internal IntPtr Context;
    }

    [DllImport("wintrust.dll", ExactSpelling=true)]
    static extern int WinVerifyTrust(IntPtr window, ref Guid action, ref TrustData data);
    [DllImport("wintrust.dll", ExactSpelling=true)]
    static extern IntPtr WTHelperProvDataFromStateData(IntPtr state);
    [DllImport("wintrust.dll", ExactSpelling=true)]
    static extern IntPtr WTHelperGetProvSignerFromChain(IntPtr data, uint index, int countersigner, uint counterIndex);
    [DllImport("wintrust.dll", ExactSpelling=true)]
    static extern IntPtr WTHelperGetProvCertFromChain(IntPtr signer, uint index);
    [DllImport("crypt32.dll", ExactSpelling=true, CharSet=CharSet.Unicode)]
    static extern uint CertGetNameStringW(IntPtr cert, uint kind, uint flags,
        [MarshalAs(UnmanagedType.LPStr)] string oid, StringBuilder text, uint capacity);

    static string Attribute(IntPtr cert, string oid)
    {
        var name = new StringBuilder(256);
        // CERT_NAME_ATTR_TYPE, szOID_ORGANIZATION_NAME / szOID_COMMON_NAME.
        uint size = CertGetNameStringW(cert, 3, 0, oid, name, (uint)name.Capacity);
        return size > 1 && size < name.Capacity && size == name.Length + 1 ? name.ToString() : null;
    }

    internal static bool Publisher(string organization, string commonName) =>
        organization == "Microsoft Corporation" && commonName == ".NET";

    static bool TrustedSigner(IntPtr state)
    {
        if (state == IntPtr.Zero) return false;
        var data = WTHelperProvDataFromStateData(state);
        if (data == IntPtr.Zero) return false;
        var signer = WTHelperGetProvSignerFromChain(data, 0, 0, 0);
        if (signer == IntPtr.Zero) return false;
        var ptr = WTHelperGetProvCertFromChain(signer, 0);
        if (ptr == IntPtr.Zero) return false;
        var head = Marshal.PtrToStructure<ProviderCertHead>(ptr);
        return head.Size >= Marshal.SizeOf<ProviderCertHead>() && head.Context != IntPtr.Zero &&
            Publisher(Attribute(head.Context, "2.5.4.10"), Attribute(head.Context, "2.5.4.3"));
    }

    // Keep the same deny-write/delete handle open until the installer exits.
    // A zero WinVerifyTrust return is mandatory. Always release provider state.
    internal static void Verify(FileStream locked)
    {
        var action = new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
        var info = new FileInfoW {
            Size = (uint)Marshal.SizeOf<FileInfoW>(),
            File = locked.SafeFileHandle.DangerousGetHandle(),
            Path = Marshal.StringToCoTaskMemUni(locked.Name)
        };
        var trust = new TrustData {
            Size = (uint)Marshal.SizeOf<TrustData>(),
            Ui = 2, Revocation = 1, Choice = 1, StateAction = 1,  // no UI, whole chain, file, verify
            Flags = 0x80 | 0x2000  // check revocation except root, reject MD2/MD4
        };
        try
        {
            trust.File = Marshal.AllocHGlobal((int)info.Size);
            Marshal.StructureToPtr(info, trust.File, false);
            int status = WinVerifyTrust(new IntPtr(-1), ref action, ref trust);
            if (status != 0)
                throw new RepairError("Windows 未通过签名校验（0x" + status.ToString("X8") + "）。");
            if (!TrustedSigner(trust.State))
                throw new RepairError("受信签名与此版微软安装程序的发布者不匹配。");
        }
        finally
        {
            if (trust.State != IntPtr.Zero)
            {
                trust.StateAction = 2; // WTD_STATEACTION_CLOSE
                WinVerifyTrust(new IntPtr(-1), ref action, ref trust);
            }
            Marshal.FreeHGlobal(trust.File);
            Marshal.FreeCoTaskMem(info.Path);
            GC.KeepAlive(locked);
        }
    }
}
