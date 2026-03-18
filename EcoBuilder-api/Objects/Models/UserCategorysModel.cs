namespace EcoBuilder_api.Objects.Models;

public class UserCategorysModel
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public DateTime Created_at { get; set; }
    
    public Guid UserId { get; set; }
    public UserModel User { get; set; }
}