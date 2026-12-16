namespace AutoElite.Application.Settings.GetSignInSettings;

/// <summary>Reads the section «Sign-in security» of the settings; only administrators see how sign-in is protected.</summary>
[RequireRoles(UserRole.Administrator)]
public sealed record GetSignInSettingsQuery : IQuery<SignInSettingsDetails>;
