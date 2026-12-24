namespace AutoElite.Web.Schedule;

/// <summary>What the staff enter to book a driving lesson for a student: who, a comment and where to meet.</summary>
public sealed class StudentBooking
{
    /// <summary>Gets or sets the contract of the student.</summary>
    public Guid? ContractId { get; set; }

    /// <summary>Gets or sets the comment to the student.</summary>
    public string Comment { get; set; } = string.Empty;

    /// <summary>Gets the place to meet at.</summary>
    public PlaceDraft Place { get; } = new();

    /// <summary>Gets the comment to send, or nothing when it is empty.</summary>
    public string? SentComment => string.IsNullOrWhiteSpace(Comment) ? null : Comment.Trim();
}
