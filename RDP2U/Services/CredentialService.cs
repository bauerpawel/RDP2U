using System.Runtime.InteropServices;
using System.Text;

namespace RDP2U.Services;

public class CredentialService
{
    private const string TargetName = "RDP2U_MasterKey";

    public bool TrySave(string password)
    {
        var credBytes = Encoding.Unicode.GetBytes(password);
        var cred = new CREDENTIAL
        {
            Type = CRED_TYPE.GENERIC,
            TargetName = TargetName,
            CredentialBlobSize = (uint)credBytes.Length,
            CredentialBlob = Marshal.AllocHGlobal(credBytes.Length),
            Persist = CRED_PERSIST.LOCAL_MACHINE,
            UserName = Environment.UserName
        };
        try
        {
            Marshal.Copy(credBytes, 0, cred.CredentialBlob, credBytes.Length);
            return CredWrite(ref cred, 0);
        }
        finally
        {
            Marshal.FreeHGlobal(cred.CredentialBlob);
        }
    }

    public bool TryLoad(out string password)
    {
        password = "";
        if (!CredRead(TargetName, CRED_TYPE.GENERIC, 0, out var credPtr))
            return false;

        try
        {
            var cred = Marshal.PtrToStructure<CREDENTIAL>(credPtr);
            if (cred.CredentialBlobSize == 0) return false;
            var bytes = new byte[cred.CredentialBlobSize];
            Marshal.Copy(cred.CredentialBlob, bytes, 0, bytes.Length);
            password = Encoding.Unicode.GetString(bytes);
            return true;
        }
        finally
        {
            CredFree(credPtr);
        }
    }

    public void Delete() => CredDelete(TargetName, CRED_TYPE.GENERIC, 0);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredRead(string target, CRED_TYPE type, int flags, out IntPtr credential);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredWrite([In] ref CREDENTIAL credential, uint flags);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredDelete(string target, CRED_TYPE type, int flags);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr buffer);

    private enum CRED_TYPE : uint { GENERIC = 1 }
    private enum CRED_PERSIST : uint { LOCAL_MACHINE = 2 }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CREDENTIAL
    {
        public uint Flags;
        public CRED_TYPE Type;
        public string TargetName;
        public string? Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public CRED_PERSIST Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public string? TargetAlias;
        public string UserName;
    }
}
