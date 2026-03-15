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
            try
            {
                var doc    = System.Text.Json.JsonDocument.Parse(json);
                var subObj = doc.RootElement.GetProperty("data").GetProperty("object");

                var subId      = subObj.TryGetProperty("id",          out var idProp)  ? idProp.GetString()  : null;
                var customerId = subObj.TryGetProperty("customer",    out var cProp)   ? cProp.GetString()   : null;
                var status     = subObj.TryGetProperty("status",      out var sProp)   ? sProp.GetString()   : null;

                // userId fica em metadata.userId
                Guid? userId = null;
                if (subObj.TryGetProperty("metadata", out var metaEl)
                    && metaEl.TryGetProperty("userId", out var userIdEl)
                    && Guid.TryParse(userIdEl.GetString(), out var parsedUid))
                {
                    userId = parsedUid;
                }

                // current_period_end fica em items.data[0].current_period_end na API v2026
                DateTime? periodEnd = null;
                if (subObj.TryGetProperty("items", out var itemsEl)
                    && itemsEl.TryGetProperty("data", out var itemsData)
                    && itemsData.GetArrayLength() > 0
                    && itemsData[0].TryGetProperty("current_period_end", out var periodEndEl)
                    && periodEndEl.TryGetInt64(out var periodEndTs))
                {
                    periodEnd = DateTimeOffset.FromUnixTimeSeconds(periodEndTs).UtcDateTime;
                }

                _logger.LogInformation("{Type} | subId={S} | customerId={C} | status={St} | userId={U}",
                    stripeEvent.Type, subId ?? "null", customerId ?? "null", status ?? "null", userId?.ToString() ?? "null");

                if (!string.IsNullOrWhiteSpace(subId))
                {
                    var mappedStatus = MapStripeStatus(status ?? "");
                    await _subscriptionRepository.UpsertByStripeId(subId, new SubscriptionUpdate
                    {
                        Status               = mappedStatus,
                        StripeCustomerId     = customerId,
                        StripeSubscriptionId = subId,
                        ExpiresAt            = periodEnd,
                        UserId               = userId
                    });

                    if (userId.HasValue && userId.Value != Guid.Empty)
                    {
                        var isActive = mappedStatus == "active";
                        await _userRepository.UpdateIsSubscriber(userId.Value, isActive);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar {Type}: {Msg}", stripeEvent.Type, ex.Message);
                return StatusCode(500, $"Erro interno ao processar {stripeEvent.Type}: {ex.Message}");
            }
        }

        // Pagamento de fatura confirmado — ativa a assinatura
        if (stripeEvent.Type == "invoice.payment_succeeded" ||
            stripeEvent.Type == "invoice.payment_failed")
        {
            try
            {
                // Faz o parse direto do JSON bruto para evitar problemas de cast do SDK
                // com a versão da API 2026-02-25.clover
                var doc = System.Text.Json.JsonDocument.Parse(json);
                var dataObj = doc.RootElement.GetProperty("data").GetProperty("object");

                var customerId   = dataObj.TryGetProperty("customer",      out var cProp)   ? cProp.GetString()   : null;
                var subscriptionId = GetInvoiceSubscriptionId(dataObj);
                var userId         = GetInvoiceUserId(dataObj);

                _logger.LogInformation("{Type} | customerId={C} | subscriptionId={S} | userId={U}",
                    stripeEvent.Type, customerId ?? "null", subscriptionId ?? "null", userId?.ToString() ?? "null");

                if (!string.IsNullOrWhiteSpace(subscriptionId))
                {
                    var isSuccess = stripeEvent.Type == "invoice.payment_succeeded";
                    var newStatus = isSuccess ? "active" : "past_due";

                    await _subscriptionRepository.UpsertByStripeId(subscriptionId, new SubscriptionUpdate
                    {
                        Status           = newStatus,
                        StripeCustomerId = customerId,
                        UserId           = userId
                    });

                    if (userId.HasValue && userId.Value != Guid.Empty)
                    {
                        await _userRepository.UpdateIsSubscriber(userId.Value, isSuccess);
                    }
                    else
                    {
                        var sub = await _subscriptionRepository.GetByStripeSubscriptionId(subscriptionId);
                        if (sub != null && sub.UserId != Guid.Empty)
                            await _userRepository.UpdateIsSubscriber(sub.UserId, isSuccess);
                    }
                }
                else
                {
                    _logger.LogWarning("{Type} sem subscriptionId — ignorado.", stripeEvent.Type);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar {Type}: {Msg}", stripeEvent.Type, ex.Message);
                return StatusCode(500, $"Erro interno ao processar {stripeEvent.Type}: {ex.Message}");
            }
        }

        if (stripeEvent.Type == "customer.subscription.deleted")
        {
            try
            {
                var doc    = System.Text.Json.JsonDocument.Parse(json);
                var subObj = doc.RootElement.GetProperty("data").GetProperty("object");
                var subId  = subObj.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;

                if (!string.IsNullOrWhiteSpace(subId))
                {
                    await _subscriptionRepository.UpdateStatus(subId, "cancelled");

                    Guid? userId = null;
                    if (subObj.TryGetProperty("metadata", out var metaEl)
                        && metaEl.TryGetProperty("userId", out var userIdEl)
                        && Guid.TryParse(userIdEl.GetString(), out var uid))
                    {
                        userId = uid;
                    }

                    if (userId.HasValue && userId.Value != Guid.Empty)
                        await _userRepository.UpdateIsSubscriber(userId.Value, false);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar customer.subscription.deleted: {Msg}", ex.Message);
                return StatusCode(500, $"Erro interno ao processar customer.subscription.deleted: {ex.Message}");
            }
        }

        return Ok();
    }

    /// <summary>
    /// Extrai o subscriptionId de um invoice JSON (API 2026-02-25.clover).
    /// Tenta: parent.subscription_details.subscription → parent.subscription → subscription
    /// </summary>
    private static string? GetInvoiceSubscriptionId(System.Text.Json.JsonElement dataObj)
    {
        // Caminho novo: data.object.parent.subscription_details.subscription
        if (dataObj.TryGetProperty("parent", out var parent))
        {
            if (parent.TryGetProperty("subscription_details", out var subDetails))
            {
                if (subDetails.TryGetProperty("subscription", out var subId))
                {
                    var val = subId.GetString();
                    if (!string.IsNullOrWhiteSpace(val)) return val;
                }
            }
            // Caminho alternativo: data.object.parent.subscription
            if (parent.TryGetProperty("subscription", out var parentSub))
            {
                var val = parentSub.GetString();
                if (!string.IsNullOrWhiteSpace(val)) return val;
            }
        }

        // Fallback antigo: data.object.subscription
        if (dataObj.TryGetProperty("subscription", out var topSub))
        {
            var val = topSub.GetString();
            if (!string.IsNullOrWhiteSpace(val)) return val;
        }

        return null;
    }

    /// <summary>
    /// Extrai o userId dos metadados do invoice JSON.
    /// Tenta: parent.subscription_details.metadata.userId → lines.data[0].metadata.userId
    /// </summary>
    private static Guid? GetInvoiceUserId(System.Text.Json.JsonElement dataObj)
    {
        // Caminho: parent.subscription_details.metadata.userId
        if (dataObj.TryGetProperty("parent", out var parent)
            && parent.TryGetProperty("subscription_details", out var subDetails)
            && subDetails.TryGetProperty("metadata", out var meta)
            && meta.TryGetProperty("userId", out var userIdProp))
        {
            if (Guid.TryParse(userIdProp.GetString(), out var uid)) return uid;
        }

        // Fallback: lines.data[0].metadata.userId
        if (dataObj.TryGetProperty("lines", out var lines)
            && lines.TryGetProperty("data", out var linesData)
            && linesData.GetArrayLength() > 0)
        {
            var firstLine = linesData[0];
            if (firstLine.TryGetProperty("metadata", out var lineMeta)
                && lineMeta.TryGetProperty("userId", out var lineUserId))
            {
                if (Guid.TryParse(lineUserId.GetString(), out var uid)) return uid;
            }
        }

        return null;
    }
}

