using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using RDP2U.Models;

namespace RDP2U.Services;

public class RdpLauncherService(IProcessRunner runner, IDebugService debug, ICertificateService? certificates = null)
{
    public Action? MinimizeWindow { get; set; }
    public Action? RestoreWindow { get; set; }

    public void Launch(ConnectionEntry entry)
    {
        var host = entry.Host;
        var hasCredentials = !string.IsNullOrEmpty(entry.Username)
                          && !string.IsNullOrEmpty(entry.Password);

        debug.Log("RDP", $"Connecting to {host}");

        string mstscArgs;
        string? tempRdpFile = null;

        if (hasCredentials)
        {
            var user = BuildUserArgument(entry.Domain, entry.Username);
            tempRdpFile = CreateTemporaryRdpFile(host, entry.Port, user, entry.Password);
            SignIfCertificateConfigured(tempRdpFile);
            mstscArgs = $"\"{tempRdpFile}\"";
            debug.Log("CMD", $"mstsc {mstscArgs} (credentials embedded)");
        }
        else
        {
            mstscArgs = BuildMstscArgument(host, entry.Port);
            debug.Log("CMD", $"mstsc {mstscArgs}");
        }

        var startTime = DateTime.Now;
        var mstscProcess = runner.Run("mstsc", mstscArgs);

        if (mstscProcess is not null)
            _ = mstscProcess.WaitForExitAsync().ContinueWith(_ =>
            {
                var duration = DateTime.Now - startTime;
                debug.Log("RDP", $"Session ended — exit code: {mstscProcess.ExitCode}, duration: {(int)duration.TotalMinutes}m {duration.Seconds}s");
                if (tempRdpFile != null)
                    try { File.Delete(tempRdpFile); } catch { }
                RestoreWindow?.Invoke();
            });

        MinimizeWindow?.Invoke();
    }

    private void SignIfCertificateConfigured(string rdpFilePath)
    {
        var cert = certificates?.GetActiveCertificate();
        if (cert is null) return;

        var rdpsign = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "rdpsign.exe");
        var args = $"/sha256 {cert.Thumbprint} \"{rdpFilePath}\"";
        debug.Log("RDP", $"Signing: rdpsign {args}");

        var psi = new System.Diagnostics.ProcessStartInfo(rdpsign, args)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using var signProcess = System.Diagnostics.Process.Start(psi);
        var stdout = signProcess?.StandardOutput.ReadToEnd().Trim();
        var stderr = signProcess?.StandardError.ReadToEnd().Trim();
        signProcess?.WaitForExit();

        if (!string.IsNullOrEmpty(stdout)) debug.Log("RDP", $"rdpsign stdout: {stdout}");
        if (!string.IsNullOrEmpty(stderr)) debug.Log("RDP", $"rdpsign stderr: {stderr}");

        if (signProcess?.ExitCode != 0)
        {
            debug.Log("RDP", $"rdpsign failed (exit {signProcess?.ExitCode}); launching unsigned");
            return;
        }

        var signed = File.ReadAllText(rdpFilePath).Contains("signscope:s:", StringComparison.OrdinalIgnoreCase);
        debug.Log("RDP", signed ? "rdpsign OK — file is signed" : "rdpsign exit 0 but signscope absent — file is NOT signed");
    }

    public static string BuildMstscArgument(string host, int port)
        => port == 3389 ? $"/v:{host}" : $"/v:{host}:{port}";

    public static string BuildUserArgument(string? domain, string username)
        => string.IsNullOrEmpty(domain) ? username : $"{domain}\\{username}";

    private static string CreateTemporaryRdpFile(string host, int port, string username, string password)
    {
        var path = Path.Combine(Path.GetTempPath(), $"rdp2u_{Guid.NewGuid():N}.rdp");
        var encryptedPassword = EncryptRdpPassword(password);
        var address = port == 3389 ? host : $"{host}:{port}";
        var content =
            $"full address:s:{address}\r\n" +
            $"username:s:{username}\r\n" +
            $"password 51:b:{encryptedPassword}\r\n" +
            "prompt for credentials:i:0\r\n" +
            "authentication level:i:2\r\n";
        File.WriteAllText(path, content, Encoding.UTF8);
        return path;
    }

    private static string EncryptRdpPassword(string password)
    {
        var dataIn = Encoding.Unicode.GetBytes(password);
        var blobIn = new DATA_BLOB { cbData = dataIn.Length, pbData = Marshal.AllocHGlobal(dataIn.Length) };
        var blobOut = default(DATA_BLOB);
        try
        {
            Marshal.Copy(dataIn, 0, blobIn.pbData, dataIn.Length);
            if (!CryptProtectData(ref blobIn, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out blobOut))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            var encrypted = new byte[blobOut.cbData];
            Marshal.Copy(blobOut.pbData, encrypted, 0, blobOut.cbData);
            return BitConverter.ToString(encrypted).Replace("-", "");
        }
        finally
        {
            Marshal.FreeHGlobal(blobIn.pbData);
            if (blobOut.pbData != IntPtr.Zero)
                LocalFree(blobOut.pbData);
        }
    }

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptProtectData(
        ref DATA_BLOB dataIn, string? szDataDescr, IntPtr optionalEntropy,
        IntPtr pvReserved, IntPtr pPromptStruct, uint dwFlags, out DATA_BLOB dataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr hMem);

    [StructLayout(LayoutKind.Sequential)]
    private struct DATA_BLOB { public int cbData; public IntPtr pbData; }
}
