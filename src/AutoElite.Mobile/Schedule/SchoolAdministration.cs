using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// The settings of the school for its administrator: the sections of the settings, the lists of the school and what
/// each role may do. They are read from the API and kept on the device, so that they can be looked at without a
/// network; changing them needs one.
/// </summary>
/// <param name="cache">Keeps what was read on the device.</param>
/// <param name="createApi">Creates a client of the API.</param>
public sealed class SchoolAdministration(OfflineCache cache, Func<AutoEliteApiClient> createApi)
{
    /// <summary>Reads the settings of the school.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The settings, from the API or as last read.</returns>
    public Task<Cached<SchoolSettingsDetails>> ReadSettingsAsync(CancellationToken cancellationToken) =>
        cache.GetAsync(
            "settings",
            token => createApi().Api.V1.Settings.GetAsync(cancellationToken: token),
            SchoolSettingsDetails.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Saves the profile of the school: its name, description, contacts and time zone.</summary>
    /// <param name="profile">The profile.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the profile is saved.</returns>
    public Task SaveProfileAsync(UpdateSchoolProfileCommand profile, CancellationToken cancellationToken) =>
        createApi().Api.V1.Settings.Profile.PutAsync(profile, cancellationToken: cancellationToken);

    /// <summary>Saves the currency and the payment methods the school accepts.</summary>
    /// <param name="money">The section of the contract and money.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the section is saved.</returns>
    public Task SaveMoneyAsync(UpdateMoneySettingsCommand money, CancellationToken cancellationToken) =>
        createApi().Api.V1.Settings.Money.PutAsync(money, cancellationToken: cancellationToken);

    /// <summary>Saves the rules of the practice: cancellation, reminders and the quality of instruction.</summary>
    /// <param name="practice">The section of the practice.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the section is saved.</returns>
    public Task SavePracticeAsync(UpdatePracticeSettingsCommand practice, CancellationToken cancellationToken) =>
        createApi().Api.V1.Settings.Practice.PutAsync(practice, cancellationToken: cancellationToken);

    /// <summary>Reads the rules of booking driving lessons, of missed lessons and of the waiting list.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The rules, from the API or as last read.</returns>
    public Task<Cached<PracticeRulesDetails>> ReadPracticeRulesAsync(CancellationToken cancellationToken) =>
        cache.GetAsync(
            "settings/practice-rules",
            token => createApi().Api.V1.Settings.PracticeRules.GetAsync(cancellationToken: token),
            PracticeRulesDetails.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Saves the rules of booking driving lessons, of missed lessons and of the waiting list.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the rules are saved.</returns>
    public Task SavePracticeRulesAsync(PracticeRulesDetails rules, CancellationToken cancellationToken) =>
        createApi().Api.V1.Settings.PracticeRules.PutAsync(rules, cancellationToken: cancellationToken);

    /// <summary>Reads the additional services the school sells, the hidden ones included.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The services, from the API or as last read.</returns>
    public async Task<IReadOnlyList<AdditionalServiceDetails>> ReadServicesAsync(CancellationToken cancellationToken) =>
        (await cache.GetAsync(
            "settings/pricing",
            token => createApi().Api.V1.Pricing.GetAsync(cancellationToken: token),
            PricingCatalogs.CreateFromDiscriminatorValue,
            cancellationToken)).Value.Services ?? [];

    /// <summary>Reads the items of a list of the school with how many records use each.</summary>
    /// <param name="list">The list.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Every item in the order of the list, from the API or as last read.</returns>
    public Task<Cached<IReadOnlyList<ListItemDetails>>> ReadListAsync(SchoolList list, CancellationToken cancellationToken) =>
        cache.GetListAsync(
            $"lists/{list}/items",
            token => createApi().Api.V1.Lists[list.ToString()].GetAsync(cancellationToken: token),
            ListItemDetails.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Adds an item at the end of a list.</summary>
    /// <param name="list">The list.</param>
    /// <param name="name">The name of the item.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the item is added.</returns>
    public Task AddItemAsync(SchoolList list, string name, CancellationToken cancellationToken) =>
        createApi().Api.V1.Lists[list.ToString()].Items.PostAsync(new AddListItemCommand { Name = name }, cancellationToken: cancellationToken);

    /// <summary>Renames an item; a built-in item gets its standard name back without a name.</summary>
    /// <param name="list">The list.</param>
    /// <param name="itemId">The item.</param>
    /// <param name="name">The new name, or <see langword="null"/> for the standard one.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the item is renamed.</returns>
    public Task RenameItemAsync(SchoolList list, Guid itemId, string? name, CancellationToken cancellationToken) =>
        createApi().Api.V1.Lists[list.ToString()].Items[itemId]
            .PutAsync(new RenameListItemCommand { Name = name }, cancellationToken: cancellationToken);

    /// <summary>Hides an item from new records, or shows it again.</summary>
    /// <param name="list">The list.</param>
    /// <param name="itemId">The item.</param>
    /// <param name="isHidden">Whether the item is to be hidden.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the item is hidden or shown.</returns>
    public Task SetHiddenAsync(SchoolList list, Guid itemId, bool isHidden, CancellationToken cancellationToken)
    {
        var item = createApi().Api.V1.Lists[list.ToString()].Items[itemId];

        return isHidden
            ? item.Hide.PostAsync(cancellationToken: cancellationToken)
            : item.Show.PostAsync(cancellationToken: cancellationToken);
    }

    /// <summary>Deletes an item that no record uses.</summary>
    /// <param name="list">The list.</param>
    /// <param name="itemId">The item.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the item is deleted.</returns>
    public Task DeleteItemAsync(SchoolList list, Guid itemId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Lists[list.ToString()].Items[itemId].DeleteAsync(cancellationToken: cancellationToken);

    /// <summary>Puts the items of a list in a new order.</summary>
    /// <param name="list">The list.</param>
    /// <param name="itemIds">Every item of the list, in the new order.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the order is saved.</returns>
    public Task ReorderAsync(SchoolList list, IEnumerable<Guid> itemIds, CancellationToken cancellationToken) =>
        createApi().Api.V1.Lists[list.ToString()].Order.PutAsync(
            new ReorderListItemsCommand { ItemIds = [.. itemIds.Cast<Guid?>()] }, cancellationToken: cancellationToken);

    /// <summary>Reads what each role may do.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The permissions with the roles they apply to, from the API or as last read.</returns>
    public Task<Cached<RolePermissionMatrix>> ReadPermissionsAsync(CancellationToken cancellationToken) =>
        cache.GetAsync(
            "settings/permissions",
            token => createApi().Api.V1.Settings.Permissions.GetAsync(cancellationToken: token),
            RolePermissionMatrix.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Saves changes of what roles may do.</summary>
    /// <param name="changes">The changes.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the changes are saved.</returns>
    public Task SavePermissionsAsync(IEnumerable<RolePermissionChange> changes, CancellationToken cancellationToken) =>
        createApi().Api.V1.Settings.Permissions.PutAsync(
            new UpdateRolePermissionsCommand { Changes = [.. changes] }, cancellationToken: cancellationToken);
}
