namespace Adoroid.CarService.Application.Features.MainServices.ExceptionMessages;

public class BusinessExceptionMessages
{
    public const string InvalidInvoiceOptions = "KDV dahil ya da hariç seçeneğini ve her hizmet kalemi için %1, %10 veya %20 oranını seçin.";
    public const string InvoiceItemsChanged = "Servis kalemleri değişti. Kalemleri yeniden yükleyip KDV oranlarını kontrol edin.";
    public const string InvoiceRequiresCompletion = "Fatura yalnızca servis tamamlanırken oluşturulabilir.";
    public const string InvoiceAlreadyIssued = "Bu servis için farklı seçeneklerle bir fatura oluşturulmuş.";
    public const string InvoicedServiceCannotChange = "Faturası oluşturulmuş servisin araç, tarih veya durum bilgisi değiştirilemez.";
    public const string InvoicedServiceCannotBeDeleted = "Faturası oluşturulmuş servis silinemez.";
    public const string InvoicePartiesMissing = "Fatura için servis şirketi ve müşteri bilgileri bulunmalıdır.";
    public const string InvoiceLinesInvalid = "Fatura için en az bir hizmet satırı ve geçerli satır tutarları gerekir.";
    public const string InvoiceTotalLimitExceeded = "Fatura toplamı kaydedilebilecek tutar sınırını aşıyor.";
    public const string InvoiceNotFound = "Servis faturası bulunamadı.";
    public const string CollectedServiceCannotBeReopened = "Tahsilat yapılmış servis yeniden açılamaz veya iptal edilemez.";
    public const string CollectedServiceCannotBeDeleted = "Tahsilatı bulunan servis silinemez.";
    public const string NotFound = "Servis bulunamadı.";
    public const string AlreadyExists = "Bu servis zaten var.";
    public const string VehicleNotFound = "Araç sistemde kayıtlı değil";
    public const string VehicleUserNotFound = "Araç sahibi sistemde kayıtlı değil";
    public const string MainServiceUpdateError = "Servis güncellenirken bir hata oluştu. Lütfen daha sonra tekrar deneyin.";
    public const string NewServiceDateBeforeOld = "Yeni servis tarihi eski tarihten önce olamaz.";
}
