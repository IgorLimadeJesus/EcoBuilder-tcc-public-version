using EcoBuilder_api.Data;
using EcoBuilder_api.Objects.DTOs;
using EcoBuilder_api.Objects.Models;
using EcoBuilder_api.Repositorys.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcoBuilder_api.Repositorys;

public class StripeRepository : IStripeRepository
{
    private readonly EcoBuilderDBContext _dbContext;

    public StripeRepository(EcoBuilderDBContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public async Task<SubscriptionModel?> GetByUserId(Guid userId)
    {
        return await _dbContext.Subscriptions.FirstOrDefaultAsync(s => s.UserId == userId);
    }

    public async Task<SubscriptionModel?> GetByStripeSubscriptionId(string stripeSubscriptionId)
    {
        return await _dbContext.Subscriptions
            .FirstOrDefaultAsync(s => s.StripeSubscriptionId == stripeSubscriptionId);
    }

    public async Task CreateAsync(SubscriptionModel subscription)
    {
        _dbContext.Subscriptions.Add(subscription);
        await _dbContext.SaveChangesAsync();
    }

    public async Task UpdateByStripeId(string stripeSubscriptionId, SubscriptionUpdate update)
    {
        var subscription = await GetByStripeSubscriptionId(stripeSubscriptionId);
        if (subscription == null) return;

        if (update.Status               != null) subscription.Status               = update.Status;
        if (update.StripeCustomerId     != null) subscription.StripeCustomerId     = update.StripeCustomerId;
        if (update.StripeSubscriptionId != null) subscription.StripeSubscriptionId = update.StripeSubscriptionId;
        if (update.ExpiresAt            != null) subscription.ExpiresAt            = update.ExpiresAt;

        subscription.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
    }

    public async Task UpdateStatus(string stripeSubscriptionId, string status)
    {
        var subscription = await GetByStripeSubscriptionId(stripeSubscriptionId);
        if (subscription == null) return;

        subscription.Status    = status;
        subscription.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Cria a assinatura se não existir, ou atualiza se já existir.
    /// </summary>
    public async Task UpsertByStripeId(string stripeSubscriptionId, SubscriptionUpdate update)
    {
        var subscription = await GetByStripeSubscriptionId(stripeSubscriptionId);

        if (subscription == null)
        {
            // Tenta achar por customerId para vincular ao registro existente
            var byCustomer = update.StripeCustomerId != null
                ? await _dbContext.Subscriptions.FirstOrDefaultAsync(
                    s => s.StripeCustomerId == update.StripeCustomerId)
                : null;

            if (byCustomer != null)
            {
                // Atualiza o registro existente vinculado ao customer
                if (update.Status               != null) byCustomer.Status               = update.Status;
                byCustomer.StripeSubscriptionId = stripeSubscriptionId;
                if (update.ExpiresAt            != null) byCustomer.ExpiresAt            = update.ExpiresAt;
                if (update.UserId.HasValue && byCustomer.UserId == Guid.Empty)
                    byCustomer.UserId = update.UserId.Value;
                byCustomer.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                // Só cria novo registro se tiver um UserId válido (evita violar FK)
                var resolvedUserId = update.UserId ?? Guid.Empty;
                if (resolvedUserId == Guid.Empty)
                {
                    // Sem userId válido, não conseguimos inserir — loga e ignora
                    return;
                }

                _dbContext.Subscriptions.Add(new SubscriptionModel
                {
                    Id                   = Guid.NewGuid(),
                    UserId               = resolvedUserId,
                    Status               = update.Status               ?? "inactive",
                    StripeCustomerId     = update.StripeCustomerId,
                    StripeSubscriptionId = stripeSubscriptionId,
                    ExpiresAt            = update.ExpiresAt,
                    PlanType             = "premium",
                    StartedAt            = DateTime.UtcNow,
                    CreatedAt            = DateTime.UtcNow,
                    UpdatedAt            = DateTime.UtcNow
                });
            }
        }
        else
        {
            if (update.Status               != null) subscription.Status               = update.Status;
            if (update.StripeCustomerId     != null) subscription.StripeCustomerId     = update.StripeCustomerId;
            if (update.StripeSubscriptionId != null) subscription.StripeSubscriptionId = update.StripeSubscriptionId;
            if (update.ExpiresAt            != null) subscription.ExpiresAt            = update.ExpiresAt;
            if (update.UserId.HasValue && subscription.UserId == Guid.Empty)
                subscription.UserId = update.UserId.Value;
            subscription.UpdatedAt = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync();
    }
}