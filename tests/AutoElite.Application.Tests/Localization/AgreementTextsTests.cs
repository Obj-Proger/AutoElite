using System.Collections;
using System.Globalization;
using AutoElite.Application.Common.Localization;

namespace AutoElite.Application.Tests.Localization;

public class AgreementTextsTests
{
    private static Dictionary<string, string> ReadResources(CultureInfo culture) =>
        AgreementTexts.Resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!);

    [Theory]
    [InlineData("")]
    [InlineData("ru")]
    public void EveryLanguage_HasTheDefaultAgreementWithTheSchoolName(string cultureName)
    {
        var texts = ReadResources(cultureName.Length == 0 ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(cultureName));

        texts.Keys.Should().Equal(AgreementTexts.SignatureAgreement);
        texts[AgreementTexts.SignatureAgreement].Should().Contain("{0}").And.NotContain("{1}");
    }

    [Fact]
    public void Format_PutsTheSchoolNameIntoTheText()
    {
        var text = AgreementTexts.Format(AgreementTexts.SignatureAgreement, CultureInfo.GetCultureInfo("ru"), "Автошкола «Старт»");

        text.Should().StartWith("Соглашение").And.Contain("Автошкола «Старт»");
    }
}
