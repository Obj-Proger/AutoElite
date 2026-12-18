using AutoElite.Client.Api.Models;

namespace AutoElite.Web.Contracts;

/// <summary>
/// Spreads a price over the parts of a schedule template the way the school does, to show the parts before they are
/// saved: amounts rounded to kopecks or cents, the last part taking what rounding leaves, no part after the end of
/// training, and one part a day. The school plans the saved schedule itself.
/// </summary>
public static class SchedulePlan
{
    private const int MaxParts = 60;

    /// <summary>Plans the parts of a template.</summary>
    /// <param name="template">The template.</param>
    /// <param name="total">The price to spread, above zero.</param>
    /// <param name="start">The first day of training.</param>
    /// <param name="end">The last day of training.</param>
    /// <returns>The parts in the order they are due.</returns>
    public static List<PartDraft> Of(ScheduleTemplateDetails template, decimal total, DateOnly start, DateOnly end)
    {
        ArgumentNullException.ThrowIfNull(template);

        var shares = template.Kind == ScheduleTemplateKind.Monthly
            ? Monthly(start, end)
            : (template.Parts ?? [])
                .Select(part => ((decimal)(part.SharePercent ?? 0), start.AddMonths(part.OffsetMonths ?? 0).AddDays(part.OffsetDays ?? 0)))
                .ToList();

        var planned = new List<PartDraft>(shares.Count);
        var left = total;
        for (var index = 0; index < shares.Count; index++)
        {
            var (share, due) = shares[index];
            var amount = index == shares.Count - 1
                ? left
                : decimal.Round(total * share / 100m, 2, MidpointRounding.AwayFromZero);
            amount = Math.Min(amount, left);
            left -= amount;
            if (amount > 0m)
                planned.Add(new PartDraft { DueDate = due > end ? end : due, Amount = amount });
        }

        return planned
            .GroupBy(part => part.DueDate)
            .Select(day => new PartDraft { DueDate = day.Key, Amount = day.Sum(part => part.Amount) })
            .OrderBy(part => part.DueDate)
            .ToList();
    }

    private static List<(decimal Share, DateOnly Due)> Monthly(DateOnly start, DateOnly end)
    {
        // A part at the start of each month of training that begins before its last day.
        var count = 1;
        while (count < MaxParts && start.AddMonths(count) < end)
            count++;

        var share = 100m / count;

        return Enumerable.Range(0, count).Select(month => (share, start.AddMonths(month))).ToList();
    }
}
