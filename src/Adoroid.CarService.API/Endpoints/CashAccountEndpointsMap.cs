using Adoroid.CarService.API.Extensions;
using Adoroid.CarService.Application.Features.CashAccounts;

namespace Adoroid.CarService.API.Endpoints;

internal static class CashAccountEndpointsMap
{
    private const string Path = "/api/cash";
    private static readonly TimeZoneInfo ReportTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public static void MapCashAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPoseidonCommand<CreateCashAccountCommand, CashAccountDto>(Path + "/accounts").RequireAuthorization();
        endpoints.MapPoseidonCommand<DepositToCashAccountCommand, Guid>(Path + "/deposits").RequireAuthorization();

        var group = endpoints.MapGroup(Path).RequireAuthorization();
        group.MapGet("/accounts", (ICashAccountRepository repository, CancellationToken ct) => repository.ListAccountsAsync(ct));
        group.MapGet("/statement", GetStatementAsync);
    }

    private static async Task<IResult> GetStatementAsync(Guid? accountId, DateOnly? from, DateOnly? to, int? page,
        ICashAccountRepository repository, CancellationToken ct)
    {
        var pageNumber = page ?? 1;
        var earliestDate = new DateOnly(1900, 1, 1);
        if (pageNumber < 1 || pageNumber > int.MaxValue / 25 ||
            from < earliestDate || to < earliestDate || to == DateOnly.MaxValue || from > to)
            return Results.Problem("Kasa raporu tarih aralığını ve sayfa numarasını kontrol edin.", statusCode: 400);

        var statement = await repository.ReadStatementAsync(accountId, StartOfDay(from), StartOfDay(to?.AddDays(1)), pageNumber, ct);
        return statement is null ? Results.Problem("Kasa bulunamadı.", statusCode: 404) : Results.Ok(statement);
    }

    private static DateTimeOffset? StartOfDay(DateOnly? day) => day is null ? null :
        new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(day.Value.ToDateTime(TimeOnly.MinValue), ReportTimeZone));
}
