using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A list of the school, such as the sources of leads, with its items in the order the forms offer them. Tapping an
/// item renames it, moves it up or down, hides or shows it, or deletes it when no record uses it; a new item goes at
/// the end. Each change is saved at once and needs a network.
/// </summary>
public sealed class SchoolListViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="SchoolList"/>.</summary>
    public const string ListParameter = "list";

    private readonly SchoolAdministration _school;
    private SchoolList _list;
    private List<ListItemDetails> _items = [];

    /// <summary>Initializes a new instance of the <see cref="SchoolListViewModel"/> class.</summary>
    /// <param name="school">The settings of the school.</param>
    public SchoolListViewModel(SchoolAdministration school)
    {
        _school = school;
        AddCommand = new Command(async () => await AddAsync(), () => !IsBusy);
    }

    /// <summary>Gets the name of the list.</summary>
    public string Title
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets what the list is for.</summary>
    public string Lead
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the items of the list.</summary>
    public IReadOnlyList<ListItemRow> Items
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets or sets the name of a new item, as typed.</summary>
    public string NewName
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the placeholder of a new item, such as «Новый источник».</summary>
    public string NewPlaceholder
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets why the list could not be read or changed, or when it was read without a network.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether a change is being saved.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                AddCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that adds an item at the end of the list.</summary>
    public Command AddCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(ListParameter, out var value) || value is not SchoolList list)
            return;

        _list = list;
        Title = SettingsTexts.ListName(list);
        Lead = SettingsTexts.ListLead(list);
        NewPlaceholder = SettingsTexts.NewItem(list);
    }

    /// <summary>Reads the items from the API or, without a network, from the device.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var items = await _school.ReadListAsync(_list, CancellationToken.None);
            _items = [.. items.Value.Where(item => item.Id is not null)];
            Items = [.. _items.Select(Row)];
            Message = items.IsFromCache
                ? AppTexts.Format("Settings.Offline", items.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            Message = ProblemTexts.Of(exception);
        }
    }

    private ListItemRow Row(ListItemDetails item)
    {
        string[] badges =
        [
            .. item.IsSystem == true ? [AppTexts.Get("Lists.System")] : Array.Empty<string>(),
            .. item.IsBuiltIn != true ? [AppTexts.Get("Lists.Added")] : Array.Empty<string>(),
            .. item.IsHidden == true ? [AppTexts.Get("Lists.Hidden")] : Array.Empty<string>()
        ];
        var usage = item.UsageCount is > 0
            ? _list is SchoolList.LeadSources or SchoolList.LostReasons
                ? AppTexts.Format("Lists.UsedBy", item.UsageCount.Value)
                : AppTexts.Format("Lists.InRecords", item.UsageCount.Value)
            : AppTexts.Get("Lists.NotUsed");

        return new ListItemRow(
            item.Name ?? string.Empty,
            string.Join(" · ", badges.Append(usage)),
            item.IsHidden == true,
            new Command(async () => await ChooseAsync(item)));
    }

    // What the administrator does with an item; only what the item allows is offered.
    private async Task ChooseAsync(ListItemDetails item)
    {
        var index = _items.IndexOf(item);
        var rename = AppTexts.Get("Lists.Rename");
        var up = AppTexts.Get("Lists.Up");
        var down = AppTexts.Get("Lists.Down");
        var hide = AppTexts.Get("Lists.Hide");
        var show = AppTexts.Get("Lists.Show");
        var delete = item.IsSystem != true && item.UsageCount is not > 0 ? AppTexts.Get("Lists.Delete") : null;
        var choices = new List<string> { rename };
        if (index > 0)
            choices.Add(up);

        if (index < _items.Count - 1)
            choices.Add(down);

        if (item.IsSystem != true)
            choices.Add(item.IsHidden == true ? show : hide);

        var choice = await Shell.Current.DisplayActionSheetAsync(item.Name, AppTexts.Get("Common.Cancel"), delete, [.. choices]);
        var id = item.Id!.Value;
        if (choice == rename)
            await RenameAsync(item);
        else if (choice == up)
            await MoveAsync(index, index - 1);
        else if (choice == down)
            await MoveAsync(index, index + 1);
        else if (choice == hide || choice == show)
            await ChangeAsync(token => _school.SetHiddenAsync(_list, id, choice == hide, token));
        else if (delete is not null && choice == delete)
            await ChangeAsync(token => _school.DeleteItemAsync(_list, id, token));
    }

    // A cleared name gives a built-in item its standard name back.
    private async Task RenameAsync(ListItemDetails item)
    {
        var name = await Shell.Current.DisplayPromptAsync(
            AppTexts.Get("Lists.Rename"),
            item.IsBuiltIn == true ? AppTexts.Format("Lists.RenameBuiltIn", item.DefaultName) : AppTexts.Get("Lists.Name"),
            AppTexts.Get("Lists.Done"),
            AppTexts.Get("Common.Cancel"),
            maxLength: 100,
            initialValue: item.Name);
        if (name is null || (item.IsBuiltIn != true && string.IsNullOrWhiteSpace(name)))
            return;

        var id = item.Id!.Value;
        await ChangeAsync(token => _school.RenameItemAsync(_list, id, string.IsNullOrWhiteSpace(name) ? null : name.Trim(), token));
    }

    private async Task MoveAsync(int from, int to)
    {
        var order = _items.Select(item => item.Id!.Value).ToList();
        (order[from], order[to]) = (order[to], order[from]);

        await ChangeAsync(token => _school.ReorderAsync(_list, order, token));
    }

    private async Task AddAsync()
    {
        if (string.IsNullOrWhiteSpace(NewName))
            return;

        var name = NewName.Trim();
        if (await ChangeAsync(token => _school.AddItemAsync(_list, name, token)))
            NewName = string.Empty;
    }

    // Saves a change and reads the list again; a failure is told above the list.
    private async Task<bool> ChangeAsync(Func<CancellationToken, Task> change)
    {
        IsBusy = true;
        try
        {
            await change(CancellationToken.None);
            await LoadAsync();

            return true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);

            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }
}

/// <summary>An item of a list of the school as a row: its name, what it is and how many records use it.</summary>
/// <param name="Name">The name of the item.</param>
/// <param name="Details">Such as «добавлен школой · 3 заявки».</param>
/// <param name="IsHidden">Whether new records no longer offer it.</param>
/// <param name="Command">What tapping the item does.</param>
public sealed record ListItemRow(string Name, string Details, bool IsHidden, Command Command);
