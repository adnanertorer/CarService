using Adoroid.CarService.Application.Features.Stock;

namespace Adoroid.CarService.API.Endpoints;

internal static class StockEndpointsMap
{
    private static readonly string[] Units = ["adet", "takım", "litre", "kg", "metre"];

    public static void MapStockEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/stock").RequireAuthorization();
        group.MapGet("/categories", (IStockRepository stock, CancellationToken ct) => stock.ListCategoriesAsync(ct));
        group.MapGet("/suppliers", (IStockRepository stock, CancellationToken ct) => stock.ListSuppliersAsync(ct));
        group.MapPost("/categories", (StockCategoryInput input, IStockRepository stock, CancellationToken ct) =>
            SaveCategoryAsync(null, input, stock, ct));
        group.MapPut("/categories/{id:guid}", (Guid id, StockCategoryInput input, IStockRepository stock, CancellationToken ct) =>
            SaveCategoryAsync(id, input, stock, ct));

        group.MapGet("/items", async (Guid? categoryId, string? q, int? page, bool? sellableOnly, IStockRepository stock, CancellationToken ct) =>
        {
            var pageNumber = page ?? 1;
            if (pageNumber < 1 || pageNumber > int.MaxValue / 25 || q?.Length > 150)
                return Results.Problem("Geçersiz stok filtreleri.", statusCode: 400);

            return Results.Ok(await stock.ListItemsAsync(categoryId, q?.Trim(), pageNumber, ct, sellableOnly == true));
        });
        group.MapPost("/items", (StockItemInput input, IStockRepository stock, CancellationToken ct) =>
            SaveItemAsync(null, input, stock, ct));
        group.MapPut("/items/{id:guid}", (Guid id, StockItemInput input, IStockRepository stock, CancellationToken ct) =>
            SaveItemAsync(id, input, stock, ct));
        group.MapGet("/items/{id:guid}/purchases", (Guid id, IStockRepository stock, CancellationToken ct) =>
            stock.ListPurchasesAsync(id, ct));
        group.MapPost("/items/{id:guid}/purchases", async (Guid id, StockPurchaseInput input, IStockRepository stock, CancellationToken ct) =>
        {
            if (input.RequestId == Guid.Empty || input.SupplierId == Guid.Empty || input.PackageCount is < 1 or > 1_000_000 ||
                input.PackageLitres is <= 0 or > 999_999_999_999.999m ||
                decimal.Round(input.PackageLitres, 3) != input.PackageLitres || !ValidPrice(input.PackagePrice))
                return Results.Problem("Tedarikçiyi, kutu hacmini, kutu adedini ve kutu başına alış fiyatını kontrol edin.", statusCode: 400);

            var error = await stock.ReceivePackagesAsync(id, input, ct);
            return error is null ? Results.NoContent() : Results.Problem(error, statusCode: 400);
        });
    }

    private static async Task<IResult> SaveCategoryAsync(Guid? id, StockCategoryInput input, IStockRepository stock, CancellationToken ct)
    {
        var name = input.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 80)
            return Results.Problem("Kategori adı 1–80 karakter olmalıdır.", statusCode: 400);

        var result = await stock.SaveCategoryAsync(id, name, ct);
        return result switch
        {
            StockCategorySaveResult.Missing => Results.Problem("Kategori bulunamadı.", statusCode: 404),
            StockCategorySaveResult.Duplicate => Results.Problem("Bu kategori zaten var.", statusCode: 409),
            _ => Results.NoContent()
        };
    }

    private static async Task<IResult> SaveItemAsync(Guid? id, StockItemInput input, IStockRepository stock, CancellationToken ct)
    {
        var name = input.Name?.Trim();
        var code = input.Code?.Trim();
        var brand = input.Brand?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 150 || code?.Length > 60 || brand?.Length > 80)
            return Results.Problem("Malzeme adını, kodunu ve markasını kontrol edin.", statusCode: 400);

        if (input.CategoryId == Guid.Empty || !Units.Contains(input.Unit) || (id.HasValue && input.Version is null))
            return Results.Problem("Geçerli bir kategori ve birim seçin.", statusCode: 400);

        if (input.Quantity is not decimal quantity || quantity < 0 || quantity > 999_999_999_999.999m ||
            decimal.Round(quantity, 3) != quantity || (input.Unit is "adet" or "takım" && decimal.Truncate(quantity) != quantity))
            return Results.Problem("Miktar 0 veya üzerinde olmalı. Adet ve takım için tam sayı girin.", statusCode: 400);

        if (input.SupplierId is null || input.SupplierId == Guid.Empty)
            return Results.Problem("Malzemenin tedarikçisini seçin.", statusCode: 400);

        var purchasePriceRequired = input.Unit != "litre";
        if (((purchasePriceRequired || input.PurchaseUnitPrice.HasValue) && !ValidPrice(input.PurchaseUnitPrice)) ||
            (input.IsSellable && !ValidPrice(input.SaleUnitPrice)))
            return Results.Problem("Birim fiyatı 0 veya üzerinde ve en fazla iki ondalık basamakla girin.", statusCode: 400);

        var result = await stock.SaveItemAsync(id, input with
        {
            Name = name,
            Code = string.IsNullOrEmpty(code) ? null : code,
            Brand = string.IsNullOrEmpty(brand) ? null : brand
        }, ct);
        return result switch
        {
            StockSaveResult.Saved => Results.NoContent(),
            StockSaveResult.MissingItem => Results.Problem("Malzeme bulunamadı.", statusCode: 404),
            StockSaveResult.MissingCategory => Results.Problem("Kategori bulunamadı.", statusCode: 400),
            StockSaveResult.MissingSupplier => Results.Problem("Tedarikçi bulunamadı.", statusCode: 400),
            StockSaveResult.PackageStock => Results.Problem("Paketle takip edilen malzemenin miktarı stok girişinden güncellenir.", statusCode: 400),
            StockSaveResult.UnitInUse => Results.Problem("Serviste kullanılmış malzemenin stok birimi değiştirilemez.", statusCode: 400),
            _ => Results.Problem("Malzeme başka bir işlemde güncellendi. Listeyi yenileyip tekrar deneyin.", statusCode: 409)
        };
    }

    private static bool ValidPrice(decimal? value) =>
        value is decimal price && price >= 0 && price <= 9_999_999_999_999_999.99m && decimal.Round(price, 2) == price;
}
