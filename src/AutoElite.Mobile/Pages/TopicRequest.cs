namespace AutoElite.Mobile.Pages;

/// <summary>A topic of the programme of a student, passed to the page of the topic and to its test.</summary>
/// <param name="ContractId">The contract of the student.</param>
/// <param name="TopicId">The topic.</param>
/// <param name="Title">The title of the topic, shown until the topic is read.</param>
public sealed record TopicRequest(Guid ContractId, Guid TopicId, string Title);
