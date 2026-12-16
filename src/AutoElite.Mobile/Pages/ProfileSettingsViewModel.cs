using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The profile of the school, a section of its settings: its name, description, phone and email, which the public site
/// and the messages to students show, and the time zone the lessons, reminders and reports keep.
/// </summary>
public sealed class ProfileSettingsViewModel : SettingsSectionViewModel
{
    // How much of the old description the page shows under a changed one.
    private const int WasLength = 40;

    private readonly SchoolAdministration _school;
    private IReadOnlyList<string> _zoneIds = [];

    /// <summary>Initializes a new instance of the <see cref="ProfileSettingsViewModel"/> class.</summary>
    /// <param name="school">The settings of the school.</param>
    public ProfileSettingsViewModel(SchoolAdministration school)
    {
        _school = school;
        Name = new SettingValue<string>(string.Empty, TextOf, Recount);
        Description = new SettingValue<string>(string.Empty, ShortTextOf, Recount);
        Phone = new SettingValue<string>(string.Empty, TextOf, Recount);
        Email = new SettingValue<string>(string.Empty, TextOf, Recount);
        Zone = new SettingValue<int>(-1, index => index >= 0 && index < Zones.Count ? Zones[index] : "—", Recount);
    }

    /// <summary>Gets the name of the school.</summary>
    public SettingValue<string> Name { get; }

    /// <summary>Gets the description of the school.</summary>
    public SettingValue<string> Description { get; }

    /// <summary>Gets the phone of the school.</summary>
    public SettingValue<string> Phone { get; }

    /// <summary>Gets the email of the school.</summary>
    public SettingValue<string> Email { get; }

    /// <summary>Gets the time zone of the school, by its position among <see cref="Zones"/>.</summary>
    public SettingValue<int> Zone { get; }

    /// <summary>Gets the time zones to choose from, in words.</summary>
    public IReadOnlyList<string> Zones
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <inheritdoc />
    protected override async Task<DateTimeOffset?> ReadAsync(CancellationToken cancellationToken)
    {
        var settings = await _school.ReadSettingsAsync(cancellationToken);
        var saved = settings.Value;
        _zoneIds = SettingsTexts.TimeZones(saved.TimeZoneId);
        Zones = [.. _zoneIds.Select(SettingsTexts.TimeZone)];
        Name.Reset(saved.Name ?? string.Empty);
        Description.Reset(saved.Description ?? string.Empty);
        Phone.Reset(saved.Phone ?? string.Empty);
        Email.Reset(saved.Email ?? string.Empty);
        Zone.Reset(saved.TimeZoneId is { } zone ? _zoneIds.ToList().IndexOf(zone) : -1);

        return settings.IsFromCache ? settings.SavedAt : null;
    }

    /// <inheritdoc />
    protected override int CountChanges() =>
        new[] { Name.IsChanged, Description.IsChanged, Phone.IsChanged, Email.IsChanged, Zone.IsChanged }.Count(isChanged => isChanged);

    /// <inheritdoc />
    protected override void CancelChanges()
    {
        Name.Cancel();
        Description.Cancel();
        Phone.Cancel();
        Email.Cancel();
        Zone.Cancel();
    }

    /// <inheritdoc />
    protected override string? Validate() =>
        string.IsNullOrWhiteSpace(Name.Value) ? AppTexts.Get("SchoolSettings.MissingName") : null;

    /// <inheritdoc />
    protected override Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _school.SaveProfileAsync(
            new UpdateSchoolProfileCommand
            {
                Name = Name.Value.Trim(),
                Description = Description.Value.Trim(),
                Phone = Phone.Value.Trim(),
                Email = Email.Value.Trim(),
                TimeZoneId = Zone.Value >= 0 && Zone.Value < _zoneIds.Count ? _zoneIds[Zone.Value] : null
            },
            cancellationToken);

    private static string TextOf(string text) => string.IsNullOrWhiteSpace(text) ? AppTexts.Get("Settings.WasEmpty") : text;

    private static string ShortTextOf(string text) =>
        text.Length > WasLength ? string.Concat(text.AsSpan(0, WasLength).TrimEnd(), "…") : TextOf(text);
}
