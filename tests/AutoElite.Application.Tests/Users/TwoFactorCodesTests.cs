using AutoElite.Application.Users.Authentication;
using AutoElite.Application.Users.TwoFactor;

namespace AutoElite.Application.Tests.Users;

public class TwoFactorCodesTests
{
    [Theory]
    [InlineData("123456", true)]
    [InlineData("123 456", true)]
    [InlineData(" 12 34 56 ", true)]
    [InlineData("12345", false)]
    [InlineData("1234567", false)]
    [InlineData("ABCD-EFGH", false)]
    [InlineData("١٢٣٤٥٦", false)]
    [InlineData("", false)]
    public void IsAppCode_TellsTheAppCodeFromARecoveryCode(string code, bool expected)
    {
        TwoFactorCodes.IsAppCode(code).Should().Be(expected);
    }

    [Fact]
    public void AuthenticatorUri_EscapesTheSchoolNameAndTheEmail()
    {
        var uri = AuthenticatorUris.Create("Автошкола «Старт»", "a+b@example.com", "JBSWY3DPEHPK3PXP");

        uri.Should().Be(
            "otpauth://totp/%D0%90%D0%B2%D1%82%D0%BE%D1%88%D0%BA%D0%BE%D0%BB%D0%B0%20%C2%AB%D0%A1%D1%82%D0%B0%D1%80%D1%82%C2%BB"
            + ":a%2Bb%40example.com?secret=JBSWY3DPEHPK3PXP"
            + "&issuer=%D0%90%D0%B2%D1%82%D0%BE%D1%88%D0%BA%D0%BE%D0%BB%D0%B0%20%C2%AB%D0%A1%D1%82%D0%B0%D1%80%D1%82%C2%BB"
            + "&algorithm=SHA1&digits=6&period=30");
    }
}
