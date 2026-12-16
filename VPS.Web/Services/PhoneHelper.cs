namespace VPS.Web.Services;

public static class PhoneHelper
{
    /// <summary>
    /// Приводит телефон к виду +7 (900) 555-01-01.
    /// Принимает 10 цифр или 11 цифр, начинающихся с 7 или 8.
    /// </summary>
    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = "";
        if (string.IsNullOrWhiteSpace(input)) return false;

        var digits = new string(input.Where(c => c is >= '0' and <= '9').ToArray());

        if (digits.Length == 11 && (digits[0] == '7' || digits[0] == '8'))
            digits = digits[1..];
        else if (digits.Length != 10)
            return false;

        normalized = $"+7 ({digits[..3]}) {digits.Substring(3, 3)}-{digits.Substring(6, 2)}-{digits.Substring(8, 2)}";
        return true;
    }
}