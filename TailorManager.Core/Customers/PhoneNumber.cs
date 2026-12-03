namespace TailorManager.Core;

// A phone number compared by its digits (§4): "+47 987 65 432", "004798765432" and "98765432" are the same number.
public static class PhoneNumber
{
    public static string Digits(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length == 12 && digits.StartsWith("0047"))
        {
            return digits[4..];
        }
        if (digits.Length == 10 && digits.StartsWith("47"))
        {
            return digits[2..];
        }
        return digits;
    }
}
