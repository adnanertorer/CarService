namespace Adoroid.CarService.Application.Features.Stock.ExceptionMessages;

public static class BusinessExceptionMessages
{
    public const string InvalidVatRate = "KDV oranı %1, %10 veya %20 olmalıdır. Dahil seçeneği için KDV oranı seçin.";
    public const string InvalidVatAmount = "Girdiğiniz KDV tutarı seçilen oran ve fiyat üzerinden hesaplanan KDV ile eşleşmelidir.";
    public const string InvalidInvoice = "Fatura tarihini ve tedarikçi fatura numarasını kontrol edin.";
    public const string PurchaseNotFound = "Mal alım kaydı bulunamadı.";
    public const string InvalidStockReturn = "İade miktarı sıfırdan büyük olmalı ve açıklama 250 karakteri aşmamalıdır.";
    public const string InsufficientReturnStock = "İade miktarı bu alımdan kalan kullanılabilir stok miktarını aşamaz.";
    public const string StockReturnRequestConflict = "Bu iade işlem numarası daha önce farklı bilgilerle kullanılmış.";
    public const string StockReturnNotFound = "Stok iade faturası bulunamadı.";
    public const string ReturnRefundAlreadyRecorded = "Bu stok iadesinin para iadesi zaten kasaya işlendi.";
    public const string ReturnRefundAccountRequired = "Para iadesini aldığınız kasayı seçin.";
    public const string NoReturnRefundDue = "Bu iade için kasaya işlenecek bir tutar yok.";
    public const string InvalidHistoricalPurchasePayment = "Kasa hesabı, ödeme tarihi ve açıklamayı kontrol edin.";
    public const string PurchaseAlreadyPaid = "Bu alımın kasa hareketi zaten var.";
    public const string NoPurchasePaymentDue = "Bu kayıtta kasaya işlenecek bir alım tutarı yok.";
    public const string InvalidCategoryName = "Kategori adı 1–80 karakter olmalıdır.";
    public const string CategoryNotFound = "Kategori bulunamadı.";
    public const string DuplicateCategory = "Bu kategori zaten var.";
    public const string InvalidFilters = "Geçersiz stok filtreleri.";
    public const string InvalidItemDetails = "Malzeme adını, kodunu ve markasını kontrol edin.";
    public const string InvalidItemSelection = "Geçerli bir kategori ve birim seçin.";
    public const string InvalidUnitPrice = "Birim fiyatı 0 veya üzerinde ve en fazla iki ondalık basamakla girin.";
    public const string InvalidPurchaseDetails = "Tedarikçiyi, miktarı, alış tutarını ve açıklamayı kontrol edin.";
    public const string InvalidReportingPeriod = "Rapor tarihi ve sayfa numarasını kontrol edin.";
    public const string ItemNotFound = "Stok malzemesi bulunamadı.";
    public const string InvalidUnitQuantity = "Stok birimine uygun miktar girin.";
    public const string InvalidCarton = "Koli alımı litre veya adet birimindeki malzemelerde yapılabilir. Koli adedini ve koli içindeki miktarı kontrol edin.";
    public const string PaymentLimitExceeded = "Toplam ödeme kayıt sınırını aşıyor.";
    public const string PaymentAccountRequired = "Ödemenin yapıldığı kasayı seçin.";
    public const string SupplierNotFound = "Tedarikçi bulunamadı.";
    public const string StockLimitExceeded = "Toplam stok miktarı kayıt sınırını aşıyor.";
    public const string LegacyValuationRequired = "Mevcut stok bakiyesini taşımak için alım ekranında açılış tedarikçisini ve birim alış fiyatını girin.";
    public const string SalePriceRequired = "Satış yapılabilir malzemeler için birim satış fiyatı girin.";
    public const string SalePriceNotAllowed = "Birim satış fiyatı yalnızca satış yapılabilir malzemelere girilebilir.";
    public const string LegacyValuationLimitExceeded = "Mevcut stok bakiyesinin alış tutarı kayıt sınırını aşıyor.";
    public const string UsagePurchaseLimitExceeded = "Kullanılan malzemenin alış maliyeti kayıt sınırını aşıyor.";
    public const string StockChanged = "Stok başka bir işlemde değişti. Listeyi yenileyip tekrar deneyin.";
    public const string PurchaseRequestConflict = "Bu stok giriş numarası daha önce kullanıldı.";
    public const string ItemOrUnitNotFound = "Stok malzemesi veya kayıtlı birimi bulunamadı.";
    public const string InsufficientStock = "Bu işlem için stokta yeterli malzeme yok.";
    public const string ReturnLimitExceeded = "İade sonrası stok miktarı kayıt sınırını aşıyor.";
    public const string InsufficientBatchBalance = "Paket bakiyesi yetersiz. Stok girişlerini kontrol edin.";
    public const string QuantityManagedByPurchases = "Miktar stok alımı veya servis kullanımıyla güncellenir. Alım kaydı olan malzemenin birimi sabittir.";
    public const string UnitInUse = "Serviste kullanılmış malzemenin stok birimi değiştirilemez.";
    public const string ItemChanged = "Malzeme başka bir işlemde güncellendi. Listeyi yenileyip tekrar deneyin.";
}
