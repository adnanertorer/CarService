using Adoroid.CarService.Domain.Entities;
using Poseidon.Core.Application.Contracts;
using Poseidon.Core.Application.Wrappers;

namespace Adoroid.CarService.Application.Features.CashAccounts;

public sealed record CreateCashAccountCommand(string? Name, CashAccountType Type) : IRequest<Response<CashAccountDto>>;

public sealed class CreateCashAccountCommandHandler(ICashAccountRepository repository)
    : IRequestHandler<CreateCashAccountCommand, Response<CashAccountDto>>
{
    public async Task<Response<CashAccountDto>> Handle(CreateCashAccountCommand request, CancellationToken ct)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 100 || !Enum.IsDefined(request.Type))
            return Response<CashAccountDto>.Fail("1–100 karakterlik bir kasa adı ve geçerli bir kasa tipi girin.");

        var account = await repository.CreateAccountAsync(name, request.Type, ct);
        return account is null
            ? Response<CashAccountDto>.Fail("Bu adla bir kasa zaten tanımlı.", statusCode: 409)
            : Response<CashAccountDto>.Success(account);
    }
}

public sealed record DepositToCashAccountCommand(Guid CashAccountId, Guid RequestId, decimal Amount, string? Description)
    : IRequest<Response<Guid>>;

public sealed class DepositToCashAccountCommandHandler(ICashAccountRepository repository)
    : IRequestHandler<DepositToCashAccountCommand, Response<Guid>>
{
    public async Task<Response<Guid>> Handle(DepositToCashAccountCommand request, CancellationToken ct)
    {
        var description = request.Description?.Trim();
        if (request.CashAccountId == Guid.Empty || request.RequestId == Guid.Empty)
            return Response<Guid>.Fail("Geçerli bir kasa seçin.");

        if (request.Amount <= 0 || request.Amount > 9_999_999_999_999_999.99m || decimal.Round(request.Amount, 2) != request.Amount)
            return Response<Guid>.Fail("Para girişi tutarı sıfırdan büyük olmalı ve en fazla iki ondalık basamak içermelidir.");

        if (string.IsNullOrEmpty(description) || description.Length > 500)
            return Response<Guid>.Fail("1–500 karakterlik bir açıklama girin.");

        return await repository.DepositAsync(request.CashAccountId, request.RequestId, request.Amount, description, ct) switch
        {
            CashDepositResult.Saved => Response<Guid>.Success(request.CashAccountId),
            CashDepositResult.MissingAccount => Response<Guid>.Fail("Kasa bulunamadı.", statusCode: 404),
            _ => Response<Guid>.Fail("Bu işlem daha önce farklı bilgilerle kaydedilmiş.", statusCode: 409)
        };
    }
}
