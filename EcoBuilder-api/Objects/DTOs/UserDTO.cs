namespace EcoBuilder_api.Objects.DTOs;

public class UserDTO
{
    public string name { get; set; }
    public string email { get; set; }
    public string password_hash { get; set; }
    public bool isSubscriber { get; set; }
    public string? empresa { get; set; }
    
}