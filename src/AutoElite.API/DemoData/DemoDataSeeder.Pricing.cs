using AutoElite.Application.Pricing.SaveAdditionalService;
using AutoElite.Application.Pricing.SaveDiscount;
using AutoElite.Application.Pricing.SetAdditionalServiceHidden;
using AutoElite.Application.Pricing.SetDiscountHidden;
using AutoElite.Application.Settings.UpdatePaymentScheduleSettings;
using AutoElite.Domain.Entities;

namespace AutoElite.API.DemoData;

/// <summary>The catalogs a contract is priced from, as the administrator of the demo school fills them in.</summary>
internal sealed partial class DemoDataSeeder
{
    // The discounts and the additional services the school offers, one of each hidden as no longer offered, and the
    // rules of the schedules: three parts by default, a reminder three days before a part is due and on the day, and the
    // curator told of an overdue part.
    private async Task SetUpPricingAsync(DemoSchool school, CancellationToken cancellationToken)
    {
        var administrator = school.Administrator;
        school.FamilyDiscountId = await SendAsync(administrator, new SaveDiscountCommand(
                null, "Семейная", "Второй член семьи", DiscountKind.Percent, 5m, null, DiscountScope.Course, null),
            cancellationToken);
        await SendAsync(administrator, new SaveDiscountCommand(
                null, "Студенческая", "По студенческому билету", DiscountKind.Amount, null, 3000m, DiscountScope.Course, null),
            cancellationToken);
        await SendAsync(administrator, new SaveDiscountCommand(
                null, "Зимняя акция", null, DiscountKind.Percent, 10m, null, DiscountScope.Course,
                new DateOnly(school.Today.Year + (school.Today.Month > 2 ? 1 : 0), 2, 28)),
            cancellationToken);
        var repeated = await SendAsync(administrator, new SaveDiscountCommand(
                null, "Повторное обучение", "Ученикам школы на другую категорию", DiscountKind.Percent, 7m, null,
                DiscountScope.Course, null),
            cancellationToken);
        await SendAsync(administrator, new SetDiscountHiddenCommand(repeated, true), cancellationToken);

        school.ExtraHourId = await SendAsync(administrator, new SaveAdditionalServiceCommand(
                null, "Доп. час вождения", "Сверх часов курса", ServiceUnit.Hour, 2000m),
            cancellationToken);
        await SendAsync(administrator, new SaveAdditionalServiceCommand(
                null, "Пересдача внутреннего экзамена", "Теория или вождение", ServiceUnit.Attempt, 1500m),
            cancellationToken);
        school.ExamCarId = await SendAsync(administrator, new SaveAdditionalServiceCommand(
                null, "Аренда автомобиля на экзамен в ГИБДД", "С инструктором", ServiceUnit.Exam, 3500m),
            cancellationToken);
        var certificate = await SendAsync(administrator, new SaveAdditionalServiceCommand(
                null, "Медицинская справка через партнёра", null, ServiceUnit.Once, 2800m),
            cancellationToken);
        await SendAsync(administrator, new SetAdditionalServiceHiddenCommand(certificate, true), cancellationToken);

        await SendAsync(administrator, new UpdatePaymentScheduleSettingsCommand(
                BuiltInScheduleTemplates.ThreeParts.Id, 3, true, true),
            cancellationToken);
    }
}
