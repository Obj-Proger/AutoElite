using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Entities;

/// <summary>
/// An entry of the lead journal about something other than the status or a note: who became responsible for the lead,
/// and the next contacts that were set, made or removed. Part of the lead aggregate.
/// </summary>
public sealed class LeadActivity : BaseEntity
{
    /// <summary>Gets what happened.</summary>
    public LeadActivityKind Kind { get; private set; }

    /// <summary>Gets the UTC time at which it happened.</summary>
    public DateTime OccurredAtUtc { get; private set; }

    /// <summary>Gets the identifier of the user who did it, or <see langword="null"/> for the system, such as the queue.</summary>
    public Guid? ByUserId { get; private set; }

    /// <summary>Gets the manager who became responsible, for <see cref="LeadActivityKind.ManagerAssigned"/>.</summary>
    public Guid? ManagerId { get; private set; }

    /// <summary>Gets the time of the next contact that was set, made or removed, in UTC.</summary>
    public DateTime? ContactAtUtc { get; private set; }

    /// <summary>Gets what the next contact is about, if the one who set it said.</summary>
    public string? Text { get; private set; }

    private LeadActivity(
        Guid id, LeadActivityKind kind, DateTime occurredAtUtc, Guid? byUserId, Guid? managerId, DateTime? contactAtUtc, string? text)
        : base(id)
    {
        Kind = kind;
        OccurredAtUtc = occurredAtUtc;
        ByUserId = byUserId;
        ManagerId = managerId;
        ContactAtUtc = contactAtUtc;
        Text = text;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private LeadActivity()
    {
    }

    /// <summary>Records an entry. Called only by <see cref="Lead"/>, which has validated the values.</summary>
    internal static LeadActivity Record(
        LeadActivityKind kind,
        DateTime utcNow,
        Guid? byUserId,
        Guid? managerId = null,
        DateTime? contactAtUtc = null,
        string? text = null) =>
        new(Guid.CreateVersion7(), kind, utcNow, byUserId, managerId, contactAtUtc, text);
}
