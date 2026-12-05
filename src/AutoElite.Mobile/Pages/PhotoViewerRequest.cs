namespace AutoElite.Mobile.Pages;

/// <summary>The profile photo of a person, passed to the page that shows it whole.</summary>
/// <param name="DocumentId">The document of the photo.</param>
/// <param name="Name">The name of the person, the title of the page.</param>
public sealed record PhotoViewerRequest(Guid DocumentId, string Name);
