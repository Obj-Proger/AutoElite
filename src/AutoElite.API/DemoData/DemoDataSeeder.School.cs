using AutoElite.Application.Branches.CreateBranch;
using AutoElite.Application.Contracts;
using AutoElite.Application.Contracts.CompleteContract;
using AutoElite.Application.Contracts.DrawUpContract;
using AutoElite.Application.Contracts.TerminateContract;
using AutoElite.Application.Courses.AddCourseTopic;
using AutoElite.Application.Courses.CreateCourse;
using AutoElite.Application.Payments.RefundPayment;
using AutoElite.Application.Payments.RegisterPayment;
using AutoElite.Application.PrivacyPolicies.PublishPrivacyPolicy;
using AutoElite.Application.Questions.ImportQuestions;
using AutoElite.Application.Settings.UpdateSchoolProfile;
using AutoElite.Application.StudyGroups.CreateStudyGroup;
using AutoElite.Application.StudyGroups.EnrollInStudyGroup;
using AutoElite.Application.TestTemplates;
using AutoElite.Application.TestTemplates.CreateTestTemplate;
using AutoElite.Application.Places.CreatePlace;
using AutoElite.Application.Users.GrantRole;
using AutoElite.Application.Vehicles.DeactivateVehicle;
using AutoElite.Application.Vehicles.RegisterVehicle;

namespace AutoElite.API.DemoData;

/// <content>
/// The school of the demo: its set-up five months ago, its people, the contracts of the students and the two groups,
/// then the training, the office and the chats (see the other parts), all on one <see cref="DemoTimeline"/>.
/// </content>
internal sealed partial class DemoDataSeeder
{
    // How long ago the school was set up, and how long the groups have been training.
    private const int DaysSinceOpening = 160;
    private const int DaysBehind = 21;

    // How far the theory lessons are planned ahead.
    private const int DaysAhead = 21;

    private async Task<DemoFacts> CreateAsync(string password, CancellationToken cancellationToken)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(DemoCatalog.TimeZoneId);
        var now = clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, zone));
        var school = new DemoSchool(zone, today, today.AddDays(-DaysBehind), now);
        school.Facts.CreatedAt = school.LocalOf(now);
        var timeline = new DemoTimeline(clock);

        clock.Set(school.UtcOf(today.AddDays(-DaysSinceOpening), 9, 0));
        await SetUpAsync(school, password, cancellationToken);

        PlanGraduate(school, timeline, cancellationToken);
        timeline.At(school.UtcOf(school.Start, 9, 0), () => OpenGroupsAsync(school, timeline, cancellationToken));
        PlanLeavingStudent(school, timeline, cancellationToken);
        PlanOffice(school, timeline, cancellationToken);
        PlanChats(school, timeline, cancellationToken);
        await timeline.RunAsync();

        // The present: the lessons offered for the coming two weeks, some already booked.
        clock.Reset();
        await OfferFutureDrivingAsync(school, cancellationToken);
        await SecureSignInAsync(school, cancellationToken);

        return school.Facts;
    }

    // The school as the administrator sets it up: the branches with their places, the vehicles, the courses, the
    // people and their avatars, the question bank and the tests, and the exam route of the driving instructor.
    private async Task SetUpAsync(DemoSchool school, string password, CancellationToken cancellationToken)
    {
        var administrator = await RegisterAsync(DemoCatalog.Administrator, null, password, cancellationToken);
        school.Administrator = administrator;

        // The website first: the profile and the privacy policy, which everyone invited later agrees to.
        await SendAsync(administrator, new UpdateSchoolProfileCommand(
                DemoCatalog.SchoolName, DemoCatalog.SchoolDescription, DemoCatalog.SchoolPhone, DemoCatalog.SchoolEmail,
                DemoCatalog.TimeZoneId),
            cancellationToken);
        _policyVersion = await SendAsync(administrator, new PublishPrivacyPolicyCommand(DemoCatalog.PrivacyPolicy), cancellationToken);
        (school.CentralId, school.CentralPlaceId) = await CreateBranchAsync(DemoCatalog.Central);
        (school.NorthId, school.NorthPlaceId) = await CreateBranchAsync(DemoCatalog.North);

        foreach (var vehicle in DemoCatalog.Vehicles)
        {
            var vehicleId = await SendAsync(administrator, new RegisterVehicleCommand(
                    vehicle.Plate, vehicle.Make, vehicle.Model, vehicle.Year, LicenseCategory.B, vehicle.Transmission,
                    vehicle.North ? school.NorthId : school.CentralId),
                cancellationToken);
            school.Vehicles[vehicle.Plate] = vehicleId;
            if (!vehicle.InService)
                await SendAsync(administrator, new DeactivateVehicleCommand(vehicleId), cancellationToken);
        }

        foreach (var course in DemoCatalog.Courses)
        {
            var courseId = await SendAsync(administrator, new CreateCourseCommand(
                    course.Name, course.Category, course.Price, null, course.TheoryHours, course.PracticeHours, course.Description),
                cancellationToken);
            school.CourseB = school.CourseB == Guid.Empty ? courseId : school.CourseB;
        }

        await SetUpPricingAsync(school, cancellationToken);

        foreach (var topic in DemoQuestions.Topics)
        {
            school.TopicIds.Add(
                await SendAsync(administrator, new AddCourseTopicCommand(school.CourseB, topic.Title, null), cancellationToken));
        }

        await SetUpTheoryAsync(school, administrator, cancellationToken);

        school.Manager = await RegisterStaffAsync(DemoCatalog.Manager);
        school.NorthManager = await RegisterStaffAsync(DemoCatalog.NorthManager);
        school.Theory = await RegisterStaffAsync(DemoCatalog.TheoryInstructor);
        school.NorthTheory = await RegisterStaffAsync(DemoCatalog.NorthTheoryInstructor);
        school.Driving = await RegisterStaffAsync(DemoCatalog.DrivingInstructor);
        school.SecondDriving = await RegisterStaffAsync(DemoCatalog.SecondDrivingInstructor);
        school.NorthDriving = await RegisterStaffAsync(DemoCatalog.NorthDrivingInstructor);
        foreach (var student in DemoCatalog.Students)
            school.Students[student.Login] = await RegisterStaffAsync(student);

        // The manager of the northern branch also learns to drive there, as a student.
        await SendAsync(administrator, new GrantRoleCommand(school.NorthManager.UserId, UserRole.Student), cancellationToken);
        school.Students[DemoCatalog.NorthManager.Login] = school.NorthManager with { Role = UserRole.Student };

        var seed = 1;
        foreach (var person in DemoCatalog.People)
        {
            if (person.Avatar is { } scene)
                await SetAvatarAsync(school.CallerOf(person), scene, seed * 7, cancellationToken);

            seed++;
        }

        await ImportQuestionsAsync(school, cancellationToken);
        school.MeetingPlaceId = await SendAsync(administrator, new CreatePlaceCommand(
                "Метро «Текстильщики»",
                PlaceKind.MeetingPoint,
                DemoCatalog.City,
                "Волгоградский проспект, 42, выход 4",
                "https://yandex.ru/maps/?text=метро%20Текстильщики",
                "Машина ждёт у выхода 4, на парковке у остановки.",
                school.CentralId),
            cancellationToken);

        async Task<(Guid BranchId, Guid PlaceId)> CreateBranchAsync(DemoBranch branch)
        {
            var branchId = await SendAsync(administrator, new CreateBranchCommand(
                branch.Name, DemoCatalog.City, branch.Address, branch.Phone, DemoCatalog.TimeZoneId), cancellationToken);
            var placeId = await SendAsync(administrator, new CreatePlaceCommand(
                    branch.GroundName, PlaceKind.TrainingGround, DemoCatalog.City, branch.GroundAddress, null, branch.GroundDescription,
                    branchId),
                cancellationToken);

            return (branchId, placeId);
        }

        Task<DemoCaller> RegisterStaffAsync(DemoPerson person) =>
            RegisterAsync(person, person.North ? school.NorthId : school.CentralId, password, cancellationToken);
    }

    // The question bank, imported topic by topic from workbooks with their pictures as a theory instructor would, and
    // the tests drawn from it: a mock exam of twenty questions and a short test on signs and road markings.
    private async Task ImportQuestionsAsync(DemoSchool school, CancellationToken cancellationToken)
    {
        for (var index = 0; index < DemoQuestions.Topics.Count; index++)
        {
            var archive = DemoQuestionFiles.Zip([.. DemoQuestions.Topics[index].Questions]);
            await using var content = new MemoryStream(archive);
            await SendAsync(
                school.Theory,
                new ImportQuestionsCommand(content, $"тема-{index + 1}.zip", school.TopicIds[index], QuestionSource.School),
                cancellationToken);
        }

        school.ExamTemplateId = await SendAsync(school.Theory, new CreateTestTemplateCommand(
            "Пробный экзамен", LicenseCategory.B, 20, 20, 2, null, 0, 0, [new TestBlockInput(20, null)]), cancellationToken);
        await SendAsync(school.Theory, new CreateTestTemplateCommand(
                "Знаки и разметка", LicenseCategory.B, 10, 10, 1, null, 0, 0,
                [new TestBlockInput(5, [school.TopicIds[1]]), new TestBlockInput(5, [school.TopicIds[2]])]),
            cancellationToken);
    }

    // Every demo student is an adult, born on a day of their own between 1990 and 2006.
    private static DateOnly BirthDateOf(string login)
    {
        var seed = login.Sum(character => character);

        return new DateOnly(1990 + seed % 17, 1 + seed % 12, 1 + seed % 28);
    }

    // Draws up a contract on the course of category B for a student, from a day, with a scanned copy of it.
    private async Task<Guid> DrawUpAsync(
        DemoSchool school, DemoCaller manager, string login, Transmission transmission, DateOnly start, Guid branchId,
        CancellationToken cancellationToken)
    {
        var student = school.Students[login];
        var contractId = await SendAsync(manager, new DrawUpContractCommand(
            student.UserId, school.CourseB, transmission, start, start.AddDays(120), BranchId: branchId,
            Offer: new ContractOffer(BirthDateOf(login))), cancellationToken);
        school.Contracts[login] = contractId;
        var person = DemoCatalog.People.Single(candidate => candidate.Login == login);
        await AttachPdfAsync(
            manager,
            EntityKind.Contract,
            contractId,
            "Договор.pdf",
            new DemoDocument("Договор на обучение", [
                $"Ученик: {person.FullName}",
                "Курс: Категория B",
                $"Коробка передач: {(transmission == Transmission.Manual ? "механическая" : "автоматическая")}",
                $"Начало обучения: {start:dd.MM.yyyy}",
                "Стоимость: 62 000 ₽"
            ]),
            "Подписанный договор",
            cancellationToken);

        return contractId;
    }

    private Task<Guid> PayAsync(
        DemoCaller manager,
        Guid contractId,
        decimal amount,
        PaymentMethod method,
        string purpose,
        bool confirm,
        CancellationToken cancellationToken) =>
        SendAsync(manager, new RegisterPaymentCommand(contractId, amount, method, purpose, ConfirmNow: confirm), cancellationToken);

    // The group B-1 of the central branch and B-2 of the northern one start: their contracts, payments and enrolments,
    // and everything the three weeks of training brought (see the training part).
    private async Task OpenGroupsAsync(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        var start = school.Start;
        string[] centralManual = ["student1", "student2", "student4", "student5", "student7"];
        foreach (var login in centralManual)
            await DrawUpAsync(school, school.Manager, login, Transmission.Manual, start, school.CentralId, cancellationToken);

        await PayAsync(
            school.Manager, school.Contracts["student1"], 31000m, PaymentMethod.BankCard, "Первый взнос", true, cancellationToken);
        await PayAsync(school.Manager, school.Contracts["student2"], 20000m, PaymentMethod.Cash, "Первый взнос", true, cancellationToken);
        await PayAsync(
            school.Manager, school.Contracts["student4"], 62000m, PaymentMethod.BankTransfer, "Оплата обучения", true, cancellationToken);
        await PayAsync(
            school.Manager, school.Contracts["student5"], 62000m, PaymentMethod.BankCard, "Оплата обучения", true, cancellationToken);
        await PayAsync(school.Manager, school.Contracts["student7"], 10000m, PaymentMethod.Cash, "Первый взнос", true, cancellationToken);

        // In the north the administrator draws up the contract of the manager, who may not draw up their own.
        await DrawUpAsync(
            school, school.Administrator, DemoCatalog.NorthManager.Login, Transmission.Automatic, start, school.NorthId, cancellationToken);
        await DrawUpAsync(school, school.NorthManager, "student8", Transmission.Automatic, start, school.NorthId, cancellationToken);
        await PayAsync(
            school.Administrator,
            school.Contracts[DemoCatalog.NorthManager.Login],
            31000m,
            PaymentMethod.BankTransfer,
            "Первый взнос",
            true,
            cancellationToken);
        await PayAsync(
            school.NorthManager, school.Contracts["student8"], 62000m, PaymentMethod.BankCard, "Оплата обучения", true, cancellationToken);

        school.CentralGroupId = await SendAsync(school.Manager, new CreateStudyGroupCommand(
            "B-1", school.CourseB, school.Theory.UserId, start, start.AddDays(90), 20, school.CentralId), cancellationToken);
        foreach (var login in centralManual)
        {
            await SendAsync(
                school.Manager, new EnrollInStudyGroupCommand(school.CentralGroupId, school.Contracts[login]), cancellationToken);
        }

        school.NorthGroupId = await SendAsync(school.NorthManager, new CreateStudyGroupCommand(
            "B-2", school.CourseB, school.NorthTheory.UserId, start, start.AddDays(90), 12, school.NorthId), cancellationToken);
        foreach (var login in new[] { DemoCatalog.NorthManager.Login, "student8" })
        {
            await SendAsync(
                school.NorthManager, new EnrollInStudyGroupCommand(school.NorthGroupId, school.Contracts[login]), cancellationToken);
        }

        await PlanTheoryAsync(school, timeline, cancellationToken);
        await ChooseInstructorsAsync(school, timeline, cancellationToken);
        await PlanPastDrivingAsync(school, timeline, cancellationToken);
        await OfferStartedDrivingAsync(school, timeline, cancellationToken);
        await PlanExamsAsync(school, timeline, cancellationToken);
        PlanTests(school, timeline, cancellationToken);
        PlanPractice(school, timeline, cancellationToken);
        await PlanTasksAsync(school, timeline, cancellationToken);

        // The second instalment of the first student, paid just before the demo is created, so that the summary of the
        // current month, which the application opens first, has money in it on any day of the month.
        timeline.At(school.Now.AddMinutes(-10), () => PayAsync(
            school.Manager, school.Contracts["student1"], 31000m, PaymentMethod.BankCard, "Второй взнос", true, cancellationToken));
    }

    // The graduate: a contract five months ago, a few lessons with the instructor of the manual car, paid in full and
    // completed two weeks ago.
    private void PlanGraduate(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        var start = school.Today.AddDays(-150);
        timeline.At(school.UtcOf(start, 10, 0), async () =>
        {
            var contractId = await DrawUpAsync(
                school, school.Manager, "student6", Transmission.Manual, start, school.CentralId, cancellationToken);
            await PayAsync(school.Manager, contractId, 62000m, PaymentMethod.BankCard, "Оплата обучения", true, cancellationToken);
            await OfferPastLessonsAsync(school, timeline, "student6", start.AddDays(7), 6, cancellationToken);
        });
        timeline.At(school.UtcOf(school.Today.AddDays(-14), 12, 0), () => SendAsync(
            school.Manager, new CompleteContractCommand(school.Contracts["student6"], school.Today.AddDays(-14)), cancellationToken));
    }

    // The student who leaves: a second instalment, then the contract terminated after a move, with that instalment
    // returned.
    private void PlanLeavingStudent(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        var secondPayment = Guid.Empty;
        timeline.At(school.UtcOf(school.Start.AddDays(4), 11, 0), async () => secondPayment = await PayAsync(
            school.Manager, school.Contracts["student7"], 10000m, PaymentMethod.BankCard, "Второй взнос", true, cancellationToken));
        timeline.At(school.UtcOf(school.Today.AddDays(-7), 15, 0), async () =>
        {
            await SendAsync(
                school.Manager,
                new TerminateContractCommand(school.Contracts["student7"], "Переезд в другой город", school.Today.AddDays(-7)),
                cancellationToken);
            await SendAsync(school.Manager, new RefundPaymentCommand(secondPayment, "Возврат при расторжении договора"), cancellationToken);
        });
    }
}
