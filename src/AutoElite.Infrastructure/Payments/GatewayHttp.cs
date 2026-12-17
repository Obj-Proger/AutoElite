using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using AutoElite.Application.Common;
using Microsoft.Extensions.Logging;

namespace AutoElite.Infrastructure.Payments;

/// <summary>
/// Sends a request to a payment service and maps the answer to the contract of the port: a refusal the service
/// explains becomes a validation error with its explanation, a rejected key the credentials error, and anything else,
/// a timeout or a failure of the service, the error that leaves the outcome unknown.
/// </summary>
internal static partial class GatewayHttp
{
    /// <summary>The longest explanation of a refusal kept from the service.</summary>
    public const int MaxDetailLength = 500;

    /// <summary>Sends the request and reads the JSON answer.</summary>
    /// <param name="client">The client of the service.</param>
    /// <param name="request">The request.</param>
    /// <param name="readDetail">Reads the explanation of a refusal from the service's error body.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public static async Task<Result<JsonNode>> SendAsync(
        HttpClient client,
        HttpRequestMessage request,
        Func<JsonNode?, string?> readDetail,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            LogUnreachable(logger, request.RequestUri, exception);
            return Result.Failure<JsonNode>(ApplicationErrors.PaymentService.Unreachable);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogUnreachable(logger, request.RequestUri, exception);
            return Result.Failure<JsonNode>(ApplicationErrors.PaymentService.Unreachable);
        }

        using (response)
        {
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            var body = TryParse(text);
            if (response.IsSuccessStatusCode)
            {
                return body is null
                    ? Result.Failure<JsonNode>(ApplicationErrors.PaymentService.Unreachable)
                    : Result.Success(body);
            }

            var status = (int)response.StatusCode;
            LogRefused(logger, request.RequestUri, status);

            return response.StatusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    Result.Failure<JsonNode>(ApplicationErrors.PaymentService.InvalidCredentials),
                HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout or HttpStatusCode.Conflict =>
                    Result.Failure<JsonNode>(ApplicationErrors.PaymentService.Unreachable),
                _ when status >= 500 => Result.Failure<JsonNode>(ApplicationErrors.PaymentService.Unreachable),
                _ => Result.Failure<JsonNode>(Rejected(readDetail(body)))
            };
        }
    }

    /// <summary>The refusal error, carrying the service's explanation when it gave one.</summary>
    /// <param name="detail">The explanation.</param>
    public static Error Rejected(string? detail) =>
        string.IsNullOrWhiteSpace(detail)
            ? ApplicationErrors.PaymentService.Rejected
            : ApplicationErrors.PaymentService.Rejected with
            {
                Message = detail.Length > MaxDetailLength ? detail[..MaxDetailLength] : detail
            };

    /// <summary>Formats an amount in major units with the digits of the currency and a dot, as the services take it.</summary>
    /// <param name="amount">The amount.</param>
    /// <param name="minorUnits">The digits after the point of the currency.</param>
    public static string Major(decimal amount, int minorUnits) =>
        decimal.Round(amount, minorUnits, MidpointRounding.AwayFromZero).ToString("F" + minorUnits, CultureInfo.InvariantCulture);

    /// <summary>Converts an amount to minor units, as Stripe takes it.</summary>
    /// <param name="amount">The amount in major units.</param>
    /// <param name="minorUnits">The digits after the point of the currency.</param>
    public static long Minor(decimal amount, int minorUnits) =>
        (long)decimal.Round(amount * Pow10(minorUnits), 0, MidpointRounding.AwayFromZero);

    /// <summary>Converts an amount in minor units back to major units.</summary>
    /// <param name="amount">The amount in minor units.</param>
    /// <param name="minorUnits">The digits after the point of the currency.</param>
    public static decimal FromMinor(long amount, int minorUnits) => amount / Pow10(minorUnits);

    /// <summary>Reads a decimal written as a string or a number.</summary>
    /// <param name="node">The node.</param>
    public static decimal? Decimal(JsonNode? node) =>
        node switch
        {
            null => null,
            JsonValue value when value.TryGetValue<string>(out var text)
                && decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) => parsed,
            JsonValue value when value.TryGetValue<decimal>(out var number) => number,
            _ => null
        };

    /// <summary>Reads a string, or nothing for a missing or non-string node.</summary>
    /// <param name="node">The node.</param>
    public static string? String(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    /// <summary>Cuts a text to the length a service accepts.</summary>
    /// <param name="text">The text.</param>
    /// <param name="maxLength">The longest accepted text.</param>
    public static string Cut(string text, int maxLength) => text.Length <= maxLength ? text : text[..maxLength];

    /// <summary>Parses a JSON body, or gives nothing for a body that is not JSON.</summary>
    /// <param name="text">The body.</param>
    public static JsonNode? TryParse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        try
        {
            return JsonNode.Parse(text);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    private static decimal Pow10(int digits)
    {
        var factor = 1m;
        for (var i = 0; i < digits; i++)
            factor *= 10m;

        return factor;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The payment service at {Uri} could not be reached.")]
    private static partial void LogUnreachable(ILogger logger, Uri? uri, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The payment service at {Uri} answered with status {Status}.")]
    private static partial void LogRefused(ILogger logger, Uri? uri, int status);
}
