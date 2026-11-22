using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Identity.Web;
using Microsoft.IdentityModel.Tokens;

namespace ReferenceApp.Api.Auth;

public static class Policies
{
    public const string OrdersRead = "orders:read";
    public const string OrdersWrite = "orders:write";
}

/// <summary>Entra app roles (application permissions, "roles" claim) and delegated scopes ("scp" claim).</summary>
public static class Permissions
{
    public const string OrdersRead = "Orders.Read";
    public const string OrdersWrite = "Orders.Write";
}

public static class AuthenticationSetup
{
    private const string ScopeClaim = "scp";
    private const string ScopeClaimLong = "http://schemas.microsoft.com/identity/claims/scope";

    public static IServiceCollection AddApiAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var entra = configuration.GetSection("AzureAd");
        if (!string.IsNullOrEmpty(entra["ClientId"]))
        {
            // <snippet:auth-entra-id>
            // Microsoft Entra ID: issuer, audience and signing keys come from the tenant metadata.
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddMicrosoftIdentityWebApi(entra);
            // </snippet:auth-entra-id>
        }
        else
        {
            // <snippet:auth-jwt-bearer>
            var jwt = configuration.GetSection("Jwt");
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(o =>
                {
                    o.Authority = jwt["Authority"];      // HTTPS metadata endpoint (RequireHttpsMetadata stays true)
                    o.Audience = jwt["Audience"];
                    o.MapInboundClaims = false;          // keep "sub", "roles", "scp" as issued
                    o.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ClockSkew = TimeSpan.FromMinutes(1), // default is 5 minutes
                        NameClaimType = "name",
                        RoleClaimType = "roles",
                    };
                });
            // </snippet:auth-jwt-bearer>
        }

        // <snippet:auth-policies>
        services.AddAuthorizationBuilder()
            // Every endpoint requires an authenticated caller unless it opts out with AllowAnonymous().
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Policies.OrdersRead, p => p.RequireAssertion(ctx =>
                HasScopeOrRole(ctx.User, Permissions.OrdersRead, Permissions.OrdersWrite)))
            .AddPolicy(Policies.OrdersWrite, p => p.RequireAssertion(ctx =>
                HasScopeOrRole(ctx.User, Permissions.OrdersWrite)));
        services.AddSingleton<IAuthorizationHandler, OrderAuthorizationHandler>();
        // </snippet:auth-policies>
        return services;
    }

    // <snippet:auth-scope-or-role>
    internal static bool HasScopeOrRole(ClaimsPrincipal user, params string[] allowed)
    {
        var scopes = user.FindAll(ScopeClaim).Concat(user.FindAll(ScopeClaimLong))
            .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var roles = user.FindAll("roles").Concat(user.FindAll(ClaimTypes.Role)).Select(c => c.Value);
        return scopes.Concat(roles).Any(v => allowed.Contains(v, StringComparer.Ordinal));
    }
    // </snippet:auth-scope-or-role>
}

public sealed record OrderResource(Guid OwnerId);

public static class OrderOperations
{
    public static readonly OperationAuthorizationRequirement Cancel = new() { Name = nameof(Cancel) };
}

// <snippet:auth-resource-based>
/// <summary>Resource-based authorization: the owner may cancel their own order; Orders.Write may cancel any.</summary>
internal sealed class OrderAuthorizationHandler : AuthorizationHandler<OperationAuthorizationRequirement, OrderResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, OperationAuthorizationRequirement requirement, OrderResource resource)
    {
        if (requirement.Name == OrderOperations.Cancel.Name)
        {
            var callerId = context.User.GetObjectId() ?? context.User.FindFirst("sub")?.Value;
            var isOwner = Guid.TryParse(callerId, out var id) && id == resource.OwnerId;
            if (isOwner || AuthenticationSetup.HasScopeOrRole(context.User, Permissions.OrdersWrite))
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}
// </snippet:auth-resource-based>
