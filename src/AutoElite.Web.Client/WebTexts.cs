using Microsoft.Extensions.Localization;

// The resources are named after the namespace of the site, which this assembly keeps under its own name, so that the
// texts are found both in the browser and on the host, which renders the public pages with them.
[assembly: RootNamespace("AutoElite.Web")]

namespace AutoElite.Web;

/// <summary>
/// The texts of the site, in Resources/WebTexts.resx in English and translated in WebTexts.ru.resx; components take
/// them with <c>IStringLocalizer&lt;WebTexts&gt;</c>, as <c>L["Key"]</c>.
/// </summary>
public sealed class WebTexts;
