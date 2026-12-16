using AutoElite.Application.Common.Localization;
using AutoElite.Application.Settings;
using AutoElite.Application.Users;

namespace AutoElite.Application.SignatureAgreements.GetDefaultSignatureAgreement;

/// <summary>Fills the standard text with the name of the school.</summary>
internal sealed class GetDefaultSignatureAgreementQueryHandler(
    SchoolSettingsProvider settingsProvider,
    IUserRepository userRepository,
    ICurrentUser currentUser) : IQueryHandler<GetDefaultSignatureAgreementQuery, string>
{
    /// <inheritdoc />
    public async Task<Result<string>> Handle(GetDefaultSignatureAgreementQuery query, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var caller = await userRepository.GetByIdAsync(currentUser.GetRequiredUserId(), cancellationToken);
        var culture = (caller?.PreferredLanguage ?? SupportedLanguages.Default).ToCulture();

        return AgreementTexts.Format(AgreementTexts.SignatureAgreement, culture, settings.Name);
    }
}
