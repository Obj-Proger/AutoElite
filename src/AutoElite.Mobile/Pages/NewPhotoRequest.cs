namespace AutoElite.Mobile.Pages;

/// <summary>A picture the user chose for their photo, passed to the page that cuts the photo from it.</summary>
/// <param name="UserId">The signed-in user.</param>
/// <param name="Content">The file of the picture.</param>
public sealed record NewPhotoRequest(Guid UserId, byte[] Content);
