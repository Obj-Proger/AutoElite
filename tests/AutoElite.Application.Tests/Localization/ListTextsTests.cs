using System.Collections;
using System.Globalization;
using System.Resources;
using AutoElite.Application.Common.Localization;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.Localization;

public class ListTextsTests
{
    private static readonly ResourceManager _resources =
        new("AutoElite.Application.Common.Localization.ListTexts", typeof(SupportedLanguages).Assembly);

    private static readonly IReadOnlyList<string> _keys =
        [
            .. BuiltInListItems.All.Select(item => $"{item.List}.{item.Code}"),
            .. BuiltInScheduleTemplates.All.Select(template => $"ScheduleTemplates.{template.Code}"),
        ];

    private static Dictionary<string, string> ReadResources(CultureInfo culture) =>
        _resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!);

    [Fact]
    public void English_NamesEveryBuiltInItemAndNothingElse()
    {
        ReadResources(CultureInfo.InvariantCulture).Keys.Should().BeEquivalentTo(_keys);
    }

    [Fact]
    public void EverySupportedLanguage_NamesEveryBuiltInItem()
    {
        foreach (var culture in SupportedLanguages.Cultures.Where(culture => culture.TwoLetterISOLanguageName != "en"))
        {
            var translation = ReadResources(culture);

            translation.Keys.Should().BeEquivalentTo(_keys, $"the {culture.Name} names cover the built-in items");
            translation.Values.Should().NotContain(value => string.IsNullOrWhiteSpace(value));
        }
    }

    [Fact]
    public void BuiltInItems_HaveUniqueIdsAndCodesWithinAList()
    {
        BuiltInListItems.All.Select(item => item.Id).Should().OnlyHaveUniqueItems();
        BuiltInListItems.All.GroupBy(item => item.List)
            .Should().AllSatisfy(list => list.Select(item => item.Code).Should().OnlyHaveUniqueItems());
    }
}
