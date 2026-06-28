using SQLite;

namespace DrainCheck.Models;

public class UserAccount
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique]
    public string Username { get; set; } = "";

    public string Password { get; set; } = "";

    public string Role { get; set; } = "";

    public string FaceImagePath { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}