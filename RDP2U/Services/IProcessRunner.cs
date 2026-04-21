using System.Diagnostics;

namespace RDP2U.Services;

public interface IProcessRunner
{
    Process? Run(string fileName, string arguments);
}
