using AutoElite.API.Common;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.Permissions;
using AutoElite.Application.Permissions.GetRolePermissions;
using AutoElite.Application.Permissions.UpdateRolePermissions;
using AutoElite.Application.PrivacyPolicies.PublishPrivacyPolicy;
using AutoElite.Application.Settings;
using AutoElite.Application.Settings.GetExamSettings;
using AutoElite.Application.Settings.GetLeadSettings;
using AutoElite.Application.Settings.GetSchoolSettings;
using AutoElite.Application.Settings.GetSignInSettings;
using AutoElite.Application.Settings.GetWebsite;
using AutoElite.Application.Settings.PaymentGateway;
using AutoElite.Application.Settings.UpdateExamSettings;
using AutoElite.Application.Settings.UpdateLeadSettings;
using AutoElite.Application.Settings.UpdateMoneySettings;
using AutoElite.Application.Settings.UpdatePaymentScheduleSettings;
using AutoElite.Application.Settings.UpdatePracticeSettings;
using AutoElite.Application.Settings.UpdateSchoolProfile;
using AutoElite.Application.Settings.UpdateSignInSettings;
using AutoElite.Application.SignatureAgreements;
using AutoElite.Application.SignatureAgreements.GetDefaultSignatureAgreement;
using AutoElite.Application.SignatureAgreements.GetSignatureAgreementEditions;
using AutoElite.Application.SignatureAgreements.PublishSignatureAgreement;
using AutoElite.Application.Theory;
using AutoElite.Application.Staff;
using AutoElite.Application.Vehicles;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The settings of the school: read by every signed-in user, changed by administrators; where the website of the
/// school is; and what the website says about the school, which administrators change and anyone reads through
/// <see cref="PublicController"/>; and which permissions the school allows each role.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/settings")]
public sealed class SettingsController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Reads the settings.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The settings.</returns>
    [HttpGet]
    [ProducesResponseType<SchoolSettingsDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetSchoolSettingsQuery(), cancellationToken));

    /// <summary>Reads where the website of the school is, for the links of the mobile application to it.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The address of the website.</returns>
    [HttpGet("website")]
    [ProducesResponseType<WebsiteDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWebsite(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetWebsiteQuery(), cancellationToken));

    /// <summary>Changes the section «Contract and money»: the default currency and the ways the school takes money.</summary>
    /// <param name="command">The money settings.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("money")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateMoney(UpdateMoneySettingsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Reads the section «Leads»: how new leads reach managers, how many leads a manager may have in work and how early
    /// a manager is reminded of a contact.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The rules of leads.</returns>
    [HttpGet("leads")]
    [ProducesResponseType<LeadSettingsDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLeads(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetLeadSettingsQuery(), cancellationToken));

    /// <summary>Changes the section «Leads»; a manager named in an exception must hold the role.</summary>
    /// <param name="command">The rules of leads.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("leads")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateLeads(UpdateLeadSettingsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Reads the section «Admission and exams»: the conditions of the admission to the exams, the free retakes, the
    /// medical certificate, the certificate of training and the rules of the state exam.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The rules of the exams.</returns>
    [HttpGet("exams")]
    [ProducesResponseType<ExamSettingsDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExams(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetExamSettingsQuery(), cancellationToken));

    /// <summary>Changes the section «Admission and exams»; the service of a paid retake must be on sale.</summary>
    /// <param name="command">The rules of the exams.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("exams")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateExams(UpdateExamSettingsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Reads the section «Sign-in security»: who signs in with a code, the lockout, sessions and the access log.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The sign-in rules.</returns>
    [HttpGet("sign-in")]
    [ProducesResponseType<SignInSettingsDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSignIn(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetSignInSettingsQuery(), cancellationToken));

    /// <summary>
    /// Changes the section «Sign-in security»; the rules hold from the next sign-in, and the administrator always signs
    /// in with a code.
    /// </summary>
    /// <param name="command">The sign-in rules.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("sign-in")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateSignIn(UpdateSignInSettingsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Changes the section «Practice»: the cancellation notice of students, the lesson reminders, the quality window
    /// and the low rating threshold.
    /// </summary>
    /// <param name="command">The practice settings.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("practice")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdatePractice(UpdatePracticeSettingsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Changes the section «School profile»: what the public website says about the school, its name, description and
    /// contacts, and the school's time zone.
    /// </summary>
    /// <param name="command">The profile.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("profile")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateProfile(UpdateSchoolProfileCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Publishes a new version of the privacy policy; the website forms ask consent to it from now on, and earlier
    /// consents keep referring to the versions they were given to.
    /// </summary>
    /// <param name="command">The text of the policy.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The number of the new version.</returns>
    [HttpPost("privacy-policy")]
    [ProducesResponseType<int>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PublishPrivacyPolicy(PublishPrivacyPolicyCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Reads every edition of the agreement on the electronic signature with how many users accepted it.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The editions, the one in force first, and the number of active users.</returns>
    [HttpGet("signature-agreement")]
    [ProducesResponseType<SignatureAgreementEditions>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSignatureAgreementEditions(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetSignatureAgreementEditionsQuery(), cancellationToken));

    /// <summary>
    /// Publishes a new edition of the agreement on the electronic signature; every user accepts it at the next sign-in,
    /// and documents signed earlier stay signed under their edition.
    /// </summary>
    /// <param name="command">The text of the agreement.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The number of the new edition.</returns>
    [HttpPost("signature-agreement")]
    [ProducesResponseType<int>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PublishSignatureAgreement(
        PublishSignatureAgreementCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Gives the standard text of the agreement with the name of the school, in the caller's language.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The text, for the school to check and publish.</returns>
    [HttpGet("signature-agreement/default")]
    [ProducesResponseType<string>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDefaultSignatureAgreement(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetDefaultSignatureAgreementQuery(), cancellationToken));

    /// <summary>Reads every permission the school can allow or forbid, with what each role holds now.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The permissions grouped by area, with their roles.</returns>
    [HttpGet("permissions")]
    [ProducesResponseType<RolePermissionMatrix>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRolePermissions(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetRolePermissionsQuery(), cancellationToken));

    /// <summary>Changes whether roles hold permissions; the pairs not listed keep what they hold.</summary>
    /// <param name="command">The changes.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("permissions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateRolePermissions(UpdateRolePermissionsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>
    /// Changes the payment schedule a new contract starts with and the reminders about its parts, in the section
    /// «Contract and money».
    /// </summary>
    /// <param name="command">The default template and the reminders.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("payment-schedule")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdatePaymentSchedule(
        UpdatePaymentScheduleSettingsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Reads the settings of online payment; keys are never returned, only hints to recognise them by.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The settings.</returns>
    [HttpGet("payment-gateway")]
    [ProducesResponseType<PaymentGatewayDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaymentGateway(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetPaymentGatewayQuery(), cancellationToken));

    /// <summary>
    /// Sets the payment service and the school's account in it; empty keys keep the stored ones. A change needs a new
    /// check of the connection before students can pay.
    /// </summary>
    /// <param name="command">The service, the account, the keys and the test mode.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The settings.</returns>
    [HttpPut("payment-gateway")]
    [ProducesResponseType<PaymentGatewayDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfigurePaymentGateway(
        ConfigurePaymentGatewayCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Checks that the payment service accepts the account and the key, and records the check.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The settings.</returns>
    [HttpPost("payment-gateway/check")]
    [ProducesResponseType<PaymentGatewayDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckPaymentGateway(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new CheckPaymentGatewayCommand(), cancellationToken));

    /// <summary>Lets students pay online, or stops it; the connection must be checked first.</summary>
    /// <param name="command">Whether students can pay online.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The settings.</returns>
    [HttpPut("payment-gateway/enabled")]
    [ProducesResponseType<PaymentGatewayDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> SetOnlinePaymentEnabled(
        SetOnlinePaymentEnabledCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Sets the receipts under Federal Law 54-FZ the payment service sends, and the school's taxes on them.</summary>
    /// <param name="command">Whether receipts are sent, the tax system, the VAT rate and the settlement receipts.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The settings.</returns>
    [HttpPut("payment-gateway/receipts")]
    [ProducesResponseType<PaymentGatewayDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdatePaymentReceipts(UpdatePaymentReceiptsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Reads the section «Theory»: the academic hour, the ways to make up a topic, the materials and online lessons.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The rules of the theory.</returns>
    [HttpGet("theory")]
    [ProducesResponseType<TheorySettingsDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTheory(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetTheorySettingsQuery(), cancellationToken));

    /// <summary>Changes the section «Theory»; lessons already planned keep their hours.</summary>
    /// <param name="settings">The rules of the theory.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("theory")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> UpdateTheory(TheorySettingsDetails settings, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new UpdateTheorySettingsCommand(settings), cancellationToken));

    /// <summary>Reads the rules of booking a lesson: the limits, missed lessons and the waiting list.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The rules.</returns>
    [HttpGet("practice-rules")]
    [ProducesResponseType<PracticeRulesDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPracticeRules(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetPracticeRulesQuery(), cancellationToken));

    /// <summary>Changes the rules of booking a lesson; lessons already booked stay as they are.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("practice-rules")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdatePracticeRules(PracticeRulesDetails rules, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new UpdatePracticeRulesCommand(rules), cancellationToken));

    /// <summary>Reads the rules of the fleet: reminders of papers and services, and what instructors do.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The rules.</returns>
    [HttpGet("fleet")]
    [ProducesResponseType<FleetRulesDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFleetRules(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetFleetRulesQuery(), cancellationToken));

    /// <summary>Changes the rules of the fleet; the windows of the vehicles follow the rule about expired insurance.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("fleet")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> UpdateFleetRules(FleetRulesDetails rules, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new UpdateFleetRulesCommand(rules), cancellationToken));

    /// <summary>Reads the rules for the staff: documents, absences and what the staff see of their hours and pay.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The rules.</returns>
    [HttpGet("staff")]
    [ProducesResponseType<StaffRulesDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStaffRules(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetStaffRulesQuery(), cancellationToken));

    /// <summary>Changes the rules for the staff; the windows of the instructors follow the rule about expired licences.</summary>
    /// <param name="rules">The rules.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("staff")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> UpdateStaffRules(StaffRulesDetails rules, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new UpdateStaffRulesCommand(rules), cancellationToken));
}
