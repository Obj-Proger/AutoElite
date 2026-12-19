namespace AutoElite.Mobile.Pages;

/// <summary>What the page of the medical certificate of a student is opened with.</summary>
/// <param name="StudentId">The student.</param>
/// <param name="Student">The name of the student, over the fields.</param>
/// <param name="Number">The number of the certificate recorded, if any.</param>
/// <param name="Categories">The categories it allows, if given.</param>
/// <param name="IssuedOn">The day it was issued, if recorded.</param>
/// <param name="ValidUntil">The last day it is valid, if recorded.</param>
/// <param name="DocumentId">The scan attached on the site, which is kept, if any.</param>
public sealed record MedicalCertificateRequest(
    Guid StudentId,
    string Student,
    string? Number = null,
    string? Categories = null,
    DateOnly? IssuedOn = null,
    DateOnly? ValidUntil = null,
    Guid? DocumentId = null);
