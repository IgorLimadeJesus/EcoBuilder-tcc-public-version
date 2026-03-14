using EcoBuilder_api.Objects.DTOs;
using EcoBuilder_api.Objects.Models;
using EcoBuilder_api.Repositorys.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Stripe;
using Stripe.Checkout;

namespace EcoBuilder_api.Controller;

[Route("api/[controller]")]
[ApiController]
public class BillingController : ControllerBase
{
    private readonly IStripeRepository _subscriptionRepository;
    private readonly IUserRepository   _userRepository;
    private readonly IConfiguration    _config;
    private readonly ILogger<BillingController> _logger;

    public BillingController(
        IStripeRepository subscriptionRepository,
        IUserRepository   userRepository,
        IConfiguration    config,
        ILogger<BillingController> logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _userRepository         = userRepository;
        _config                 = config;
        _logger                 = logger;
    }

    // Mapeia status da Stripe para os valores aceitos pelo banco
    // CHECK: status IN ('active', 'inactive', 'cancelled', 'past_due')
    private static string MapStripeStatus(string stripeStatus) => stripeStatus switch
    {
        "active"             => "active",
        "trialing"           => "active",    // trial = ativo
        "past_due"           => "past_due",
        "canceled"           => "cancelled",
        "cancelled"          => "cancelled",
        "unpaid"             => "past_due",
        "incomplete"         => "inactive",
        "incomplete_expired" => "inactive",
        "paused"             => "inactive",
        _                    => "inactive"
    };

    // POST /api/billing/create-checkout-session
    // Body: { "userId": "guid", "successUrl": "...", "cancelUrl": "..." }
    [HttpPost("create-checkout-session")]
    public async Task<IActionResult> CreateCheckoutSession([FromBody] CreateCheckoutRequest req)
    {
        var user = await _userRepository.GetUserById(req.UserId);
        if (user == null) return NotFound("Usuário não encontrado");

        // Cria ou reutiliza Customer na Stripe
        var sub = await _subscriptionRepository.GetByUserId(req.UserId);
        string? customerId = sub?.StripeCustomerId;

        if (string.IsNullOrWhiteSpace(customerId))
        {
            var customerService = new CustomerService();
            var customer = await customerService.CreateAsync(new CustomerCreateOptions
            {
                Email = user.email,
                Name  = user.name,
                Metadata = new Dictionary<string, string>
                {
                    { "userId", user.id.ToString() }
                }
            });
            customerId = customer.Id;

            // Salva o customerId na assinatura existente (ou cria uma linha)
            if (sub != null)
            {
                await _subscriptionRepository.UpdateByStripeId(
                    sub.StripeSubscriptionId ?? "",
                    new SubscriptionUpdate { StripeCustomerId = customerId });
            }
            else
            {
                await _subscriptionRepository.CreateAsync(new SubscriptionModel
                {
                    UserId           = req.UserId,
                    StripeCustomerId = customerId,
                    Status           = "inactive",  // aguardando pagamento
                    PlanType         = "premium"
                });
            }
        }

        var options = new SessionCreateOptions
        {
            Customer           = customerId,
            PaymentMethodTypes = new List<string> { "card" },
            LineItems = new List<SessionLineItemOptions>
            {
                new()
                {
                    Price    = _config["Stripe:MonthlyPriceId"],
                    Quantity = 1
                }
            },
            Mode               = "subscription",
            SuccessUrl         = req.SuccessUrl,
            CancelUrl          = req.CancelUrl,
            SubscriptionData   = new SessionSubscriptionDataOptions
            {
                Metadata = new Dictionary<string, string>
                {
                    { "userId", req.UserId.ToString() }
                }
            }
        };

        var sessionService = new SessionService();
        var session        = await sessionService.CreateAsync(options);

        return Ok(new { url = session.Url });
    }

    // POST /api/billing/portal
    // Body: { "userId": "guid", "returnUrl": "..." }
    [HttpPost("portal")]
    public async Task<IActionResult> CustomerPortal([FromBody] PortalRequest req)
    {
        var sub = await _subscriptionRepository.GetByUserId(req.UserId);
        if (sub?.StripeCustomerId == null)
            return NotFound("Assinatura não encontrada");

        var portalService = new Stripe.BillingPortal.SessionService();
        var session = await portalService.CreateAsync(new Stripe.BillingPortal.SessionCreateOptions
        {
            Customer  = sub.StripeCustomerId,
            ReturnUrl = req.ReturnUrl
        });

        return Ok(new { url = session.Url });
    }

    // GET /api/billing/status/{userId}
    [HttpGet("status/{userId}")]
    public async Task<IActionResult> GetStatus(Guid userId)
    {
        var sub = await _subscriptionRepository.GetByUserId(userId);
        if (sub == null)
            return Ok(new { status = "inactive", isActive = false });

        return Ok(new
        {
            status    = sub.Status,
            planType  = sub.PlanType,
            expiresAt = sub.ExpiresAt,
            isActive  = sub.Status == "active"
        });
    }

    // POST /api/billing/webhook
    [HttpPost("webhook")]
    [Consumes("application/json")]
    public async Task<IActionResult> Webhook()
    {
        // Lê o body como bytes brutos para preservar a assinatura exata
        string json;
        using (var ms = new System.IO.MemoryStream())
        {
            await HttpContext.Request.Body.CopyToAsync(ms);
            json = System.Text.Encoding.UTF8.GetString(ms.ToArray());
        }

        var secret = _config["Stripe:WebhookSecret"];

        if (string.IsNullOrWhiteSpace(secret))
        {
            _logger.LogError("Stripe:WebhookSecret não configurado.");
            return StatusCode(500, "Webhook secret não configurado");
        }

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                json,
                Request.Headers["Stripe-Signature"],
                secret,
                throwOnApiVersionMismatch: false
            );
        }
        catch (StripeException ex)
        {
            _logger.LogError("Webhook inválido: {Message}", ex.Message);
            return BadRequest($"Webhook inválido: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError("Erro inesperado no webhook: {Message}", ex.Message);
            return BadRequest($"Erro inesperado: {ex.Message}");
        }

        _logger.LogInformation("Webhook recebido: {Type}", stripeEvent.Type);

        if (stripeEvent.Type == "customer.subscription.created" ||
            stripeEvent.Type == "customer.subscription.updated")
        {
            var stripeSub = (Subscription)stripeEvent.Data.Object;

            stripeSub.Metadata.TryGetValue("userId", out var userIdStr);
            var userId = Guid.TryParse(userIdStr, out var uid) ? uid : Guid.Empty;

            // current_period_end fica no SubscriptionItem na API v2026
            var periodEnd = stripeSub.Items?.Data?.FirstOrDefault()?.CurrentPeriodEnd;

            await _subscriptionRepository.UpsertByStripeId(stripeSub.Id, new SubscriptionUpdate
            {
                Status               = MapStripeStatus(stripeSub.Status),
                StripeCustomerId     = stripeSub.CustomerId,
                StripeSubscriptionId = stripeSub.Id,
                ExpiresAt            = periodEnd == default ? null : periodEnd,
                UserId               = userId != Guid.Empty ? userId : null
            });

            if (userId != Guid.Empty)
            {
                var isActive = MapStripeStatus(stripeSub.Status) == "active";
                await _userRepository.UpdateIsSubscriber(userId, isActive);
            }
        }

        // Pagamento de fatura confirmado — ativa a assinatura
        if (stripeEvent.Type == "invoice.payment_succeeded")
        {
            var invoice       = (Invoice)stripeEvent.Data.Object;
            var subscriptionId = invoice.Parent?.SubscriptionDetails?.SubscriptionId;

            if (!string.IsNullOrWhiteSpace(subscriptionId))
            {
                await _subscriptionRepository.UpsertByStripeId(subscriptionId, new SubscriptionUpdate
                {
                    Status           = "active",
                    StripeCustomerId = invoice.CustomerId
                });

                // Busca userId pelo StripeCustomerId para atualizar isSubscriber
                var sub = await _subscriptionRepository.GetByStripeSubscriptionId(subscriptionId);
                if (sub != null && sub.UserId != Guid.Empty)
                    await _userRepository.UpdateIsSubscriber(sub.UserId, true);
            }
        }

        // Pagamento de fatura falhou — marca como past_due
        if (stripeEvent.Type == "invoice.payment_failed")
        {
            var invoice        = (Invoice)stripeEvent.Data.Object;
            var subscriptionId = invoice.Parent?.SubscriptionDetails?.SubscriptionId;

            if (!string.IsNullOrWhiteSpace(subscriptionId))
            {
                await _subscriptionRepository.UpsertByStripeId(subscriptionId, new SubscriptionUpdate
                {
                    Status           = "past_due",
                    StripeCustomerId = invoice.CustomerId
                });

                var sub = await _subscriptionRepository.GetByStripeSubscriptionId(subscriptionId);
                if (sub != null && sub.UserId != Guid.Empty)
                    await _userRepository.UpdateIsSubscriber(sub.UserId, false);
            }
        }

        if (stripeEvent.Type == "customer.subscription.deleted")
        {
            var stripeSub = (Subscription)stripeEvent.Data.Object;
            await _subscriptionRepository.UpdateStatus(stripeSub.Id, "cancelled");

            stripeSub.Metadata.TryGetValue("userId", out var userIdStr);
            if (Guid.TryParse(userIdStr, out var uid))
                await _userRepository.UpdateIsSubscriber(uid, false);
        }

        return Ok();
    }
}