using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Client.Realtime;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A chat: its latest messages, the earliest first and the user's own on the right, with their files, from the API or,
/// without a network, from the device; the messages the user sent that wait in the offline queue; and sending a
/// message, with up to ten files, which need the network. A new message of the chat reads it again at once, and the
/// messages shown count as read. The user deletes their own messages, turns the notifications of the chat off and
/// leaves a group chat; an instructor opens the progress of the student of a personal chat.
/// </summary>
public sealed class ChatViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The navigation parameter that carries the <see cref="ChatRequest"/>.</summary>
    public const string ChatParameter = "chat";

    // The files one message carries at most, as the API allows.
    private const int MaxFiles = 10;

    private readonly Chats _chats;
    private readonly DocumentFiles _documentFiles;
    private readonly UserSession _session;
    private readonly OfflineQueue _queue;
    private readonly OfflineSynchronizer _synchronizer;
    private readonly RealtimeConnection _realtime;
    // The largest picture shown in a message rather than offered as a file only.
    private const long MaxPictureBytes = 10 * 1024 * 1024;

    private readonly Dictionary<Guid, DocumentItem> _files = [];

    // The pictures attached to the messages, downloaded to the cache, by their documents.
    private readonly Dictionary<Guid, string> _images = [];
    private readonly List<(Guid DocumentId, string Name)> _pending = [];
    private Guid _chatId;
    private bool _isGroup;
    private bool _isMuted;
    private Guid? _counterpartId;
    private bool _isInstructor;

    /// <summary>Initializes a new instance of the <see cref="ChatViewModel"/> class.</summary>
    /// <param name="chats">The chats.</param>
    /// <param name="files">Opens the files of the messages.</param>
    /// <param name="session">The user, whose messages stand on the right.</param>
    /// <param name="queue">The messages that wait to be sent.</param>
    /// <param name="synchronizer">Sends the messages.</param>
    /// <param name="realtime">The connection through which new messages arrive at once.</param>
    public ChatViewModel(
        Chats chats,
        DocumentFiles files,
        UserSession session,
        OfflineQueue queue,
        OfflineSynchronizer synchronizer,
        RealtimeConnection realtime)
    {
        _chats = chats;
        _documentFiles = files;
        _session = session;
        _queue = queue;
        _synchronizer = synchronizer;
        _realtime = realtime;
        SendCommand = new Command(async () => await SendAsync(), () => !IsBusy && (!string.IsNullOrWhiteSpace(Text) || _pending.Count > 0));
        AttachCommand = new Command(async () => await AttachAsync(), () => !IsBusy);
        ActionsCommand = new Command(async () => await ShowActionsAsync());
    }

    /// <summary>Gets the title of the chat: the full name of the other person of a personal chat.</summary>
    public string Title
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>
    /// Gets the title of the page, which the bar of the page keeps short: the surname and initials of the other person of
    /// a personal chat, such as "Кузнецов А. П.", or the title of a group chat.
    /// </summary>
    public string PageTitle
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the chat shown, as it was opened, or <see langword="null"/> before one is.</summary>
    public ChatRequest? Request { get; private set; }

    /// <summary>Gets a value indicating whether the chat is the chat of a group, shown with the icon of a group.</summary>
    public bool IsGroup
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(IsNotGroup));
        }
    }

    /// <summary>Gets the profile photo of the other person of a personal chat, if any, shown in place of the initials.</summary>
    public Guid? PhotoId
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the chat is not a group's, shown with the initials of its title.</summary>
    public bool IsNotGroup => !IsGroup;

    /// <summary>Gets a value indicating whether the full name of the person stands over the messages, as the bar shortens it.</summary>
    public bool ShowsFullName
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the messages, the earliest first.</summary>
    public IReadOnlyList<MessageEntry> Messages
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets the files chosen for the next message.</summary>
    public IReadOnlyList<FileEntry> Pending
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasPending));
        }
    } = [];

    /// <summary>Gets a value indicating whether files wait for the next message.</summary>
    public bool HasPending => Pending.Count > 0;

    /// <summary>Gets or sets the text of the message being written.</summary>
    public string Text
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                SendCommand.ChangeCanExecute();
        }
    } = string.Empty;

    /// <summary>Gets a value indicating whether files are being attached or a message with files sent.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(IsNotBusy));
            SendCommand.ChangeCanExecute();
            AttachCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets a value indicating whether nothing is being attached or sent, which shows the button of sending.</summary>
    public bool IsNotBusy => !IsBusy;

    /// <summary>Gets that the messages are from the device or could not be read, or how an action went.</summary>
    public string? Notice
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNotice));
        }
    }

    /// <summary>Gets a value indicating whether there is a notice to show.</summary>
    public bool HasNotice => Notice is not null;

    /// <summary>Gets the command that sends the message.</summary>
    public Command SendCommand { get; }

    /// <summary>Gets the command that chooses files for the next message.</summary>
    public Command AttachCommand { get; }

    /// <summary>Gets the command that offers turning the notifications off or on and leaving a group chat.</summary>
    public Command ActionsCommand { get; }

    /// <summary>Occurs when the user has left the group chat, which then closes.</summary>
    public event EventHandler? Left;

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(ChatParameter, out var value) && value is ChatRequest request)
            Open(request);
    }

    /// <summary>Shows another chat, whose messages <see cref="LoadChatAsync"/> and <see cref="LoadAsync"/> read.</summary>
    /// <param name="request">The chat.</param>
    public void Open(ChatRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        _chatId = request.ChatId;
        Request = request;
        Title = request.Title;
        IsGroup = request.IsGroup;
        PhotoId = request.PhotoId;
        PageTitle = request.IsPersonal ? ShortNameOf(request.Title) : request.Title;
        ShowsFullName = PageTitle != request.Title;
        Messages = [];
        Notice = null;
        Text = string.Empty;
        _files.Clear();
        _pending.Clear();
        ShowPending();
    }

    // The surname and initials of a full name, such as "Кузнецов А. П." of "Кузнецов Алексей Петрович".
    private static string ShortNameOf(string fullName)
    {
        var words = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return words.Length < 2
            ? fullName
            : string.Join(' ', words.Skip(1).Select(word => string.Concat(word[..1], ".")).Prepend(words[0]));
    }

    /// <summary>Starts reading the chat again whenever a message of it arrives, while the page is shown.</summary>
    public void StartListening() => _realtime.ChatMessageReceived += OnMessageReceived;

    /// <summary>Stops reading the chat again when a message arrives, once the page is no longer shown.</summary>
    public void StopListening() => _realtime.ChatMessageReceived -= OnMessageReceived;

    /// <summary>Reads whether the chat is a group chat and whether its notifications are off.</summary>
    /// <returns>A task that completes when they are known.</returns>
    public async Task LoadChatAsync()
    {
        try
        {
            var chat = (await _chats.ReadChatsAsync(CancellationToken.None)).Value.FirstOrDefault(item => item.Id == _chatId);
            _isGroup = chat?.Kind == ChatKind.Group;
            _isMuted = chat?.IsMuted == true;
            _counterpartId = chat?.CounterpartId;
            var roles = (await _session.GetProfileAsync(CancellationToken.None)).Value.Roles ?? [];
            _isInstructor = roles.Contains(UserRole.DrivingInstructor) || roles.Contains(UserRole.TheoryInstructor);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // A personal chat with the notifications on until the list can be read.
        }
    }

    /// <summary>Reads the messages and their files and marks the messages read.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        Guid? userId = null;
        try
        {
            userId = (await _session.GetProfileAsync(CancellationToken.None)).Value.Id;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // Without the profile every message stands on the left.
        }

        var waiting = (await _queue.ListAsync(CancellationToken.None))
            .Where(action => !action.IsRejected)
            .Select(action => action.Action)
            .OfType<SendChatMessage>()
            .Where(message => message.ChatId == _chatId)
            .Select(message => new MessageEntry
            {
                Sender = string.Empty,
                Text = message.Text,
                Time = AppTexts.Get("Chat.Sending"),
                IsMine = true
            });

        try
        {
            var messages = await _chats.ReadMessagesAsync(_chatId, CancellationToken.None);
            await ReadFilesAsync(messages.Value);
            await ReadImagesAsync(messages.Value);
            Messages = [.. EntriesOf(messages.Value.Reverse(), userId), .. waiting];
            Notice = messages.IsFromCache
                ? AppTexts.Format("Chats.Offline", messages.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
            if (!messages.IsFromCache && messages.Value is [{ SentAtUtc: { } latest }, ..])
                await _chats.MarkReadAsync(_chatId, latest, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Messages = [.. waiting];
            Notice = AppTexts.Get("Chats.Unavailable");
        }
    }

    private void OnMessageReceived(object? sender, ChatMessageSignal signal)
    {
        if (signal.ChatId == _chatId)
            MainThread.BeginInvokeOnMainThread(async () => await LoadAsync());
    }

    // Reads the names and sizes of the files of the chat when a message has one not known yet.
    private async Task ReadFilesAsync(IEnumerable<ChatMessageItem> messages)
    {
        if (!messages.SelectMany(message => message.AttachmentIds ?? []).OfType<Guid>().Any(id => !_files.ContainsKey(id)))
            return;

        try
        {
            foreach (var file in (await _chats.ReadFilesAsync(_chatId, CancellationToken.None)).Value)
            {
                if (file.Id is { } id)
                    _files[id] = file;
            }
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The files are shown without their names.
        }
    }

    // Downloads the pictures attached to the messages, once, so that the messages show them; a picture that cannot be
    // downloaded stays a file to open.
    private async Task ReadImagesAsync(IEnumerable<ChatMessageItem> messages)
    {
        var ids = messages
            .Where(message => message.IsDeleted != true)
            .SelectMany(message => message.AttachmentIds ?? [])
            .OfType<Guid>()
            .Distinct();
        foreach (var id in ids)
        {
            if (_images.ContainsKey(id)
                || !_files.TryGetValue(id, out var file)
                || file.FileName is not { } name
                || !IsPicture(name)
                || file.SizeBytes > MaxPictureBytes)
            {
                continue;
            }

            try
            {
                _images[id] = await _documentFiles.DownloadAsync(id, name, CancellationToken.None);
            }
            catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
                or InvalidOperationException or IOException)
            {
                // The picture is offered as a file to open.
            }
        }
    }

    private static bool IsPicture(string fileName) =>
        Path.GetExtension(fileName).ToUpperInvariant() is ".JPG" or ".JPEG" or ".PNG" or ".WEBP";

    // The messages, the first of each day of the device headed by the day, so that each message shows its time alone.
    private List<MessageEntry> EntriesOf(IEnumerable<ChatMessageItem> messages, Guid? userId)
    {
        var entries = new List<MessageEntry>();
        DateOnly? previous = null;
        foreach (var message in messages)
        {
            var day = message.SentAtUtc is { } sentAt ? DateOnly.FromDateTime(sentAt.ToLocalTime().DateTime) : (DateOnly?)null;
            entries.Add(Entry(message, userId, day is { } date && date != previous ? DayOf(date) : null));
            previous = day ?? previous;
        }

        return entries;
    }

    // Such as «Сегодня», «Вчера», «1 декабря», or «28 декабря 2025» for a day of another year.
    private static string DayOf(DateOnly day)
    {
        var culture = CultureInfo.CurrentCulture;
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (day == today)
            return AppTexts.Get("Schedule.Today");

        if (day == today.AddDays(-1))
            return AppTexts.Get("Chats.Yesterday");

        return day.ToString(day.Year == today.Year ? "d MMMM" : "d MMMM yyyy", culture);
    }

    private MessageEntry Entry(ChatMessageItem message, Guid? userId, string? day)
    {
        var isMine = userId is not null && message.SenderId == userId;
        var isDeleted = message.IsDeleted == true;
        IReadOnlyList<FileEntry> files = isDeleted ? [] : [.. (message.AttachmentIds ?? []).OfType<Guid>().Select(FileOf)];

        return new MessageEntry
        {
            Sender = isMine ? string.Empty : message.SenderName ?? string.Empty,
            Text = isDeleted ? AppTexts.Get("Chat.Deleted") : message.Text ?? string.Empty,
            Time = message.SentAtUtc?.ToLocalTime().ToString("t", CultureInfo.CurrentCulture) ?? string.Empty,
            Day = day,
            IsMine = isMine,
            Files = files,
            TapCommand = isMine && !isDeleted && message.Id is { } messageId
                ? new Command(async () => await OfferDeletingAsync(messageId))
                : null
        };
    }

    private FileEntry FileOf(Guid documentId)
    {
        var name = _files.TryGetValue(documentId, out var file) && !string.IsNullOrEmpty(file.FileName)
            ? file.FileName
            : AppTexts.Get("Chat.File");

        return new FileEntry
        {
            Name = name,
            Details = file?.SizeBytes is { } size ? FileSizes.Of(size) : string.Empty,
            Command = new Command(async () => await OpenFileAsync(documentId, name)),
            ImagePath = _images.TryGetValue(documentId, out var path) ? path : null
        };
    }

    private async Task OpenFileAsync(Guid documentId, string name)
    {
        try
        {
            await _documentFiles.OpenAsync(documentId, name, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException or IOException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private async Task OfferDeletingAsync(Guid messageId)
    {
        var delete = AppTexts.Get("Chat.DeleteMessage");
        var choice = await Shell.Current.DisplayActionSheetAsync(
            AppTexts.Get("Chat.MessageActions"), AppTexts.Get("Common.Cancel"), delete);
        if (choice != delete)
            return;

        try
        {
            await _chats.DeleteMessageAsync(messageId, CancellationToken.None);
            await LoadAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private async Task ShowActionsAsync()
    {
        var mute = _isMuted ? AppTexts.Get("Chat.Unmute") : AppTexts.Get("Chat.Mute");
        var leave = AppTexts.Get("Chat.Leave");
        var student = AppTexts.Get("Chat.Student");
        string[] choices = _isInstructor && !_isGroup && _counterpartId is not null ? [mute, student] : [mute];
        var choice = await Shell.Current.DisplayActionSheetAsync(
            Title, AppTexts.Get("Common.Cancel"), _isGroup ? leave : null, choices);
        if (choice == student && _counterpartId is { } studentId)
        {
            await Routes.OpenAsync(
                Routes.Student,
                new Dictionary<string, object> { [StudentViewModel.StudentParameter] = new StudentRequest(studentId, Title) });

            return;
        }

        try
        {
            if (choice == mute)
            {
                await _chats.SetMutedAsync(_chatId, !_isMuted, CancellationToken.None);
                _isMuted = !_isMuted;
                Notice = _isMuted ? AppTexts.Get("Chat.Muted") : AppTexts.Get("Chat.Unmuted");
            }
            else if (choice == leave && _isGroup && await Shell.Current.DisplayAlertAsync(
                         AppTexts.Get("Chat.LeaveTitle"),
                         AppTexts.Get("Chat.LeaveQuestion"),
                         leave,
                         AppTexts.Get("Common.Cancel")))
            {
                await _chats.LeaveAsync(_chatId, CancellationToken.None);
                Left?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private async Task AttachAsync()
    {
        if (_pending.Count >= MaxFiles)
        {
            Notice = AppTexts.Format("Chat.TooManyFiles", MaxFiles);

            return;
        }

        IEnumerable<FileResult?> picked;
        try
        {
            picked = await FilePicker.Default.PickMultipleAsync(new PickOptions { PickerTitle = AppTexts.Get("Chat.ChooseFiles") })
                ?? [];
        }
        catch (PermissionException)
        {
            Notice = AppTexts.Get("Chat.NoFileAccess");

            return;
        }

        var files = picked.OfType<FileResult>().ToList();
        if (files.Count > MaxFiles - _pending.Count)
        {
            Notice = AppTexts.Format("Chat.TooManyFiles", MaxFiles);
            files = files.Take(MaxFiles - _pending.Count).ToList();
        }

        IsBusy = true;
        try
        {
            foreach (var file in files)
            {
                var documentId = await _chats.AttachAsync(_chatId, file, CancellationToken.None);
                _pending.Add((documentId, file.FileName));
                ShowPending();
            }
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException or IOException)
        {
            Notice = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowPending()
    {
        Pending =
        [
            .. _pending.Select(file => new FileEntry
            {
                Name = file.Name,
                Details = string.Empty,
                Command = new Command(async () => await RemovePendingAsync(file.DocumentId))
            })
        ];
        SendCommand.ChangeCanExecute();
    }

    private async Task RemovePendingAsync(Guid documentId)
    {
        _pending.RemoveAll(file => file.DocumentId == documentId);
        ShowPending();
        try
        {
            await _chats.DeleteFileAsync(documentId, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The file stays attached to the chat, unsent and unseen; nothing for the user to do.
        }
    }

    private async Task SendAsync()
    {
        var text = Text.Trim();
        if (_pending.Count == 0)
        {
            if (text.Length == 0)
                return;

            Text = string.Empty;

            // Sent at once when the API can be reached, later otherwise; the chat shows the message waiting until then.
            await _synchronizer.SubmitAsync(new SendChatMessage(_chatId, text), CancellationToken.None);
            await LoadAsync();

            return;
        }

        IsBusy = true;
        try
        {
            await _chats.SendWithFilesAsync(_chatId, text, [.. _pending.Select(file => file.DocumentId)], CancellationToken.None);
            _pending.Clear();
            ShowPending();
            Text = string.Empty;
            await LoadAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
