using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The card of a student for a manager or an administrator: how to reach them, their curator, their driving lessons of
/// the next weeks, then each contract with what was paid and what is owed, the progress of the training and the
/// payments, read from the API or, without a network, from the device. The manager writes to the student, calls them,
/// moves a driving lesson to another slot or cancels it, records a payment towards a contract and confirms a payment
/// whose money has come; on the way of the student to the licence they admit the student by hand, record an attempt at
/// the exam in the traffic police or confirm one the student reported, record the medical certificate and issue the
/// certificate of the training; the curator of the student also opens the office chat, which stays with the student when they
/// are handed over. These need the network.
/// </summary>
public sealed partial class ManagedStudentViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="StudentRequest"/>.</summary>
    public const string StudentParameter = "student";

    private readonly StudentDirectory _directory;
    private readonly StudentPathBook _paths;
    private readonly Chats _chats;
    private readonly TimeProvider _timeProvider;
    private readonly UserSession _session;
    private readonly TheoryOffice _office;
    private readonly PracticeBook _practice;
    private Guid _studentId;

    // Whether the school allows the user to move and cancel the lessons of a student.
    private bool _canBook;

    /// <summary>Initializes a new instance of the <see cref="ManagedStudentViewModel"/> class.</summary>
    /// <param name="directory">The students of the school.</param>
    /// <param name="paths">The ways of the students to the licence.</param>
    /// <param name="chats">The chats, to write to the student.</param>
    /// <param name="session">The user, whose permissions decide whether the lessons can be moved or cancelled.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="office">The theory of the student and their transfer to another group.</param>
    /// <param name="practice">The driving of the student: their hours, instructor and missed lessons.</param>
    public ManagedStudentViewModel(
        StudentDirectory directory,
        StudentPathBook paths,
        Chats chats,
        UserSession session,
        TimeProvider timeProvider,
        TheoryOffice office,
        PracticeBook practice)
    {
        _directory = directory;
        _paths = paths;
        _office = office;
        _practice = practice;
        _session = session;
        _chats = chats;
        _timeProvider = timeProvider;
        WriteCommand = new Command(async () => await WriteAsync());
        OfficeChatCommand = new Command(async () => await OpenOfficeChatAsync());
        CallCommand = new Command(async () => await CallAsync(), () => HasPhone);
        RefreshCommand = new Command(async () => await RefreshAsync());
        TransferCommand = new Command(async () => await TransferAsync(), () => CanTransfer);
    }

    /// <summary>Gets the full name of the student.</summary>
    public string Name
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the profile photo of the student, if any.</summary>
    public Guid? PhotoId
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the phone number and the email address of the student.</summary>
    public string Contacts
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the student has a phone number to call.</summary>
    public bool HasPhone
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                CallCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the curator of the student, with the date they took the student on, or <see langword="null"/>.</summary>
    public string? Curator
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasCurator));
        }
    }

    /// <summary>Gets a value indicating whether the student has a curator.</summary>
    public bool HasCurator => Curator is not null;

    /// <summary>Gets a value indicating whether the user is the curator of the student, who writes in the office chat.</summary>
    public bool IsCurator
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the driving lessons the student has booked in the next weeks, the earliest first.</summary>
    public IReadOnlyList<LessonRow> Lessons
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasLessons));
        }
    } = [];

    /// <summary>Gets a value indicating whether the student has driving lessons ahead.</summary>
    public bool HasLessons => Lessons.Count > 0;

    /// <summary>
    /// Gets the way of the student to the licence on their current contract with the actions on it, or
    /// <see langword="null"/>.
    /// </summary>
    public StudentPathEntry? Path
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasPath));
        }
    }

    /// <summary>Gets a value indicating whether the way of the student shows.</summary>
    public bool HasPath => Path is not null;

    /// <summary>Gets the contracts of the student, the newest first.</summary>
    public IReadOnlyList<ManagedContractEntry> ContractEntries
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets what the page says when it has nothing to show, or <see langword="null"/>.</summary>
    public string? EmptyText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets that the card is from the device, or why it could not be read or an action failed.</summary>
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

    /// <summary>Gets or sets a value indicating whether the page is pulled down to read the card again.</summary>
    public bool IsRefreshing
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that opens the personal chat with the student.</summary>
    public Command WriteCommand { get; }

    /// <summary>Gets the command that opens the office chat of the student with their curator.</summary>
    public Command OfficeChatCommand { get; }

    /// <summary>Gets the command that calls the student.</summary>
    public Command CallCommand { get; }

    /// <summary>Gets the command that reads the card again.</summary>
    public Command RefreshCommand { get; }

    private string? Phone { get; set; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(StudentParameter, out var value) || value is not StudentRequest request)
            return;

        _studentId = request.StudentId;
        Name = request.Name;
    }

    /// <summary>Reads the card of the student and the payments of their contracts.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var card = await _directory.ReadCardAsync(_studentId, CancellationToken.None);
            var student = card.Value;
            Name = string.Join(
                ' ', new[] { student.LastName, student.FirstName, student.MiddleName }.Where(part => !string.IsNullOrWhiteSpace(part)));
            PhotoId = student.PhotoDocumentId;
            Phone = string.IsNullOrWhiteSpace(student.Phone) ? null : student.Phone;
            HasPhone = Phone is not null;
            Contacts = LessonTexts.DetailsOf(student.Phone, student.Email);

            var entries = new List<ManagedContractEntry>();
            var savedAt = card.IsFromCache ? card.SavedAt : (DateTimeOffset?)null;
            foreach (var item in (student.Contracts ?? []).OfType<StudentCardContract>())
            {
                if (item.Contract is not { Id: { } contractId } contract)
                    continue;

                var payments = await _directory.ReadPaymentsAsync(contractId, CancellationToken.None);
                if (payments.IsFromCache && (savedAt is null || payments.SavedAt < savedAt))
                    savedAt = payments.SavedAt;

                var money = await ReadMoneyAsync(contractId);
                entries.Add(Entry(contract, item.Group, payments.Value, money));
            }

            ContractEntries = entries;
            savedAt = await ReadPathAsync(student, savedAt);
            await ReadTheoryAsync(student);
            await ReadPracticeAsync(student);
            await ShowCuratorAsync(student);
            savedAt = await ReadLessonsAsync(savedAt);
            Notice = savedAt is { } saved
                ? AppTexts.Format("Contracts.Offline", saved.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
            EmptyText = entries.Count == 0 ? AppTexts.Get("Contracts.Empty") : null;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    // The way of the active contract, else of the latest one not terminated; without it the card shows the rest.
    private async Task<DateTimeOffset?> ReadPathAsync(StudentCard student, DateTimeOffset? savedAt)
    {
        var contracts = (student.Contracts ?? []).Select(item => item?.Contract).OfType<ContractDetails>().ToList();
        var contract = contracts.FirstOrDefault(item => item.Status == ContractStatus.Active)
            ?? contracts.FirstOrDefault(item => item.Status != ContractStatus.Terminated);
        if (contract is not { Id: { } contractId })
        {
            Path = null;

            return savedAt;
        }

        try
        {
            var read = await _paths.ReadAsync(contractId, CancellationToken.None);
            var path = read.Value;
            var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
            var part = path.StateExam?.Progress?.Theory?.PassedOn is null ? ExamKind.Theory : ExamKind.Practice;
            Path = StudentPathEntry.Of(
                path,
                isStudent: false,
                today,
                new PathActions
                {
                    Report = new Command(async () => await Routes.OpenAsync(
                        Routes.StateExamReport,
                        new Dictionary<string, object>
                        {
                            [StateExamReportViewModel.AttemptParameter] = new StateExamReportRequest(contractId, IsStudent: false, part)
                        })),
                    Admit = new Command(async () => await AdmitAsync(contractId, path)),
                    Revoke = new Command(async () => await RevokeAdmissionAsync(contractId)),
                    Confirm = ConfirmAttemptAsync,
                    Medical = new Command(async () => await Routes.OpenAsync(
                        Routes.MedicalCertificate,
                        new Dictionary<string, object> { [MedicalCertificateViewModel.CertificateParameter] = MedicalOf(path) })),
                    Certificate = new Command(async () => await IssueCertificateAsync(contractId, path, today))
                });

            return read.IsFromCache && (savedAt is null || read.SavedAt < savedAt) ? read.SavedAt : savedAt;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Path = null;

            return savedAt;
        }
    }

    private MedicalCertificateRequest MedicalOf(StudentPathDetails path) => path.MedicalCertificate is { } certificate
        ? new MedicalCertificateRequest(
            _studentId,
            Name,
            certificate.Number,
            certificate.Categories,
            PathTexts.DayOf(certificate.IssuedOn),
            PathTexts.DayOf(certificate.ValidUntil),
            certificate.DocumentId)
        : new MedicalCertificateRequest(_studentId, Name);

    // The manager admits the student by hand, though conditions are not met, with the reason kept beside the admission.
    private async Task AdmitAsync(Guid contractId, StudentPathDetails path)
    {
        var unmet = (path.Admission?.Checks ?? []).OfType<AdmissionCheck>().Where(check => check.Met != true)
            .Select(check => check.Criterion switch
            {
                AdmissionCriterion.Theory => AppTexts.Get("Admit.Theory"),
                AdmissionCriterion.PracticeHours => AppTexts.Get("Admit.Driving"),
                AdmissionCriterion.Payments => AppTexts.Get("Admit.Payments"),
                AdmissionCriterion.PracticeTests => AppTexts.Get("Admit.Tests"),
                _ => AppTexts.Get("Admit.Medical")
            });
        var reason = await Shell.Current.DisplayPromptAsync(
            AppTexts.Get("Admit.Title"),
            AppTexts.Format("Admit.Prompt", string.Join(", ", unmet)),
            AppTexts.Get("Admit.Confirm"),
            AppTexts.Get("Common.Cancel"),
            AppTexts.Get("Admit.ReasonHint"),
            maxLength: 500);
        if (reason is null)
            return;

        if (string.IsNullOrWhiteSpace(reason))
        {
            Notice = AppTexts.Get("Admit.MissingReason");

            return;
        }

        await RunAsync(() => _paths.AdmitAsync(contractId, reason.Trim(), CancellationToken.None));
    }

    private async Task RevokeAdmissionAsync(Guid contractId)
    {
        var isConfirmed = await Shell.Current.DisplayAlertAsync(
            AppTexts.Get("Admit.RevokeTitle"),
            AppTexts.Get("Admit.RevokeText"),
            AppTexts.Get("Admit.Revoke"),
            AppTexts.Get("Common.Cancel"));
        if (isConfirmed)
            await RunAsync(() => _paths.RevokeAdmissionAsync(contractId, CancellationToken.None));
    }

    private Task ConfirmAttemptAsync(Guid attemptId) =>
        RunAsync(() => _paths.ConfirmAttemptAsync(attemptId, CancellationToken.None));

    // The certificate of the training, under the next number of the school unless the manager types another, issued today.
    private async Task IssueCertificateAsync(Guid contractId, StudentPathDetails path, DateOnly today)
    {
        var number = await Shell.Current.DisplayPromptAsync(
            AppTexts.Get("Certificate.Title"),
            path.Rules?.ContractCompletion == ContractCompletionMode.Manual
                ? AppTexts.Get("Certificate.HintManual")
                : AppTexts.Get("Certificate.HintCompletes"),
            AppTexts.Get("Certificate.Issue"),
            AppTexts.Get("Common.Cancel"),
            AppTexts.Get("Certificate.Number"),
            maxLength: 50,
            initialValue: path.Rules?.SuggestedCertificateNumber ?? string.Empty);
        if (number is null)
            return;

        if (string.IsNullOrWhiteSpace(number))
        {
            Notice = AppTexts.Get("Certificate.MissingNumber");

            return;
        }

        await RunAsync(() => _paths.IssueCertificateAsync(contractId, number.Trim(), today, CancellationToken.None));
    }

    // An action on the way that needs the network; the card is read again after it, or says why it failed.
    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
            await LoadAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    // The curator of the active contract, else of the latest one; the user who is the curator writes in the office chat.
    private async Task ShowCuratorAsync(StudentCard student)
    {
        var contracts = (student.Contracts ?? []).Select(item => item?.Contract).OfType<ContractDetails>().ToList();
        var curator = (contracts.FirstOrDefault(contract => contract.Status == ContractStatus.Active) ?? contracts.FirstOrDefault())
            ?.Curator;
        Curator = curator is { FullName: { } name }
            ? AppTexts.Format(
                "Curator.Line",
                name,
                curator.AssignedAtUtc?.ToLocalTime().ToString("d", CultureInfo.CurrentCulture) ?? string.Empty)
            : null;
        try
        {
            var userId = (await _session.GetProfileAsync(CancellationToken.None)).Value.Id;
            IsCurator = curator?.Id is { } curatorId && curatorId == userId;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            IsCurator = false;
        }
    }

    private async Task OpenOfficeChatAsync()
    {
        try
        {
            var chatId = await _chats.OpenOfficeAsync(_studentId, CancellationToken.None);
            await Routes.OpenAsync(
                Routes.Chat,
                new Dictionary<string, object> { [ChatViewModel.ChatParameter] = new ChatRequest(chatId, Name, IsPersonal: true) });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    // The lessons of the student ahead; they are left out when the schedule cannot be read, and the card still shows.
    private async Task<DateTimeOffset?> ReadLessonsAsync(DateTimeOffset? savedAt)
    {
        try
        {
            var lessons = await _directory.ReadLessonsAheadAsync(_studentId, CancellationToken.None);
            var now = _timeProvider.GetUtcNow();
            _canBook = await _session.HoldsAsync(Permission.ManageDrivingBookings, CancellationToken.None);
            Lessons = [.. lessons.Value.Select(item => LessonOf(item, now)).OfType<LessonRow>()];

            return lessons.IsFromCache && (savedAt is null || lessons.SavedAt < savedAt) ? lessons.SavedAt : savedAt;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Lessons = [];

            return savedAt;
        }
    }

    private LessonRow? LessonOf(DrivingScheduleItem item, DateTimeOffset now)
    {
        if (item is not { Slot: { Id: { } slotId, StartUtc: { } start, EndUtc: { } end } slot, Booking.ContractId: { } contractId })
            return null;

        var summary = LessonTexts.DetailsOf(LessonTexts.TimeOf(start, end), slot.InstructorName, slot.VehicleName);
        var request = new MoveLessonRequest(slotId, contractId, Name, summary, slot.Category, slot.Transmission);

        return new LessonRow
        {
            Icon = "car",
            Tone = StatusTone.Accent,
            Title = LessonTexts.DetailsOf(slot.VehicleName, GearboxOf(slot.Transmission)),
            Subtitle = LessonTexts.DetailsOf(slot.InstructorName, slot.PlaceName),
            Time = start.ToLocalTime().ToString("t", CultureInfo.CurrentCulture),
            Day = TodayCards.DayWordOf(start, now),
            Command = _canBook ? new Command(async () => await ChooseAsync(request)) : null
        };
    }

    // What the manager does with a lesson ahead: move it to another slot, or cancel it with the reason.
    private async Task ChooseAsync(MoveLessonRequest request)
    {
        var move = AppTexts.Get("MoveLesson.Move");
        var cancel = AppTexts.Get("Lesson.Cancel");
        var choice = await Shell.Current.DisplayActionSheetAsync(request.Summary, AppTexts.Get("Common.Cancel"), cancel, move);
        if (choice == move)
        {
            await Routes.OpenAsync(Routes.MoveLesson, new Dictionary<string, object> { [MoveLessonViewModel.LessonParameter] = request });

            return;
        }

        if (choice != cancel)
            return;

        var reason = await Shell.Current.DisplayPromptAsync(
            AppTexts.Get("Lesson.CancelTitle"),
            AppTexts.Get("Lesson.CancelReason"),
            AppTexts.Get("Lesson.CancelConfirm"),
            AppTexts.Get("Lesson.Keep"),
            maxLength: 500);
        if (string.IsNullOrWhiteSpace(reason))
            return;

        try
        {
            await _directory.CancelBookingAsync(request.SlotId, reason.Trim(), CancellationToken.None);
            await LoadAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private static string GearboxOf(Transmission? transmission) =>
        transmission == Transmission.Automatic ? AppTexts.Get("OfferSlot.Automatic") : AppTexts.Get("OfferSlot.Manual");

    private static string Dates(ContractDetails contract)
    {
        var culture = CultureInfo.CurrentCulture;

        return contract is { StartDate: { } start, EndDate: { } end }
            ? string.Create(culture, $"{start.DateTime.ToString("d", culture)} – {end.DateTime.ToString("d", culture)}")
            : string.Empty;
    }

    // The schedule of a contract; without it, read neither from the API nor from the device, the card shows the rest.
    private async Task<ContractMoneyDetails?> ReadMoneyAsync(Guid contractId)
    {
        try
        {
            return (await _directory.ReadMoneyAsync(contractId, CancellationToken.None)).Value;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    private ManagedContractEntry Entry(
        ContractDetails contract, StudentCardGroup? group, IEnumerable<PaymentItem> payments, ContractMoneyDetails? money)
    {
        var culture = CultureInfo.CurrentCulture;
        var completed = contract.CompletedPracticeHours ?? 0;
        var course = contract.CoursePracticeHours ?? 0;
        var debt = contract.DebtAmount ?? 0;
        var state = contract.Status switch
        {
            ContractStatus.Active => AppTexts.Get("Contracts.Active"),
            ContractStatus.Completed => AppTexts.Get("Contracts.Completed"),
            _ => AppTexts.Get("Contracts.Terminated")
        };
        var title = LessonTexts.DetailsOf(contract.Number, contract.CourseName);
        var contractId = contract.Id!.Value;
        var isActive = contract.Status == ContractStatus.Active;
        var request = new PaymentRequest(contractId, title, contract.Currency, Math.Max(debt, 0), PaymentAmount.Of(money, debt));
        var overdue = SchedulePartEntry.OverdueOf(money);
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        return new ManagedContractEntry
        {
            Course = LessonTexts.DetailsOf(contract.CourseName, GearboxOf(contract.Transmission)),
            Number = LessonTexts.DetailsOf(contract.Number, state, Dates(contract)),
            Money = debt > 0
                ? AppTexts.Format(
                    "Contracts.MoneyOwed",
                    ContractsViewModel.MoneyOf(contract.PaidAmount, contract.Currency),
                    ContractsViewModel.MoneyOf(contract.PriceAmount, contract.Currency),
                    ContractsViewModel.MoneyOf(debt, contract.Currency))
                : AppTexts.Format(
                    "Contracts.MoneyPaid",
                    ContractsViewModel.MoneyOf(contract.PaidAmount, contract.Currency),
                    ContractsViewModel.MoneyOf(contract.PriceAmount, contract.Currency)),
            HasDebt = debt > 0,
            Overdue = isActive && overdue > 0
                ? AppTexts.Format("Part.OverdueTotal", ContractsViewModel.MoneyOf(overdue, contract.Currency))
                : null,
            Parts = SchedulePartEntry.Of(money, today, showsReminders: true),
            Practice = AppTexts.Format("Contracts.Practice", completed.ToString("0.##", culture), course),
            PracticeProgress = course > 0 ? Math.Clamp(completed / course, 0d, 1d) : 0,
            Theory = group is { GroupName: { } groupName }
                ? AppTexts.Format("Student.Group", groupName, group.LessonsAttended ?? 0, group.LessonsHeld ?? 0)
                : AppTexts.Format("Contracts.Theory", contract.AttendedTheoryLessons ?? 0),
            Payments = [.. payments.Select(PaymentOf)],
            AddPaymentCommand = isActive
                ? new Command(async () => await Routes.OpenAsync(
                    Routes.Payment, new Dictionary<string, object> { [PaymentViewModel.ContractParameter] = request }))
                : null,
            RemindCommand = isActive && SchedulePartEntry.Unpaid(money).Any()
                ? new Command(async () => await RemindAsync(contractId))
                : null
        };
    }

    // The customer is reminded of the part that is due by the channels the school set; the part then says when.
    private async Task RemindAsync(Guid contractId)
    {
        try
        {
            await _directory.RemindAsync(contractId, CancellationToken.None);
            await Shell.Current.DisplayAlertAsync(
                AppTexts.Get("Part.RemindTitle"), AppTexts.Get("Part.RemindDone"), AppTexts.Get("Common.Ok"));
            await LoadAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private PaymentEntry PaymentOf(PaymentItem payment) => new()
    {
        Text = ContractsViewModel.Payment(payment),
        ConfirmCommand = payment is { Status: PaymentStatus.Registered, Id: { } paymentId }
            ? new Command(async () => await ConfirmAsync(paymentId, ContractsViewModel.MoneyOf(payment.Amount, payment.Currency)))
            : null
    };

    // The manager confirms that the money of the payment has come; the payment then counts towards the debt.
    private async Task ConfirmAsync(Guid paymentId, string amount)
    {
        var isConfirmed = await Shell.Current.DisplayAlertAsync(
            AppTexts.Get("Payment.ConfirmTitle"),
            AppTexts.Format("Payment.ConfirmText", amount),
            AppTexts.Get("Payment.Confirm"),
            AppTexts.Get("Common.Cancel"));
        if (!isConfirmed)
            return;

        try
        {
            await _directory.ConfirmPaymentAsync(paymentId, CancellationToken.None);
            await LoadAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private async Task CallAsync()
    {
        if (Phone is { } phone && !await PhoneCalls.CallAsync(phone))
            Notice = AppTexts.Format("Student.PhoneCopied", phone);
    }

    private async Task WriteAsync()
    {
        try
        {
            var chatId = await _chats.OpenDirectAsync(_studentId, CancellationToken.None);
            await Routes.OpenAsync(
                Routes.Chat,
                new Dictionary<string, object> { [ChatViewModel.ChatParameter] = new ChatRequest(chatId, Name, IsPersonal: true) });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private async Task RefreshAsync()
    {
        try
        {
            await LoadAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }
}
