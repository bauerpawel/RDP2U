namespace RDP2U.Services;

public interface IDebugService
{
    bool IsEnabled { get; }
    void Toggle();
    void Log(string category, string message);
    void LogAppStart();
    void LogAppStop();
}
