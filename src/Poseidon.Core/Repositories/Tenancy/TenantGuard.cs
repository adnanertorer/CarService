namespace Poseidon.Core.Repositories.Tenancy;

internal static class TenantGuard
{
    public static bool IsEmpty<T>(T? value)
    {
        if (value is null)
            return true;

        if (value is string text)
            return string.IsNullOrEmpty(text);

        return EqualityComparer<T>.Default.Equals(value, default!);
    }

    public static bool AreEqual<T>(T? value1, T? value2) => EqualityComparer<T>.Default.Equals(value1, value2);
}
