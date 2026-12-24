using AutoElite.Application.Analytics;
using AutoElite.Application.AccessLog;
using AutoElite.Application.Chats;
using AutoElite.Application.Common.Behaviors;
using AutoElite.Application.Common.Events;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.Contracts;
using AutoElite.Application.Courses;
using AutoElite.Application.Documents;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Exams;
using AutoElite.Application.Leads;
using AutoElite.Application.Notifications;
using AutoElite.Application.Notifications.DrivingLessons;
using AutoElite.Application.Notifications.StaffTasks;
using AutoElite.Application.Pay;
using AutoElite.Application.Payments;
using AutoElite.Application.Payments.Online;
using AutoElite.Application.Payments.Refunds;
using AutoElite.Application.Permissions;
using AutoElite.Application.Questions;
using AutoElite.Application.Settings;
using AutoElite.Application.SignatureAgreements;
using AutoElite.Application.Staff;
using AutoElite.Application.StaffTasks;
using AutoElite.Application.StudyGroups;
using AutoElite.Application.Practice;
using AutoElite.Application.TestSessions;
using AutoElite.Application.TestTemplates;
using AutoElite.Application.TheoryLessons;
using AutoElite.Application.Users;
using AutoElite.Application.Users.Authentication;
using AutoElite.Application.Users.Invitations;
using FluentValidation;
using AutoElite.Application.Vehicles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AutoElite.Application;

/// <summary>Registers the application layer in the dependency injection container.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the dispatcher, the domain event publisher, the error localizer, all request handlers, domain event handlers
    /// and validators found in this assembly,
    /// and the pipeline behaviors in execution order: logging, authorization, validation, then the unit of work.
    /// The host must register <see cref="Common.Abstractions.ICurrentUser"/> and <see cref="Common.Abstractions.IUnitOfWork"/>.
    /// Also registers the system clock as <see cref="TimeProvider"/> unless a clock is already registered,
    /// so that tests can substitute their own.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddScoped<IDomainEventPublisher, DomainEventPublisher>();
        services.AddSingleton<IErrorLocalizer, ResourceErrorLocalizer>();
        services.AddScoped<InvitationSender>();
        services.AddScoped<SessionIssuer>();
        services.AddScoped<ManagedUsers>();
        services.AddScoped<UserRegistration>();
        services.AddScoped<StaffMembers>();
        services.AddScoped<SchoolSettingsProvider>();
        services.AddScoped<IPermissions, RolePermissions>();
        services.AddScoped<CoursePrice>();
        services.AddScoped<LeadAccess>();
        services.AddScoped<LeadManagers>();
        services.AddScoped<LeadCapacity>();
        services.AddScoped<LeadLimits>();
        services.AddScoped<LeadQueue>();
        services.AddScoped<ContractStudents>();
        services.AddScoped<ContractFactory>();
        services.AddScoped<ContractCurators>();
        services.AddScoped<ContractAccess>();
        services.AddScoped<PaymentAccess>();
        services.AddScoped<Theory.TheoryAccess>();
        services.AddScoped<Theory.TheoryBooks>();
        services.AddScoped<Theory.TheoryViews>();
        services.AddScoped<Theory.TheoryStudents>();
        services.AddScoped<Theory.TopicMakeUp>();
        services.AddScoped<Theory.StudentTransfer>();
        services.AddScoped<Theory.GroupSchedulePlanner>();
        services.AddScoped<Theory.LessonShifter>();
        services.AddScoped<Theory.TopicMaterialAccess>();
        services.AddScoped<Theory.SchoolSettingsProviderAccess>();
        services.AddScoped<ContractPricing>();
        services.AddScoped<PaymentGatewaySettingsProvider>();
        services.AddScoped<OnlinePayments>();
        services.AddScoped<ContractRefunds>();
        services.AddScoped<StudyGroupAccess>();
        services.AddScoped<GroupInstructors>();
        services.AddScoped<TheoryLessonAccess>();
        services.AddScoped<LessonInstructors>();
        services.AddScoped<DrivingSlotAccess>();
        services.AddScoped<DrivingContractAccess>();
        services.AddScoped<DrivingInstructors>();
        services.AddScoped<StudentBookings>();
        services.AddScoped<StaffBookings>();
        services.AddScoped<MissedLessons>();
        services.AddScoped<WindowOffers>();
        services.AddScoped<TypicalWeeks>();
        services.AddScoped<VehicleAccess>();
        services.AddScoped<VehicleAvailability>();
        services.AddScoped<InstructorAvailability>();
        services.AddScoped<DrivingWindows>();
        services.AddScoped<WindowSync>();
        services.AddScoped<StaffAccess>();
        services.AddScoped<StaffAbsences>();
        services.AddScoped<StaffPapers>();
        services.AddScoped<StaffViews>();
        services.AddScoped<PayRoll>();
        services.AddScoped<PaySheets>();
        services.AddScoped<VehiclePapers>();
        services.AddScoped<VehicleJournal>();
        services.AddScoped<FleetViews>();
        services.AddScoped<QuestionAccess>();
        services.AddScoped<QuestionContent>();
        services.AddScoped<TestTemplateContent>();
        services.AddScoped<SessionQuestions>();
        services.AddScoped<PracticeContracts>();
        services.AddScoped<TestAttempts>();
        services.AddScoped<ExamAccess>();
        services.AddScoped<Examiners>();
        services.AddScoped<ChatAccess>();
        services.AddScoped<ChatUsers>();
        services.AddScoped<ChatAttachments>();
        services.AddScoped<DirectChats>();
        services.AddScoped<OwnedDocuments>();
        services.AddScoped<LocalTimes>();
        services.AddScoped<Notifier>();
        services.AddScoped<GroupNotifier>();
        services.AddScoped<DrivingLessonReader>();
        services.AddScoped<StaffTaskAccess>();
        services.AddScoped<TaskAssignees>();
        services.AddScoped<TaskSubjects>();
        services.AddScoped<StaffTaskNotices>();
        services.AddScoped<DeadlineTasks>();
        services.AddScoped<DocumentOwners>();
        services.AddScoped<DocumentAccess>();
        services.AddScoped<ReportScopes>();
        services.AddScoped<AccessLogFilters>();
        services.AddScoped<SignatureAgreementStatuses>();
        services.AddScoped<StudentPaths.StudentPaths>();
        services.AddScoped<StudentPaths.ExamRetakes>();
        services.AddScoped<StudentPaths.StudentPathAccess>();
        services.AddScoped<StudentPaths.StateExam.StateExamAttempts>();

        RegisterOpenGenericImplementations(services, typeof(IRequestHandler<,>));
        RegisterOpenGenericImplementations(services, typeof(IValidator<>));
        RegisterOpenGenericImplementations(services, typeof(IDomainEventHandler<>));

        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(AccessLogBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(UnitOfWorkBehavior<,>));

        return services;
    }

    private static void RegisterOpenGenericImplementations(IServiceCollection services, Type openGenericInterface)
    {
        var applicationAssembly = typeof(DependencyInjection).Assembly;

        foreach (var implementationType in applicationAssembly.GetTypes())
        {
            if (implementationType.IsAbstract || implementationType.IsInterface)
                continue;

            foreach (var implementedInterface in implementationType.GetInterfaces())
            {
                if (implementedInterface.IsGenericType && implementedInterface.GetGenericTypeDefinition() == openGenericInterface)
                    services.AddScoped(implementedInterface, implementationType);
            }
        }
    }
}
