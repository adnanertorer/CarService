using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Microsoft.AspNetCore.Http;
using Poseidon.Core.Contracts.Auth;
using Poseidon.Core.Contracts.Tenancy;
using System.Security.Claims;

namespace Adoroid.CarService.Application;

public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser, ICurrentUserProvider<Guid>, ICurrentTenantProvider<Guid>
{
    public const string TenantClaim = "tenant_id";
    private Guid requestTenantId;
    private ClaimsIdentity? AuthenticatedIdentity =>
        httpContextAccessor.HttpContext?.User.Identities.FirstOrDefault(identity => identity.IsAuthenticated);

    public Guid TenantId => AuthenticatedIdentity is { } identity ? ReadTenantId(identity) : requestTenantId;

    public static Guid ReadTenantId(ClaimsIdentity identity)
    {
        var claim = identity.FindFirst(TenantClaim) ?? identity.FindFirst(ClaimTypes.UserData);
        return Guid.TryParse(claim?.Value, out var tenantId) ? tenantId : Guid.Empty;
    }

    public bool TrySetRequestTenant(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            return false;

        if (AuthenticatedIdentity is not null || requestTenantId != Guid.Empty)
            return TenantId == tenantId;

        requestTenantId = tenantId;
        return true;
    }

    Guid ICurrentUserProvider<Guid>.UserId => Guid.TryParse(AuthenticatedIdentity?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId)
        ? userId : Guid.Empty;
    string? ICurrentUserProvider<Guid>.Role => AuthenticatedIdentity?.FindFirst(ClaimTypes.Role)?.Value;
    string? ICurrentUserProvider<Guid>.Name => AuthenticatedIdentity?.FindFirst(ClaimTypes.GivenName)?.Value ?? UserName;
    string? ICurrentUserProvider<Guid>.Surname => AuthenticatedIdentity?.FindFirst(ClaimTypes.Surname)?.Value;
    public string? Id => httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    public string? UserName => httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.Name)?.Value;
    public string? Email => httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.Email)?.Value;
    public List<string>? Roles => httpContextAccessor.HttpContext?.User.FindAll(ClaimTypes.Role).Select(r => r.Value).ToList();
    public string? UserType => httpContextAccessor.HttpContext?.User.FindFirst("user_type")?.Value;

    public string? Token
    {
        get
        {
            var authorizationHeader = httpContextAccessor.HttpContext?.Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrEmpty(authorizationHeader) && authorizationHeader.StartsWith("Bearer "))
            {
                return authorizationHeader.Substring("Bearer ".Length).Trim();
            }
            return null;
        }
    }

    
}
