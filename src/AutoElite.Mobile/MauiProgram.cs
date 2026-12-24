using AutoElite.Client;
using AutoElite.Client.Api;
using AutoElite.Client.Authentication;
using AutoElite.Client.Offline;
using AutoElite.Client.Realtime;
using AutoElite.Mobile.Authentication;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Offline;
using AutoElite.Mobile.Pages;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
#if DEBUG
using Microsoft.Extensions.Logging;
#endif

namespace AutoElite.Mobile;

/// <summary>
/// Builds the application: its pages, the client of the API, the session kept in secure storage and the offline data.
/// </summary>
public static class MauiProgram
{
    /// <summary>Creates the application.</summary>
    /// <returns>The application.</returns>
    public static MauiApp CreateMauiApp()
    {
        AppLanguage.Apply();
        NativeFields.RemoveFrames();
        NativeTitles.EndWithEllipsis();
        NativeProgress.ColorTracks();
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().ConfigureFonts(fonts =>
        {
            // The fonts of Noir Modern (design/fonts), by the names the styles use.
            fonts.AddFont("Unbounded-Medium.ttf", "DisplayMedium");
            fonts.AddFont("Unbounded-SemiBold.ttf", "DisplaySemiBold");
            fonts.AddFont("Inter-Regular.ttf", "TextRegular");
            fonts.AddFont("Inter-Medium.ttf", "TextMedium");
            fonts.AddFont("Inter-SemiBold.ttf", "TextSemiBold");
        });

        // The user stays signed in between starts: the session is kept in the secure storage of the device.
        builder.Services.AddSingleton(SecureStorage.Default);
        builder.Services.AddSingleton<ISecretStore, SecureStorageSecretStore>();
        builder.Services.AddSingleton<IAuthSessionStore, SecretAuthSessionStore>();
        builder.Services.AddSingleton<ITrustedDeviceStore, SecretTrustedDeviceStore>();
        builder.Services.AddSingleton(new ClientDeviceName(DeviceNameOf));

        // The address of the API is the one the user gave, read again for every client of the API. Without a network a read
        // gives up at once, and on a connection that died soon, so that a page shows what is on the device.
        builder.Services.AddAutoEliteClient(
            () => ApiAddress.Current,
            client => client.AddHttpMessageHandler(() => new NetworkHandler(
                () => Connectivity.Current.NetworkAccess != NetworkAccess.None, TimeSpan.FromSeconds(15))));
        builder.Services.AddSingleton<Func<AutoEliteApiClient>>(provider => () => provider.GetRequiredService<AutoEliteApiClient>());

        // What the user read and the actions they took without a network, in the private storage of the application.
        builder.Services.AddAutoEliteOffline(Path.Combine(FileSystem.AppDataDirectory, "offline.db3"));
        builder.Services.AddSingleton(Connectivity.Current);
        builder.Services.AddSingleton<SynchronizationTrigger>();

        builder.Services.AddSingleton<UserSession>();
        builder.Services.AddSingleton<PushRegistration>();
#if ANDROID
        builder.Services.AddSingleton<IPushInstallation, AndroidPushInstallation>();
#else
        builder.Services.AddSingleton<IPushInstallation, NoPushInstallation>();
#endif
        builder.Services.AddSingleton<StudentSchedule>();
        builder.Services.AddSingleton<DrivingBooking>();
        builder.Services.AddSingleton<InstructorSchedule>();
        builder.Services.AddSingleton<PracticeBook>();
        builder.Services.AddSingleton<PracticeTests>();
        builder.Services.AddSingleton<Notifications>();
        builder.Services.AddSingleton<Chats>();
        builder.Services.AddSingleton<UserAccount>();
        builder.Services.AddSingleton<PhotoCache>();
        builder.Services.AddSingleton<SlotOffers>();
        builder.Services.AddSingleton<SchoolRules>();
        builder.Services.AddSingleton<SchoolAdministration>();
        builder.Services.AddSingleton<TheoryPlans>();
        builder.Services.AddSingleton<QuestionBank>();
        builder.Services.AddSingleton<StudentProgressBook>();
        builder.Services.AddSingleton<ExamBook>();
        builder.Services.AddSingleton<DocumentFiles>();
        builder.Services.AddSingleton<StaffTasks>();
        builder.Services.AddSingleton<FleetBook>();
        builder.Services.AddSingleton<OwnWork>();
        builder.Services.AddSingleton<LessonReplacements>();
        builder.Services.AddSingleton<StudentDocuments>();
        builder.Services.AddSingleton<StudentContracts>();
        builder.Services.AddSingleton<StudentPathBook>();
        builder.Services.AddSingleton<StudentTheory>();
        builder.Services.AddSingleton<TheoryOffice>();
        builder.Services.AddSingleton<StudentDirectory>();
        builder.Services.AddSingleton<LeadBook>();
        builder.Services.AddSingleton<OfficeMoney>();
        builder.Services.AddSingleton<Website>();
        builder.Services.AddSingleton<SchoolSummary>();
        builder.Services.AddSingleton<QuestionPractice>();
        builder.Services.AddSingleton<AppChrome>();
        builder.Services.AddSingleton(provider => new RealtimeConnection(
            () => ApiAddress.Current, provider.GetRequiredService<AuthSessionManager>()));
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddTransient<StartPage>();
        builder.Services.AddTransient<SchoolPage>();
        builder.Services.AddTransient<SchoolViewModel>();
        builder.Services.AddTransient<SignInPage>();
        builder.Services.AddTransient<SignInViewModel>();
        builder.Services.AddTransient<HomePage>();
        builder.Services.AddTransient<HomeViewModel>();
        builder.Services.AddTransient<BookingPage>();
        builder.Services.AddTransient<BookingViewModel>();
        builder.Services.AddTransient<ChooseInstructorPage>();
        builder.Services.AddTransient<ChooseInstructorViewModel>();
        builder.Services.AddTransient<WaitingListPage>();
        builder.Services.AddTransient<WaitingListViewModel>();
        builder.Services.AddTransient<CancelLessonPage>();
        builder.Services.AddTransient<CancelLessonViewModel>();
        builder.Services.AddTransient<TypicalWeekPage>();
        builder.Services.AddTransient<TypicalWeekViewModel>();
        builder.Services.AddTransient<AttendancePage>();
        builder.Services.AddTransient<AttendanceViewModel>();
        builder.Services.AddTransient<CompletionPage>();
        builder.Services.AddTransient<CompletionViewModel>();
        builder.Services.AddTransient<TestsPage>();
        builder.Services.AddTransient<TestsViewModel>();
        builder.Services.AddTransient<TestSessionPage>();
        builder.Services.AddTransient<TestSessionViewModel>();
        builder.Services.AddTransient<NotificationsPage>();
        builder.Services.AddTransient<NotificationsViewModel>();
        builder.Services.AddTransient<ChatsPage>();
        builder.Services.AddTransient<ChatsViewModel>();
        builder.Services.AddTransient<ChatPage>();
        builder.Services.AddTransient<ChatViewModel>();
        builder.Services.AddTransient<NewChatPage>();
        builder.Services.AddTransient<NewChatViewModel>();
        builder.Services.AddTransient<ContractsPage>();
        builder.Services.AddTransient<ContractsViewModel>();
        builder.Services.AddTransient<ProfilePage>();
        builder.Services.AddTransient<ProfileViewModel>();
        builder.Services.AddTransient<PersonalPage>();
        builder.Services.AddTransient<LessonPage>();
        builder.Services.AddTransient<PersonalViewModel>();
        builder.Services.AddTransient<SchoolSettingsPage>();
        builder.Services.AddTransient<SchoolSettingsViewModel>();
        builder.Services.AddTransient<ProfileSettingsPage>();
        builder.Services.AddTransient<ProfileSettingsViewModel>();
        builder.Services.AddTransient<MoneySettingsPage>();
        builder.Services.AddTransient<MoneySettingsViewModel>();
        builder.Services.AddTransient<PracticeSettingsPage>();
        builder.Services.AddTransient<PracticeSettingsViewModel>();
        builder.Services.AddTransient<SchoolListPage>();
        builder.Services.AddTransient<SchoolListViewModel>();
        builder.Services.AddTransient<RolePermissionsPage>();
        builder.Services.AddTransient<RolePermissionsViewModel>();
        builder.Services.AddTransient<NewPhotoPage>();
        builder.Services.AddTransient<NewPhotoViewModel>();
        builder.Services.AddTransient<PhotoViewerPage>();
        builder.Services.AddTransient<PhotoViewerViewModel>();
        builder.Services.AddTransient<SecurityPage>();
        builder.Services.AddTransient<SecurityViewModel>();
        builder.Services.AddTransient<PasswordPage>();
        builder.Services.AddTransient<PasswordViewModel>();
        builder.Services.AddTransient<TwoFactorSetupPage>();
        builder.Services.AddTransient<TwoFactorSetupViewModel>();
        builder.Services.AddTransient<AgreementPage>();
        builder.Services.AddTransient<AgreementViewModel>();
        builder.Services.AddTransient<StudyPage>();
        builder.Services.AddTransient<SchedulePage>();
        builder.Services.AddTransient<ScheduleViewModel>();
        builder.Services.AddTransient<OfferSlotPage>();
        builder.Services.AddTransient<OfferSlotViewModel>();
        builder.Services.AddTransient<PlanTheoryPage>();
        builder.Services.AddTransient<PlanTheoryViewModel>();
        builder.Services.AddTransient<QuestionsPage>();
        builder.Services.AddTransient<QuestionsViewModel>();
        builder.Services.AddTransient<QuestionPage>();
        builder.Services.AddTransient<QuestionViewModel>();
        builder.Services.AddTransient<StudentPage>();
        builder.Services.AddTransient<StudentViewModel>();
        builder.Services.AddTransient<ExamPage>();
        builder.Services.AddTransient<ExamViewModel>();
        builder.Services.AddTransient<ExamResultPage>();
        builder.Services.AddTransient<ExamResultViewModel>();
        builder.Services.AddTransient<TasksPage>();
        builder.Services.AddTransient<TasksViewModel>();
        builder.Services.AddTransient<TaskPage>();
        builder.Services.AddTransient<TaskViewModel>();
        builder.Services.AddTransient<DocumentsPage>();
        builder.Services.AddTransient<DocumentsViewModel>();
        builder.Services.AddTransient<LessonEntries>();
        builder.Services.AddTransient<StudentSearch>();
        builder.Services.AddTransient<StudentsPage>();
        builder.Services.AddTransient<StudentsViewModel>();
        builder.Services.AddTransient<BookStudentPage>();
        builder.Services.AddTransient<BookStudentViewModel>();
        builder.Services.AddTransient<ManagedStudentPage>();
        builder.Services.AddTransient<ManagedStudentViewModel>();
        builder.Services.AddTransient<PaymentPage>();
        builder.Services.AddTransient<PaymentViewModel>();
        builder.Services.AddTransient<StateExamReportPage>();
        builder.Services.AddTransient<StateExamReportViewModel>();
        builder.Services.AddTransient<MedicalCertificatePage>();
        builder.Services.AddTransient<MedicalCertificateViewModel>();
        builder.Services.AddTransient<PaymentResultPage>();
        builder.Services.AddTransient<TopicPage>();
        builder.Services.AddTransient<TopicViewModel>();
        builder.Services.AddTransient<TopicCheckPage>();
        builder.Services.AddTransient<TopicCheckViewModel>();
        builder.Services.AddTransient<CancelTheoryLessonPage>();
        builder.Services.AddTransient<CancelTheoryLessonViewModel>();
        builder.Services.AddTransient<TransferPage>();
        builder.Services.AddTransient<TransferViewModel>();
        builder.Services.AddTransient<PaymentResultViewModel>();
        builder.Services.AddTransient<LeadsPage>();
        builder.Services.AddTransient<LeadsViewModel>();
        builder.Services.AddTransient<LeadPage>();
        builder.Services.AddTransient<LeadViewModel>();
        builder.Services.AddTransient<NewLeadPage>();
        builder.Services.AddTransient<NewLeadViewModel>();
        builder.Services.AddTransient<MoneyPage>();
        builder.Services.AddTransient<MoneyViewModel>();
        builder.Services.AddTransient<MoveLessonPage>();
        builder.Services.AddTransient<MoveLessonViewModel>();
        builder.Services.AddTransient<SummaryPage>();
        builder.Services.AddTransient<SummaryViewModel>();
        builder.Services.AddTransient<PracticePage>();
        builder.Services.AddTransient<PracticeViewModel>();
        builder.Services.AddTransient<PracticeSessionPage>();
        builder.Services.AddTransient<PracticeSessionViewModel>();
        builder.Services.AddTransient<VehiclesPage>();
        builder.Services.AddTransient<VehiclesViewModel>();
        builder.Services.AddTransient<VehiclePage>();
        builder.Services.AddTransient<VehicleViewModel>();
        builder.Services.AddTransient<JournalEntryPage>();
        builder.Services.AddTransient<JournalEntryViewModel>();
        builder.Services.AddTransient<NewTaskPage>();
        builder.Services.AddTransient<NewTaskViewModel>();
        builder.Services.AddTransient<MyPayPage>();
        builder.Services.AddTransient<MyPayViewModel>();
        builder.Services.AddTransient<AbsencePage>();
        builder.Services.AddTransient<AbsenceViewModel>();
        builder.Services.AddTransient<LessonsToMovePage>();
        builder.Services.AddTransient<LessonsToMoveViewModel>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    // The name the sessions of this phone are listed under, such as «Pixel 8»; the platform when the model is unknown.
    private static string? DeviceNameOf()
    {
        var model = DeviceInfo.Current.Model;

        return string.IsNullOrWhiteSpace(model) || model == "unknown" ? DeviceInfo.Current.Platform.ToString() : model.Trim();
    }
}
