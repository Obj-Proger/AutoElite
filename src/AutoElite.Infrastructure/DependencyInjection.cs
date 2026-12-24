using AutoElite.Application.AccessLog;
using AutoElite.Application.Analytics;
using AutoElite.Application.Branches;
using AutoElite.Application.Chats;
using AutoElite.Application.Contracts;
using AutoElite.Application.Documents;
using AutoElite.Application.Courses;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Exams;
using AutoElite.Application.Leads;
using AutoElite.Application.Lists;
using AutoElite.Application.Notifications;
using AutoElite.Application.Pay;
using AutoElite.Application.Payments;
using AutoElite.Application.Payments.Online;
using AutoElite.Application.Payments.Refunds;
using AutoElite.Application.Pricing;
using AutoElite.Application.Permissions;
using AutoElite.Application.Practice;
using AutoElite.Application.PrivacyPolicies;
using AutoElite.Application.Questions;
using AutoElite.Application.Questions.ImportQuestions;
using AutoElite.Application.Settings;
using AutoElite.Application.SignatureAgreements;
using AutoElite.Application.Staff;
using AutoElite.Application.StaffTasks;
using AutoElite.Application.StudentCards;
using AutoElite.Application.StudentPaths;
using AutoElite.Application.StudyGroups;
using AutoElite.Application.TestSessions;
using AutoElite.Application.TestTemplates;
using AutoElite.Application.Theory;
using AutoElite.Application.TheoryLessons;
using AutoElite.Application.Places;
using AutoElite.Application.Users;
using AutoElite.Application.Vehicles;
using AutoElite.Application.Users.Authentication;
using AutoElite.Infrastructure.AccessLog;
using AutoElite.Infrastructure.Authentication;
using AutoElite.Infrastructure.BackgroundJobs;
using AutoElite.Infrastructure.Encryption;
using AutoElite.Infrastructure.Identity;
using AutoElite.Infrastructure.Import;
using AutoElite.Infrastructure.Mail;
using AutoElite.Infrastructure.Outbox;
using AutoElite.Infrastructure.Payments;
using AutoElite.Infrastructure.Persistence;
using AutoElite.Infrastructure.Persistence.Interceptors;
using AutoElite.Infrastructure.Persistence.Queries;
using AutoElite.Infrastructure.Persistence.Repositories;
using AutoElite.Infrastructure.Push;
using AutoElite.Infrastructure.Realtime;
using AutoElite.Infrastructure.Reports;
using AutoElite.Infrastructure.Storage;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace AutoElite.Infrastructure;

/// <summary>Registers the infrastructure layer in the dependency injection container.</summary>
public static class DependencyInjection
{
    /// <summary>The name of the connection string of the school's database.</summary>
    public const string ConnectionStringName = "AutoElite";

    /// <summary>
    /// Registers the database context, the unit of work, the sign-in accounts and session tokens, the authentication of
    /// requests, the repositories and read services, and what runs in the host: the migrations and the invitation of the
    /// first administrator when it starts, the outbox worker and the scheduled jobs.
    /// The host must register <see cref="ICurrentUser"/>, which reports the system outside a request, since the outbox
    /// handlers and the jobs run on its behalf, and logging; and configure the <see cref="JwtOptions.SectionName"/>,
    /// <see cref="ClientOptions.SectionName"/>, <see cref="ChatEncryptionOptions.SectionName"/>,
    /// <see cref="EmailOptions.SectionName"/> and <see cref="FileStorageOptions.SectionName"/> sections, and may configure
    /// the <see cref="PushOptions.SectionName"/> one.
    /// </summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="configuration">The configuration with the connection string <see cref="ConnectionStringName"/>.</param>
    /// <returns>The same services.</returns>
    /// <exception cref="InvalidOperationException">The connection string is missing.</exception>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"The connection string \"{ConnectionStringName}\" is missing. Set ConnectionStrings:{ConnectionStringName} "
                + $"with dotnet user-secrets locally or the ConnectionStrings__{ConnectionStringName} environment variable when deployed.");
        }

        services.AddScoped<AuditInterceptor>();
        services.AddDbContext<AutoEliteDbContext>((provider, options) =>
            options.UseAutoElite(connectionString, provider.GetRequiredService<AuditInterceptor>()));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // The first of the hosted services: the migrations, then the first administrator of a new school, before the
        // outbox, the mail and Hangfire, which use the schema as soon as they start.
        services.AddOptions<DatabaseOptions>().Bind(configuration.GetSection(DatabaseOptions.SectionName));
        services.AddHostedService<DatabaseMigrator>();
        services.AddOptions<FirstAdministratorOptions>().Bind(configuration.GetSection(FirstAdministratorOptions.SectionName));
        services.AddHostedService<FirstAdministratorInviter>();

        // A host with connected clients, such as the API, replaces the channel with its own.
        services.AddSingleton<IRealtimeUpdates, NoRealtimeUpdates>();

        // A repository with its own interface also serves as the generic one, which some handlers ask for.
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IRepository<Branch>>(provider => provider.GetRequiredService<IBranchRepository>());
        services.AddScoped<IBranchQueries, BranchQueries>();
        services.AddScoped<ISchoolSettingsRepository, SchoolSettingsRepository>();
        services.AddScoped<IPrivacyPolicyRepository, PrivacyPolicyRepository>();
        services.AddScoped<ISignatureAgreementRepository, SignatureAgreementRepository>();
        services.AddScoped<ISignatureAgreementQueries, SignatureAgreementQueries>();
        services.AddScoped<IAccessLog, AccessLogWriter>();
        services.AddScoped<IAccessLogQueries, AccessLogQueries>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRepository<User>>(provider => provider.GetRequiredService<IUserRepository>());
        services.AddScoped<IUserRoleRepository, UserRoleRepository>();
        services.AddScoped<IRepository<UserRoleAssignment>>(provider => provider.GetRequiredService<IUserRoleRepository>());
        services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();
        services.AddScoped<IRepository<RolePermission>>(provider => provider.GetRequiredService<IRolePermissionRepository>());
        services.AddScoped<IUserQueries, UserQueries>();
        services.AddScoped<ILeadRepository, LeadRepository>();
        services.AddScoped<IRepository<Lead>>(provider => provider.GetRequiredService<ILeadRepository>());
        services.AddScoped<ILeadQueries, LeadQueries>();
        services.AddScoped<IListItemQueries, ListItemQueries>();
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IRepository<Course>>(provider => provider.GetRequiredService<ICourseRepository>());
        services.AddScoped<ICourseQueries, CourseQueries>();
        services.AddScoped<IContractRepository, ContractRepository>();
        services.AddScoped<IRepository<Contract>>(provider => provider.GetRequiredService<IContractRepository>());
        services.AddScoped<IContractQueries, ContractQueries>();
        services.AddScoped<IContractNumberGenerator, ContractNumberGenerator>();
        services.AddScoped<IStudyGroupRepository, StudyGroupRepository>();
        services.AddScoped<IRepository<StudyGroup>>(provider => provider.GetRequiredService<IStudyGroupRepository>());
        services.AddScoped<IStudyGroupQueries, StudyGroupQueries>();
        services.AddScoped<ITheoryLessonRepository, TheoryLessonRepository>();
        services.AddScoped<IRepository<TheoryLesson>>(provider => provider.GetRequiredService<ITheoryLessonRepository>());
        services.AddScoped<IClassroomRepository, ClassroomRepository>();
        services.AddScoped<IRepository<Classroom>>(provider => provider.GetRequiredService<IClassroomRepository>());
        services.AddScoped<INonWorkingDayRepository, NonWorkingDayRepository>();
        services.AddScoped<IRepository<NonWorkingDay>>(provider => provider.GetRequiredService<INonWorkingDayRepository>());
        services.AddScoped<ITopicMaterialRepository, TopicMaterialRepository>();
        services.AddScoped<IRepository<TopicMaterial>>(provider => provider.GetRequiredService<ITopicMaterialRepository>());
        services.AddScoped<ITopicCreditRepository, TopicCreditRepository>();
        services.AddScoped<IRepository<TopicCredit>>(provider => provider.GetRequiredService<ITopicCreditRepository>());
        services.AddScoped<ITopicCheckRepository, TopicCheckRepository>();
        services.AddScoped<IRepository<TopicCheck>>(provider => provider.GetRequiredService<ITopicCheckRepository>());
        services.AddScoped<ITheoryLessonQueries, TheoryLessonQueries>();
        services.AddScoped<IVehicleRepository, VehicleRepository>();
        services.AddScoped<IRepository<Vehicle>>(provider => provider.GetRequiredService<IVehicleRepository>());
        services.AddScoped<IVehicleQueries, VehicleQueries>();
        services.AddScoped<IVehiclePaperRepository, VehiclePaperRepository>();
        services.AddScoped<IVehicleEventRepository, VehicleEventRepository>();
        services.AddScoped<IStaffPaperRepository, StaffPaperRepository>();
        services.AddScoped<IStaffAbsenceRepository, StaffAbsenceRepository>();
        services.AddScoped<IStaffQueries, StaffQueries>();
        services.AddScoped<IPayRateRepository, PayRateRepository>();
        services.AddScoped<IPayAdjustmentRepository, PayAdjustmentRepository>();
        services.AddScoped<IPayPeriodRepository, PayPeriodRepository>();
        services.AddScoped<IPayQueries, PayQueries>();
        services.AddScoped<IRepository<Place>, PlaceRepository>();
        services.AddScoped<IPlaceQueries, PlaceQueries>();
        services.AddScoped<IPracticeProfileRepository, PracticeProfileRepository>();
        services.AddScoped<IRepository<PracticeProfile>>(provider => provider.GetRequiredService<IPracticeProfileRepository>());
        services.AddScoped<ITypicalWeekRepository, TypicalWeekRepository>();
        services.AddScoped<IRepository<TypicalWeek>>(provider => provider.GetRequiredService<ITypicalWeekRepository>());
        services.AddScoped<IWaitingListRepository, WaitingListRepository>();
        services.AddScoped<IRepository<WaitingListEntry>>(provider => provider.GetRequiredService<IWaitingListRepository>());
        services.AddScoped<IDrivingPracticeReader, DrivingPracticeReader>();
        services.AddScoped<IDrivingSlotRepository, DrivingSlotRepository>();
        services.AddScoped<IRepository<DrivingSlot>>(provider => provider.GetRequiredService<IDrivingSlotRepository>());
        services.AddScoped<IDrivingSlotQueries, DrivingSlotQueries>();
        services.AddScoped<IQuestionRepository, QuestionRepository>();
        services.AddScoped<IRepository<Question>>(provider => provider.GetRequiredService<IQuestionRepository>());
        services.AddScoped<IQuestionQueries, QuestionQueries>();
        services.AddSingleton<IQuestionFileReader, QuestionFileReader>();
        services.AddSingleton<IReportRenderer, ReportRenderer>();
        services.AddScoped<IRepository<TestTemplate>, TestTemplateRepository>();
        services.AddScoped<ITestTemplateQueries, TestTemplateQueries>();
        services.AddScoped<ITestSessionRepository, TestSessionRepository>();
        services.AddScoped<IRepository<TestSession>>(provider => provider.GetRequiredService<ITestSessionRepository>());
        services.AddScoped<ITestSessionQueries, TestSessionQueries>();
        services.AddScoped<IQuestionPicker, QuestionPicker>();
        services.AddScoped<IPracticeRecordRepository, PracticeRecordRepository>();
        services.AddScoped<IRepository<PracticeRecord>>(provider => provider.GetRequiredService<IPracticeRecordRepository>());
        services.AddScoped<IPracticeQueries, PracticeQueries>();
        services.AddScoped<IPushDeviceRepository, PushDeviceRepository>();
        services.AddScoped<IRepository<PushDevice>>(provider => provider.GetRequiredService<IPushDeviceRepository>());
        services.AddScoped<IExamRepository, ExamRepository>();
        services.AddScoped<IRepository<Exam>>(provider => provider.GetRequiredService<IExamRepository>());
        services.AddScoped<IExamQueries, ExamQueries>();
        services.AddScoped<IChatRepository, ChatRepository>();
        services.AddScoped<IRepository<Chat>>(provider => provider.GetRequiredService<IChatRepository>());
        services.AddScoped<IRepository<ChatMessage>, ChatMessageRepository>();
        services.AddScoped<IChatQueries, ChatQueries>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IRepository<Notification>>(provider => provider.GetRequiredService<INotificationRepository>());
        services.AddScoped<INotificationQueries, NotificationQueries>();
        services.AddScoped<IEmailQueue, EmailQueue>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IRepository<Payment>>(provider => provider.GetRequiredService<IPaymentRepository>());
        services.AddScoped<IPaymentRefundRepository, PaymentRefundRepository>();
        services.AddScoped<IRepository<PaymentRefund>>(provider => provider.GetRequiredService<IPaymentRefundRepository>());
        services.AddScoped<IPaymentQueries, PaymentQueries>();
        services.AddScoped<IRefundQueries, RefundQueries>();
        services.AddScoped<IPaymentGatewaySettingsRepository, PaymentGatewaySettingsRepository>();
        services.AddScoped<IDiscountRepository, DiscountRepository>();
        services.AddScoped<IRepository<Discount>>(provider => provider.GetRequiredService<IDiscountRepository>());
        services.AddScoped<IAdditionalServiceRepository, AdditionalServiceRepository>();
        services.AddScoped<IRepository<AdditionalService>>(provider => provider.GetRequiredService<IAdditionalServiceRepository>());
        services.AddScoped<IScheduleTemplateRepository, ScheduleTemplateRepository>();
        services.AddScoped<IRepository<PaymentScheduleTemplate>>(provider => provider.GetRequiredService<IScheduleTemplateRepository>());
        services.AddScoped<IListItemRepository, ListItemRepository>();
        services.AddScoped<IRepository<ListItem>>(provider => provider.GetRequiredService<IListItemRepository>());
        services.AddScoped<IStaffTaskRepository, StaffTaskRepository>();
        services.AddScoped<IRepository<StaffTask>>(provider => provider.GetRequiredService<IStaffTaskRepository>());
        services.AddScoped<IStaffTaskQueries, StaffTaskQueries>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IRepository<Document>>(provider => provider.GetRequiredService<IDocumentRepository>());
        services.AddScoped<IDocumentQueries, DocumentQueries>();
        services.AddScoped<IStudentCardQueries, StudentCardQueries>();
        services.AddScoped<IStudentPathReader, StudentPathReader>();
        services.AddScoped<IStateExamAttemptRepository, StateExamAttemptRepository>();
        services.AddScoped<IEntityReferences, EntityReferences>();
        services.AddScoped<IAnalyticsQueries, AnalyticsQueries>();

        AddChatEncryption(services, configuration);
        AddPaymentGateways(services, configuration);
        AddOutbox(services, configuration);
        AddEmailDelivery(services, configuration);
        AddPush(services, configuration);
        AddFileStorage(services, configuration);
        AddBackgroundJobs(services, configuration, connectionString);
        AddAccounts(services);
        AddSessions(services, configuration);

        return services;
    }

    /// <summary>
    /// Registers Hangfire with its tables in the school's database, in the schema
    /// <see cref="BackgroundJobsOptions.SchemaName"/> that Hangfire creates and upgrades itself, its server in the host,
    /// and the schedule of the recurring jobs.
    /// The job classes are not registered: Hangfire creates them in the scope of each job.
    /// </summary>
    private static void AddBackgroundJobs(IServiceCollection services, IConfiguration configuration, string connectionString)
    {
        services.AddOptions<BackgroundJobsOptions>()
            .Bind(configuration.GetSection(BackgroundJobsOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<BackgroundJobsOptions>>(
            new SettingsValidator<BackgroundJobsOptions>(options => options.Problems()));
        services.AddHangfire(hangfire => hangfire
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(
                storage => storage.UseNpgsqlConnection(connectionString),
                new PostgreSqlStorageOptions
                {
                    SchemaName = BackgroundJobsOptions.SchemaName,
                    PrepareSchemaIfNecessary = true
                }));
        services.AddHangfireServer((provider, server) =>
            server.WorkerCount = provider.GetRequiredService<IOptions<BackgroundJobsOptions>>().Value.WorkerCount);
        services.AddHostedService<RecurringJobsRegistrar>();
    }

    /// <summary>
    /// Registers the storage of the files of documents chosen in the <see cref="FileStorageOptions.SectionName"/>
    /// section (D-069).
    /// </summary>
    private static void AddFileStorage(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<FileStorageOptions>()
            .Bind(configuration.GetSection(FileStorageOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<FileStorageOptions>>(
            new SettingsValidator<FileStorageOptions>(options => options.Problems()));
        services.AddSingleton<LocalFileStorage>();
        services.AddSingleton<S3FileStorage>();
        services.AddSingleton<IFileStorage>(provider => ChosenFileStorage(provider));
        services.AddSingleton<IStoredFiles>(provider => ChosenFileStorage(provider));
    }

    /// <summary>The storage the settings choose, which is both the storage and the list of its files.</summary>
    private static IDocumentFileStore ChosenFileStorage(IServiceProvider provider) =>
        provider.GetRequiredService<IOptions<FileStorageOptions>>().Value.Provider == FileStorageProvider.S3
            ? provider.GetRequiredService<S3FileStorage>()
            : provider.GetRequiredService<LocalFileStorage>();

    /// <summary>
    /// Registers the sending of push notifications from the <see cref="PushOptions.SectionName"/> section: through
    /// Firebase Cloud Messaging when a service account is set, which is checked when the host starts, or nowhere.
    /// </summary>
    private static void AddPush(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(PushOptions.SectionName);
        services.AddOptions<PushOptions>().Bind(section).ValidateOnStart();
        services.AddSingleton<IValidateOptions<PushOptions>>(new SettingsValidator<PushOptions>(options => options.Problems()));
        if (section.Get<PushOptions>()?.IsEnabled != true)
        {
            services.AddSingleton<IPushSender, NoPushSender>();

            return;
        }

        services.AddHttpClient(FcmAccessTokens.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(30));
        services.AddSingleton(provider => FirebaseServiceAccount.Parse(
            File.ReadAllText(provider.GetRequiredService<IOptions<PushOptions>>().Value.ServiceAccountFile!)));
        services.AddSingleton<FcmAccessTokens>();
        services.AddSingleton<IPushSender, FcmPushSender>();
    }

    /// <summary>
    /// Registers the delivery of the queued emails, which runs in the host, from the <see cref="EmailOptions.SectionName"/>
    /// section: to the SMTP server, or to a folder in the pickup directory mode.
    /// </summary>
    private static void AddEmailDelivery(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<EmailOptions>>(
            new SettingsValidator<EmailOptions>(options => options.Problems()));
        services.AddSingleton<IEmailSender>(provider =>
            provider.GetRequiredService<IOptions<EmailOptions>>().Value.Mode == EmailDeliveryMode.PickupDirectory
                ? ActivatorUtilities.CreateInstance<PickupDirectoryEmailSender>(provider)
                : ActivatorUtilities.CreateInstance<SmtpEmailSender>(provider));
        services.AddSingleton<EmailDeliveryProcessor>();
        services.AddHostedService<EmailDeliveryWorker>();
    }

    /// <summary>
    /// Registers the outbox processor and the worker that runs it in the host, from the optional
    /// <see cref="OutboxOptions.SectionName"/> section.
    /// </summary>
    private static void AddOutbox(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OutboxOptions>()
            .Bind(configuration.GetSection(OutboxOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<OutboxOptions>>(
            new SettingsValidator<OutboxOptions>(options => options.Problems()));
        services.AddSingleton<OutboxProcessor>();
        services.AddHostedService<OutboxWorker>();
    }

    /// <summary>
    /// Registers the payment services students pay through online, YooKassa and Stripe, behind the port the
    /// application layer uses, and the protection of their keys.
    /// </summary>
    private static void AddPaymentGateways(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PaymentGatewayOptions>().Bind(configuration.GetSection(PaymentGatewayOptions.SectionName));
        services.AddHttpClient<YooKassaGateway>((provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<PaymentGatewayOptions>>().Value;
            client.BaseAddress = options.YooKassaBaseUrl;
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });
        services.AddHttpClient<StripeGateway>((provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<PaymentGatewayOptions>>().Value;
            client.BaseAddress = options.StripeBaseUrl;
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });
        services.AddTransient<IProviderGateway>(provider => provider.GetRequiredService<YooKassaGateway>());
        services.AddTransient<IProviderGateway>(provider => provider.GetRequiredService<StripeGateway>());
        services.AddScoped<IPaymentGateway, PaymentGateway>();
        services.AddSingleton<ISecretProtector, SecretProtector>();
    }

    /// <summary>
    /// Registers the cipher of the chat texts, which the database context is built with, from validated settings: a
    /// host with missing or invalid keys fails at startup rather than at the first message.
    /// </summary>
    private static void AddChatEncryption(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ChatEncryptionOptions>()
            .Bind(configuration.GetSection(ChatEncryptionOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<ChatEncryptionOptions>>(
            new SettingsValidator<ChatEncryptionOptions>(options => options.Problems()));
        services.AddSingleton(provider => new ChatTextCipher(provider.GetRequiredService<IOptions<ChatEncryptionOptions>>().Value));
    }

    /// <summary>
    /// Registers ASP.NET Core Identity for the sign-in accounts, with the password rules of <see cref="PasswordPolicy"/>,
    /// a lockout after repeated wrong passwords, and data protection keys kept in the database.
    /// </summary>
    private static void AddAccounts(IServiceCollection services)
    {
        services.AddDataProtection()
            .SetApplicationName("AutoElite")
            .PersistKeysToDbContext<AutoEliteDbContext>();

        services.AddIdentityCore<UserAccount>(options =>
            {
                options.Password.RequiredLength = PasswordPolicy.MinLength;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;

                // Failed sign-ins are counted by IdentityService with the limits the school sets.
                options.Lockout.AllowedForNewUsers = true;

                // The sign-in name is the email address, so any character an address may contain is allowed.
                options.User.AllowedUserNameCharacters = string.Empty;
            })
            .AddUserStore<AccountStore>()
            .AddDefaultTokenProviders()
            .AddTokenProvider<InvitationTokenProvider>(InvitationTokenProvider.ProviderName);

        // Password reset and email change links: short-lived, since the user is waiting for them.
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = EmailLinkLifetime);
        services.AddScoped<IIdentityService, IdentityService>();
    }

    /// <summary>
    /// Registers the session tokens and the links to the web client, with their settings checked when the host starts,
    /// and the authentication of requests by access token, with the same rules the tokens are created with.
    /// </summary>
    private static void AddSessions(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtOptions>>(new SettingsValidator<JwtOptions>(options => options.Problems()));
        services.AddOptions<ClientOptions>().Bind(configuration.GetSection(ClientOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<ClientOptions>>(
            new SettingsValidator<ClientOptions>(options => options.Problems()));

        services.AddSingleton<IAccessTokenFactory, JwtAccessTokenFactory>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<ISignInChallenges, SignInChallengeStore>();
        services.AddScoped<ITrustedDevices, TrustedDeviceStore>();
        services.AddSingleton<IClientLinks, ClientLinks>();

        // The host of the API registers the client of its requests first; other hosts know nothing of the client.
        services.TryAddScoped<IClientContext, NoClientContext>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                // Claims keep the names the factory writes, such as "sub" and "role".
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = JwtAccessTokenFactory.ValidationParameters(jwt.Value);
            });
    }

    /// <summary>How long a password reset or email change link is valid.</summary>
    internal static readonly TimeSpan EmailLinkLifetime = TimeSpan.FromHours(2);
}
