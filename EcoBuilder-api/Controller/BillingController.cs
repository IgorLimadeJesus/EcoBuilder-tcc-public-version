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

        // ===== DEBUG — remover após resolver o problema =====
        var sigHeader = Request.Headers["Stripe-Signature"].ToString();
        _logger.LogWarning("WEBHOOK DEBUG | Body length: {Len} | Sig header present: {HasSig} | Secret prefix: {SecretPrefix}",
            json.Length,
            !string.IsNullOrEmpty(sigHeader),
            string.IsNullOrEmpty(secret) ? "NULL" : secret[..Math.Min(12, secret.Length)]);
        // =====================================================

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
            try
            {
                var invoice = (Invoice)stripeEvent.Data.Object;

                // SubscriptionId pode estar no topo (SDKs antigos) ou em Parent.SubscriptionDetails
                var subscriptionId = invoice.SubscriptionId
                    ?? invoice.Parent?.SubscriptionDetails?.SubscriptionId;

                _logger.LogInformation("invoice.payment_succeeded | customerId={C} | subscriptionId={S}",
                    invoice.CustomerId, subscriptionId ?? "null");

                if (!string.IsNullOrWhiteSpace(subscriptionId))
                {
                    // Tenta extrair userId dos metadados da fatura
                    Guid? userId = null;
                    var meta = invoice.Parent?.SubscriptionDetails?.Metadata;
                    if (meta != null && meta.TryGetValue("userId", out var userIdStr)
                        && Guid.TryParse(userIdStr, out var parsedUid))
                    {
                        userId = parsedUid;
                    }

                    await _subscriptionRepository.UpsertByStripeId(subscriptionId, new SubscriptionUpdate
                    {
                        Status           = "active",
                        StripeCustomerId = invoice.CustomerId,
                        UserId           = userId
                    });

                    // Atualiza isSubscriber — tenta pelo userId extraído, senão pelo banco
                    if (userId.HasValue && userId.Value != Guid.Empty)
                    {
                        await _userRepository.UpdateIsSubscriber(userId.Value, true);
                    }
                    else
                    {
                        var sub = await _subscriptionRepository.GetByStripeSubscriptionId(subscriptionId);
                        if (sub != null && sub.UserId != Guid.Empty)
                            await _userRepository.UpdateIsSubscriber(sub.UserId, true);
                    }
                }
                else
                {
                    _logger.LogWarning("invoice.payment_succeeded sem subscriptionId — ignorado.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar invoice.payment_succeeded");
                return StatusCode(500, "Erro interno ao processar invoice.payment_succeeded");
            }
        }

        // Pagamento de fatura falhou — marca como past_due
        if (stripeEvent.Type == "invoice.payment_failed")
        {
            try
            {
                var invoice = (Invoice)stripeEvent.Data.Object;
                var subscriptionId = invoice.SubscriptionId
                    ?? invoice.Parent?.SubscriptionDetails?.SubscriptionId;

                _logger.LogInformation("invoice.payment_failed | customerId={C} | subscriptionId={S}",
                    invoice.CustomerId, subscriptionId ?? "null");

                if (!string.IsNullOrWhiteSpace(subscriptionId))
                {
                    Guid? userId = null;
                    var meta = invoice.Parent?.SubscriptionDetails?.Metadata;
                    if (meta != null && meta.TryGetValue("userId", out var userIdStr)
                        && Guid.TryParse(userIdStr, out var parsedUid))
                    {
                        userId = parsedUid;
                    }

                    await _subscriptionRepository.UpsertByStripeId(subscriptionId, new SubscriptionUpdate
                    {
                        Status           = "past_due",
                        StripeCustomerId = invoice.CustomerId,
                        UserId           = userId
                    });

                    if (userId.HasValue && userId.Value != Guid.Empty)
                    {
                        await _userRepository.UpdateIsSubscriber(userId.Value, false);
                    }
                    else
                    {
                        var sub = await _subscriptionRepository.GetByStripeSubscriptionId(subscriptionId);
                        if (sub != null && sub.UserId != Guid.Empty)
                            await _userRepository.UpdateIsSubscriber(sub.UserId, false);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar invoice.payment_failed");
                return StatusCode(500, "Erro interno ao processar invoice.payment_failed");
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