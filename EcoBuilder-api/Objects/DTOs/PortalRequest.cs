namespace EcoBuilder_api.Objects.DTOs;

public class PortalRequest
{
    public Guid   UserId    { get; set; }
    public string ReturnUrl { get; set; } = null!;
}

