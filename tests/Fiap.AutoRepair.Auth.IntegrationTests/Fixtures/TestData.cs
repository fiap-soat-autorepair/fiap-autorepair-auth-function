namespace Fiap.AutoRepair.Auth.IntegrationTests.Fixtures;

public static class TestData
{
    public static string Cpf()
    {
        var digits = new int[11];

        do
        {
            for (var i = 0; i < 9; i++)
                digits[i] = Random.Shared.Next(10);
        }
        while (digits.Take(9).Distinct().Count() == 1);

        digits[9] = CheckDigit(digits, 9);
        digits[10] = CheckDigit(digits, 10);

        return string.Concat(digits);
    }

    public static string Phone() =>
        Random.Shared.NextInt64(10_000_000_000, 100_000_000_000).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static int CheckDigit(int[] digits, int length)
    {
        var sum = 0;
        for (var i = 0; i < length; i++)
            sum += digits[i] * (length + 1 - i);

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
