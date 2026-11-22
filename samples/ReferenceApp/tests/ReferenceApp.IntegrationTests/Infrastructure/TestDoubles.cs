using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReferenceApp.Application.Abstractions;
using ReferenceApp.Domain.Orders;

namespace ReferenceApp.IntegrationTests.Infrastructure;

// <snippet:test-auth-handler>
/// <summary>
/// Authenticates from test headers instead of a real token. Missing header => anonymous (401 path is testable).
/// Claim names match what Entra ID issues: "oid", "roles".
/// </summary>
public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";
    public const string UserHeader = "X-Test-User";
    public const string RolesHeader = "X-Test-Roles";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var user = Request.Headers[UserHeader].ToString();
        if (string.IsNullOrEmpty(user))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim> { new("oid", user), new("sub", user), new("name", "test-user") };
        claims.AddRange(Request.Headers[RolesHeader].ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(role => new Claim("roles", role)));

        var identity = new ClaimsIdentity(claims, SchemeName, nameType: "name", roleType: "roles");
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
// </snippet:test-auth-handler>

/// <summary>Fake for the external payment API. Declines by default so orders stay in AwaitingPayment.</summary>
public sealed class FakePaymentGateway : IPaymentGateway
{
    private int _charges;

    public bool Approve { get; set; }

    public int Charges => _charges;

    public Task<PaymentResult> ChargeAsync(Guid orderId, Money amount, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _charges);
        return Task.FromResult(Approve
            ? new PaymentResult(true, $"PAY-{orderId:N}", null)
            : new PaymentResult(false, null, "Declined by test gateway"));
    }

    public void Reset()
    {
        Approve = false;
        Interlocked.Exchange(ref _charges, 0);
    }
}
