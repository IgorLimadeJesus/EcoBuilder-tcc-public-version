namespace EcoBuilder_api.Objects.Models;

public class UserMaterialsModel
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Unit { get; set; }
    public decimal Emission_factor { get; set; }
    public string Source { get; set; }
    public decimal Density { get; set; }
    public DateTime Created_at { get; set; }
    
    public Guid UserId { get; set; }
    public UserModel User { get; set; }
}