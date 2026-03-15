namespace EcoBuilder_api.Objects.Models;

public class UserModel
{
    public Guid id { get; set; }
    public string name { get; set; }
    public string email { get; set; }
    public string password_hash { get; set; }
    public bool isSubscriber { get; set; } = false;
    public string? empresa { get; set; } = "";
}