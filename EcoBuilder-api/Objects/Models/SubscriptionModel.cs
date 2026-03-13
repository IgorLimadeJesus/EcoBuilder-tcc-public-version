namespace EcoBuilder_api.Objects.Models;

public class SubscriptionModel
{
    public Guid      Id                    { get; set; } = Guid.NewGuid();
    public Guid      UserId                { get; set; }
    public string    PlanType              { get; set; } = "free";
    public string?   PaymentMethod         { get; set; }
    public string    Status                { get; set; } = "active";
    public string?   StripeCustomerId      { get; set; }
    public string?   StripeSubscriptionId  { get; set; }
    public DateTime  StartedAt             { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt             { get; set; }
    public DateTime  CreatedAt             { get; set; } = DateTime.UtcNow;
    public DateTime  UpdatedAt             { get; set; } = DateTime.UtcNow;

    public UserModel User { get; set; } = null!;
}