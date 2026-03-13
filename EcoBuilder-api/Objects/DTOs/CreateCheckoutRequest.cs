namespace EcoBuilder_api.Objects.DTOs;

public class CreateCheckoutRequest
{
    public Guid   UserId     { get; set; }
    public string SuccessUrl { get; set; } = null!;
    public string CancelUrl  { get; set; } = null!;
}

