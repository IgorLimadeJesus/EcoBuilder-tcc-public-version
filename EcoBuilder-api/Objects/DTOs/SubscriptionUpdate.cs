namespace EcoBuilder_api.Objects.DTOs;

public class SubscriptionUpdate
{
    public string?   Status               { get; set; }
    public string?   StripeCustomerId     { get; set; }
    public string?   StripeSubscriptionId { get; set; }
    public DateTime? ExpiresAt            { get; set; }
    public Guid?     UserId               { get; set; }
}

