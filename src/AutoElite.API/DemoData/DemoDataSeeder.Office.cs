using AutoElite.Application.Contracts;
using AutoElite.Application.Contracts.ConvertLeadToContract;
using AutoElite.Application.Contracts.GetContractMoney;
using AutoElite.Application.Leads.AddLeadNote;
using AutoElite.Application.Leads.CreateLead;
using AutoElite.Application.Leads.MarkLeadLost;
using AutoElite.Application.Leads.StartLeadWork;
using AutoElite.Application.Leads.SubmitLeadRequest;
using AutoElite.Application.StudyGroups.EnrollInStudyGroup;
using AutoElite.Domain.Entities;

namespace AutoElite.API.DemoData;

/// <content>
/// The work of the office of the demo school: the leads of the last days, new from the website, the form and the
/// phone, in work, lost and one converted into the contract of a new student; a payment at the desk that waits for
/// its money; and the medical certificates the students brought.
/// </content>
internal sealed partial class DemoDataSeeder
{
    private void PlanOffice(DemoSchool school, DemoTimeline timeline, CancellationToken cancellationToken)
    {
        var today = school.Today;

        // A lead created by the administrator waits for a manager; one created by a manager is theirs.
        Task<Guid> Lead(DemoCaller caller, string name, string? phone, string? email, BuiltInListItem source, string? comment, Guid branchId) =>
            SendAsync(
                caller, new CreateLeadCommand(name, phone, email, source.Id, LicenseCategory.B, comment, branchId, null), cancellationToken);

        timeline.At(school.UtcOf(today.AddDays(-2), 14, 10), () => Lead(
            school.Administrator, "Ковалёва Ирина", "+79000000121", null, BuiltInListItems.Website,
            "Хочу учиться на автомате, удобно по вечерам после работы.", school.CentralId));
        timeline.At(school.UtcOf(today.AddDays(-1), 11, 30), () => Lead(
            school.Administrator, "Гусев Павел", null, "pavel.gusev@example.com", BuiltInListItems.Website, null, school.CentralId));
        timeline.At(school.UtcOf(today.AddDays(-1), 18, 45), () => Lead(
            school.Manager, "Егорова Светлана", "+79000000122", null, BuiltInListItems.PhoneCall, "Звонила, спрашивала про рассрочку.",
            school.CentralId));
        timeline.At(school.UtcOf(today.AddDays(-1), 9, 15), () => SendAsync(
            null,
            new SubmitLeadRequestCommand(
                "Захарова Ольга", "+79000000123", null, LicenseCategory.B, "Есть ли занятия по выходным?", school.NorthId,
                _policyVersion),
            cancellationToken));

        timeline.At(school.UtcOf(today.AddDays(-6), 10, 0), async () =>
        {
            var leadId = await Lead(
                school.Manager, "Тихонов Артём", "+79000000124", null, BuiltInListItems.Referral, "Посоветовал Смирнов Олег.", school.CentralId);
            await SendAsync(school.Manager, new StartLeadWorkCommand(leadId), cancellationToken);
            await SendAsync(
                school.Manager, new AddLeadNoteCommand(leadId, "Перезвонить в пятницу: хочет начать с первого числа."), cancellationToken);
        });
        timeline.At(school.UtcOf(today.AddDays(-3), 16, 0), async () =>
        {
            var leadId = await Lead(
                school.NorthManager, "Алиев Тимур", "+79000000125", null, BuiltInListItems.PhoneCall, "Нужна категория B, есть опыт вождения.",
                school.NorthId);
            await SendAsync(school.NorthManager, new StartLeadWorkCommand(leadId), cancellationToken);
        });
        timeline.At(school.UtcOf(today.AddDays(-10), 12, 0), async () =>
        {
            var leadId = await Lead(
                school.Administrator, "Белов Игорь", "+79000000126", null, BuiltInListItems.Advertising, null, school.CentralId);
            await SendAsync(school.Manager, new StartLeadWorkCommand(leadId), cancellationToken);
            await SendAsync(school.Manager, new MarkLeadLostCommand(leadId, BuiltInListItems.OtherSchool.Id, "Выбрал автошколу ближе к дому."), cancellationToken);
        });

        // The new student came from the website: the manager took the lead on, then drew up the contract from it and
        // enrolled him in the group.
        var convertedLead = Guid.Empty;
        timeline.At(school.UtcOf(today.AddDays(-4), 20, 40), async () => convertedLead = await Lead(
            school.Administrator, "Новиков Дмитрий", "+79000000113", null, BuiltInListItems.Website, "Хочу на автомат, начать как можно скорее.",
            school.CentralId));
        timeline.At(school.UtcOf(today.AddDays(-3), 10, 0), () => SendAsync(
            school.Manager, new StartLeadWorkCommand(convertedLead), cancellationToken));
        timeline.At(school.UtcOf(today.AddDays(-2), 11, 0), async () =>
        {
            var conversion = await SendAsync(
                school.Manager,
                new ConvertLeadToContractCommand(
                    convertedLead, school.Students["student3"].UserId, null, null, null, null, null, Language.Russian, school.CourseB,
                    Transmission.Automatic, today.AddDays(-2), today.AddDays(118), Offer: MinorOffer(school)),
                cancellationToken);
            school.Contracts["student3"] = conversion.ContractId;
            var money = await QueryAsync(school.Manager, new GetContractMoneyQuery(conversion.ContractId), cancellationToken);
            await PayAsync(
                school.Manager, conversion.ContractId, money.Schedule[0].Amount, PaymentMethod.BankCard, "Первая часть", true,
                cancellationToken);
            await SendAsync(school.Manager, new EnrollInStudyGroupCommand(school.CentralGroupId, conversion.ContractId), cancellationToken);
        });

        // A bank transfer of the second student that waits for the money to arrive.
        timeline.At(school.UtcOf(today.AddDays(-1), 15, 0), () => PayAsync(
            school.Manager, school.Contracts["student2"], 5000m, PaymentMethod.BankTransfer, "Второй взнос", false, cancellationToken));

        // The medical certificates: a scan of the first student, a photo taken with a phone of the second.
        timeline.At(school.UtcOf(school.Start.AddDays(2), 10, 0), async () =>
        {
            var first = school.Students["student1"];
            await AttachPdfAsync(
                first, EntityKind.User, first.UserId, "Медицинская справка.pdf", MedicalCertificate("Смирнов Олег Дмитриевич"),
                "Медицинская справка 003-В/у", cancellationToken);
            var second = school.Students["student2"];
            await AttachAsync(
                second, EntityKind.User, second.UserId, "Справка.jpg", "image/jpeg",
                DemoDocuments.Jpeg(MedicalCertificate("Волкова Мария Андреевна")), "Фото медицинской справки", cancellationToken);
        });
    }

    // The offer of the converted lead: a student of seventeen, whose mother orders and pays, with the family discount,
    // four extra hours of driving and the car for the state exam, paid in the three parts of the default template.
    private static ContractOffer MinorOffer(DemoSchool school) =>
        new(
            school.Today.AddYears(-17).AddMonths(-4),
            new ContractPartiesData(
                CustomerKind.Person,
                new ContractPersonData(
                    "Новикова", "Елена", "Викторовна", PersonRelation.Mother, "+79000000213", $"novikova@{EmailDomain}",
                    IdentityDocumentKind.Passport, "4510 123456", "ГУ МВД России по г. Москве", school.Today.AddYears(-6),
                    "770-001", "г. Москва, ул. Профсоюзная, д. 12, кв. 40")),
            school.FamilyDiscountId,
            [new ContractServiceInput(school.ExtraHourId, 4), new ContractServiceInput(school.ExamCarId, 1)]);

    /// <summary>Makes the medical certificate of a person for the demo.</summary>
    /// <param name="fullName">The name of the person.</param>
    /// <returns>The document.</returns>
    internal static DemoDocument MedicalCertificate(string fullName) => new(
        "Медицинское заключение 003-В/у",
        [
            $"Выдано: {fullName}",
            "Категории: B",
            "Медицинских противопоказаний к управлению транспортными средствами не выявлено",
            "Действительно: 5 лет",
            "Медицинская организация: Демо-клиника № 1"
        ]);
}
