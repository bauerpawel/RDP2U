using System.IO;

namespace RDP2U.Services;

public class DebugService : IDebugService
{
    private readonly string _configPath;
    private readonly string _logPath;
    private readonly object _writeLock = new();

    public DebugService() : this(AppContext.BaseDirectory) { }

    public DebugService(string baseDirectory)
    {
        _configPath = Path.Combine(baseDirectory, "debug.cfg");
        _logPath = Path.Combine(baseDirectory, "rdp2u-debug.log");
        IsEnabled = File.Exists(_configPath)
                 && File.ReadAllText(_configPath).Trim() == "true";
    }

    public bool IsEnabled { get; private set; }

    public void Toggle()
    {
        IsEnabled = !IsEnabled;
        File.WriteAllText(_configPath, IsEnabled ? "true" : "false");
    }

    public void Log(string category, string message)
    {
        if (!IsEnabled) return;
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{category}] {message}";
        lock (_writeLock)
            File.AppendAllText(_logPath, line + Environment.NewLine);
    }

    public void LogAppStart() => Log("APP", "Application started");
    public void LogAppStop() => Log("APP", "Application stopped");

    public static string MaskPassword(string password)
        => password is null ? string.Empty : new string('*', password.Length);
}
