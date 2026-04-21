// RDP2U/Models/ConnectionStore.cs
namespace RDP2U.Models;

public class ConnectionStore
{
    public int Version { get; set; } = 1;
    public List<string> AvailableTags { get; set; } = [];
    public List<ConnectionFolder> Folders { get; set; } = [];
    public List<ConnectionEntry> Connections { get; set; } = [];
}
