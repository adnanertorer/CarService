namespace Adoroid.CarService.Application.Features.CashAccounts.ExceptionMessages;

public class BusinessExceptionMessages
{
    public const string InvalidReportingPeriod = "Kasa raporu tarih aralığını ve sayfa numarasını kontrol edin.";
    public const string InvalidCollection = "Kasa, tahsilat tutarı ve açıklamayı kontrol edin.";
    public const string InvalidCollectionDate = "Geçerli bir tahsilat tarihi girin.";
    public const string ExistingPaymentNotAvailable = "Seçilen cari tahsilat bu servise bağlanamıyor. Tahsilat tarihini ve tutarını kontrol edin.";
    public const string ServiceNotFound = "Servis kaydı bulunamadı.";
    public const string CollectionRequestConflict = "Bu işlem numarası daha önce farklı bilgilerle kullanıldı.";
    public const string ServiceMustBeCompleted = "Tahsilat yalnızca tamamlanmış servise kaydedilebilir.";
    public const string CollectionExceedsDue = "Tahsilat tutarı servisin kalan borcunu aşamaz.";
    public const string ServiceChargeNotFound = "Servisin cari borç kaydı bulunamadı.";
    public const string ServiceChanged = "Servis başka bir işlemde güncellendi. Listeyi yenileyip tekrar deneyin.";
    public const string CollectionChanged = "Tahsilat aynı anda güncellendi. Listeyi yenileyip tekrar deneyin.";
    public const string AccountAlreadyExists = "Bu adla bir kasa zaten tanımlı.";
    public const string One_To_Hundred_Character_Name_And_Valid_Type = "1–100 karakterlik bir kasa adı ve geçerli bir kasa tipi girin.";
    public const string PleaseSelectAValidCashAccount = "Lütfen geçerli bir kasa seçin.";
    public const string AmountMustBeGreaterThanZeroAndHaveAtMostTwoDecimalPlaces = "Para girişi tutarı sıfırdan büyük olmalı ve en fazla iki ondalık basamak içermelidir.";
    public const string DescriptionMustBeBetweenOneAndFiveHundredCharacters = "1–500 karakterlik bir açıklama girin.";
    public const string CashAccountNotFound = "Kasa bulunamadı.";
    public const string ThisTransactionHasAlreadyBeenRecordedWithDifferentInformation = "Bu işlem daha önce farklı bilgilerle kaydedilmiş.";
}
