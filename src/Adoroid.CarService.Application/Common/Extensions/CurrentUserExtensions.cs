using Adoroid.CarService.Application.Common.Abstractions.Auth;
using Poseidon.Core.Application.Exceptions.Types;
using Poseidon.Core.Contracts.Tenancy;
using Poseidon.Core.Exceptions.Tenancy;

namespace Adoroid.CarService.Application.Common.Extensions;

public static class CurrentUserExtensions
{
    public static Guid RequireTenantId(this ICurrentTenantProvider<Guid> provider)
    {
        var tenantId = provider.TenantId;
        if (tenantId == Guid.Empty)
            throw new TenantNotResolvedException();

        return tenantId;
    }

    public static Guid ValidUserId(this ICurrentUser currentUser)
    {
        if (!Guid.TryParse(currentUser.Id, out var userId) || userId == Guid.Empty)
            throw new BusinessException(BusinessMessages.BusinessMessages.InvalidUserId);

        return userId;
    }
}
