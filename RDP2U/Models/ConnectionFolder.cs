// RDP2U/Models/ConnectionFolder.cs
namespace RDP2U.Models;

public class ConnectionFolder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public List<ConnectionFolder> Folders { get; set; } = [];
    public List<ConnectionEntry> Connections { get; set; } = [];
}
