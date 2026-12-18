using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using AutoElite.Application.Common.Localization;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.Localization;

public partial class NotificationTextsTests
{
    private static readonly IReadOnlyList<string> _names =
        [.. typeof(NotificationTexts).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetRawConstantValue()!)];

    private static readonly IReadOnlyList<string> _terms =
        [
            .. Enum.GetValues<ExamKind>().Select(kind => NotificationTexts.Term(kind).Key),
            .. Enum.GetValues<StateExamOutcome>().Select(outcome => NotificationTexts.Term(outcome).Key)
        ];

    private static readonly IReadOnlyList<string> _keys =
        [.. _names.Select(name => $"{name}.Title"), .. _names.Select(name => $"{name}.Body"), .. _terms];

    private static Dictionary<string, string> ReadResources(CultureInfo culture) =>
        NotificationTexts.Resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!);

    [GeneratedRegex(@"\{(\d+)(:[^}]*)?\}")]
    private static partial Regex PlaceholderPattern();

    /// <summary>The numbers of the placeholders; each language may format a value its own way.</summary>
    private static int[] Placeholders(string text) =>
    [
        .. PlaceholderPattern().Matches(text)
            .Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
            .Distinct()
            .Order()
    ];

    [Fact]
    public void English_HasATitleAndABodyForEveryNotification()
    {
        ReadResources(CultureInfo.InvariantCulture).Keys.Should().BeEquivalentTo(_keys);
    }

    [Theory]
    [InlineData("ru")]
    public void Translation_HasEveryTextWithTheSamePlaceholders(string cultureName)
    {
        var english = ReadResources(CultureInfo.InvariantCulture);
        var translation = ReadResources(CultureInfo.GetCultureInfo(cultureName));

        translation.Keys.Should().BeEquivalentTo(_keys);
        foreach (var key in _keys)
        {
            Placeholders(translation[key])
                .Should().Equal(Placeholders(english[key]), $"the {cultureName} text {key} fills the same values");
        }
    }

    [Fact]
    public void Titles_HaveNoPlaceholders()
    {
        var english = ReadResources(CultureInfo.InvariantCulture);

        foreach (var name in _names)
            Placeholders(english[$"{name}.Title"]).Should().BeEmpty($"the title of {name} is shown as it is");
    }

    [Theory]
    [InlineData("en")]
    [InlineData("ru")]
    public void Bodies_AreValidFormatStrings(string cultureName)
    {
        var culture = CultureInfo.GetCultureInfo(cultureName);
        var date = new DateTime(2026, 11, 12, 14, 30, 0);

        foreach (var name in _names)
        {
            var body = () => NotificationTexts.Body(name, culture, date, date, date, date);

            body.Should().NotThrow($"the {cultureName} body of {name} must format");
        }
    }

    [Fact]
    public void Body_WritesDatesAndTermsInTheLanguageOfTheRecipient()
    {
        var start = new DateTime(2026, 11, 12, 14, 30, 0);

        var kind = NotificationTexts.Term(ExamKind.Theory);
        const string name = NotificationTexts.ExamScheduled;

        var russian = NotificationTexts.Body(name, CultureInfo.GetCultureInfo("ru"), kind, "B-12", start);
        var english = NotificationTexts.Body(name, CultureInfo.GetCultureInfo("en"), kind, "B-12", start);

        russian.Should().Be("Теоретический экзамен группы «B-12» назначен на 12 ноября в 14:30.");
        english.Should().Be("Theory exam for group B-12 is scheduled for November 12 at 2:30 PM.");
    }

    [Fact]
    public void Body_FormatsTheAmountInTheCultureOfTheRecipient()
    {
        var money = NotificationTexts.Money(15000m, "RUB");

        var russian = NotificationTexts.Body(NotificationTexts.PaymentConfirmed, CultureInfo.GetCultureInfo("ru"), money, "AE-1");
        var english = NotificationTexts.Body(NotificationTexts.PaymentConfirmed, CultureInfo.GetCultureInfo("en"), money, "AE-1");

        var amount = 15000m.ToString("N0", CultureInfo.GetCultureInfo("ru"));
        russian.Should().Be($"Ваш платёж на сумму {amount}\u00A0₽ по договору AE-1 подтверждён.");
        english.Should().Be("Your payment of 15,000\u00A0₽ under contract AE-1 has been confirmed.");
    }

    [Theory]
    [InlineData(1500.5, "USD", "1,500.50\u00A0$")]
    [InlineData(200, "EUR", "200\u00A0€")]
    [InlineData(70, "KZT", "70\u00A0KZT")]
    public void Money_ShowsKopecksOnlyWhenTheAmountHasThem(decimal amount, string currency, string expected)
    {
        var text = NotificationTexts.Money(amount, currency).ToString(null, CultureInfo.GetCultureInfo("en"));

        text.Should().Be(expected);
    }
}
