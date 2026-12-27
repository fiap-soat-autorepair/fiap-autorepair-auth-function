namespace Fiap.AutoRepair.Auth.Application.Commons;

public static class LoggingExtensions
{
    private const int VISIBLE_SUFFIX = 2;

    public static string SanitizeForLog(this string value) =>
        value.Replace("\r", string.Empty).Replace("\n", string.Empty);

    public static string MaskCpf(this string cpf)
    {
        var sanitized = cpf.SanitizeForLog();
        return sanitized.Length <= VISIBLE_SUFFIX
            ? "***"
            : $"***{sanitized[^VISIBLE_SUFFIX..]}";
    }
}
