namespace AutoElite.Application.Users.Authentication;

/// <summary>Tells the codes of an authenticator app from recovery codes, which the user enters in the same field.</summary>
public static class TwoFactorCodes
{
    /// <summary>The number of digits of a code from an authenticator app.</summary>
    public const int AppCodeLength = 6;

    /// <summary>Determines whether the code is six digits, as an authenticator app shows; spaces are ignored.</summary>
    /// <param name="code">The code the user entered.</param>
    public static bool IsAppCode(string code)
    {
        ArgumentNullException.ThrowIfNull(code);

        var digits = 0;
        foreach (var character in code)
        {
            if (char.IsWhiteSpace(character))
                continue;

            if (!char.IsAsciiDigit(character))
                return false;

            digits++;
        }

        return digits == AppCodeLength;
    }
}
