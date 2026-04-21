// RDP2U/Models/ConnectionEntry.cs
namespace RDP2U.Models;

public class ConnectionEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; } = 3389;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string Domain { get; set; } = "";
    public string Notes { get; set; } = "";
    public List<string> Tags { get; set; } = [];

    public ConnectionEntry Clone() => new()
    {
        Id = Id,
        Name = Name,
        Host = Host,
        Port = Port,
        Username = Username,
        Password = Password,
        Domain = Domain,
        Notes = Notes,
        Tags = new List<string>(Tags)
    };
}
