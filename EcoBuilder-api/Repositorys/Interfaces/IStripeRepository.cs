using EcoBuilder_api.Objects.DTOs;
using EcoBuilder_api.Objects.Models;

namespace EcoBuilder_api.Repositorys.Interfaces;

public interface IStripeRepository
{
    Task<SubscriptionModel?> GetByUserId(Guid userId);
    Task<SubscriptionModel?> GetByStripeSubscriptionId(string stripeSubscriptionId);
    Task CreateAsync(SubscriptionModel subscription);
    Task UpdateByStripeId(string stripeSubscriptionId, SubscriptionUpdate update);
    Task UpdateStatus(string stripeSubscriptionId, string status);
    Task UpsertByStripeId(string stripeSubscriptionId, SubscriptionUpdate update);
}

