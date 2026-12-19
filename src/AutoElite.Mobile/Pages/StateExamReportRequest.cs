using AutoElite.Client.Api.Models;

namespace AutoElite.Mobile.Pages;

/// <summary>What the page of an attempt at the exam in the traffic police is opened with.</summary>
/// <param name="ContractId">The contract of the student.</param>
/// <param name="IsStudent">Whether the student reports their own attempt, which the school then confirms.</param>
/// <param name="Part">The part chosen first: the one not passed yet.</param>
/// <param name="Curator">The curator who gets the report of the student, if any.</param>
public sealed record StateExamReportRequest(Guid ContractId, bool IsStudent, ExamKind Part, string? Curator = null);
