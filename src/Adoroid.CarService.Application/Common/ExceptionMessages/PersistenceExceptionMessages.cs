namespace Adoroid.CarService.Application.Common.ExceptionMessages;

public static class PersistenceExceptionMessages
{
    public const string ConcurrencyConflictTitle = "Kayıt değişti";
    public const string ConcurrencyConflict = "Kayıt başka bir işlemde güncellendi. Listeyi yenileyip tekrar deneyin.";
}
