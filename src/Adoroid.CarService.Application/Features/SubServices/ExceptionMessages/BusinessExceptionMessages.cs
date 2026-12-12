namespace Adoroid.CarService.Application.Features.SubServices.ExceptionMessages;

public class BusinessExceptionMessages
{
    public const string CollectedServiceCannotChange = "Tahsilatı bulunan servisin işlemleri değiştirilemez.";
    public const string InvoicedServiceCannotChange = "Faturası oluşturulmuş servisin işlemleri değiştirilemez.";
    public const string CollectedServiceItemCannotBeDeleted = "Tahsilatı bulunan servisin işlemleri silinemez.";
    public const string CompanyNotFound = "Şirket kaydı bulunamadı.";
    public const string NotSellable = "Satışa açık stok malzemesi bulunamadı.";
    public const string InvalidUsageQuantity = "Kullanılan malzeme için birime uygun, sıfırdan büyük bir miktar girin.";
    public const string UsageTotalLimitExceeded = "Kullanılan malzemenin toplam tutarı kayıt sınırını aşıyor.";
    public const string UnitPurchasePriceRequired = "Stok kartında birim alış fiyatını tanımlayın.";
    public const string UsagePurchaseLimitExceeded = "Kullanılan malzemenin alış maliyeti kayıt sınırını aşıyor.";
    public const string CancelledServiceStock = "İptal edilmiş servis için stok düşülemez.";
    public const string NoRecordedStockUsage = "Stoktan düşülebilecek kayıtlı malzeme bulunamadı.";
    public const string NotFound = "Servis bulunamadı.";
    public const string AlreadyExists = "Bu servis zaten var.";
    public const string MainServiceNotFound = "Bu işlem için servis açılmamış";
    public const string EmployeeNotFound = "Çalışan bulunamadı";
    public const string YouAreNotAuthorized = "Bu listeyi görüntülemek için yetkiniz yok.";
}
