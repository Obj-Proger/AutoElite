using AutoElite.Client.Api.Models;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Leads;

/// <summary>The words of a lead in the language of the user, as the application names them: its status and its source.</summary>
internal static class LeadTexts
{
    /// <summary>Gives the name of the status of a lead, for its badge.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="status">The status.</param>
    /// <returns>The name, such as «В работе».</returns>
    public static string StatusName(this IStringLocalizer<WebTexts> L, LeadStatus? status) => status switch
    {
        LeadStatus.InProgress => L["Lead.InProgress"],
        LeadStatus.Converted => L["Lead.Converted"],
        LeadStatus.Lost => L["Lead.Lost"],
        _ => L["Lead.New"]
    };

    /// <summary>Gives the tone of the badge of a status, as the application colors it.</summary>
    /// <param name="status">The status.</param>
    /// <returns>The class of the tone: gold for a new lead, green for a contract, red for a declined one.</returns>
    public static string ToneOf(LeadStatus? status) => status switch
    {
        LeadStatus.New => "accent",
        LeadStatus.Converted => "success",
        LeadStatus.Lost => "danger",
        _ => string.Empty
    };

    /// <summary>Gives the name of the channel a lead came through.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="source">The channel.</param>
    /// <returns>The name, such as «Звонок».</returns>
    public static string SourceName(this IStringLocalizer<WebTexts> L, LeadSource? source) => source switch
    {
        LeadSource.Website => L["Lead.Website"],
        LeadSource.PhoneCall => L["Lead.PhoneCall"],
        LeadSource.WalkIn => L["Lead.WalkIn"],
        LeadSource.Referral => L["Lead.Referral"],
        LeadSource.SocialMedia => L["Lead.SocialMedia"],
        LeadSource.Advertising => L["Lead.Advertising"],
        _ => L["Lead.Other"]
    };
}
