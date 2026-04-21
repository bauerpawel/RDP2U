using System.Diagnostics;

namespace RDP2U.Services;

public class ProcessRunner : IProcessRunner
{
    public Process? Run(string fileName, string arguments)
    {
        var process = Process.Start(new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true
        });
        if (process is null)
            throw new InvalidOperationException($"Failed to start process: {fileName}");
        return process;
    }
}
