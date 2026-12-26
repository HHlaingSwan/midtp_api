using Idtp.Entity.Common;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Idtp.Controller.Extensions;

public static class FriendlyMessageFormatter
{
    public static string FormatAppError(AppError error)
    {
        if (string.Equals(error.Code, "concurrency_conflict", StringComparison.OrdinalIgnoreCase))
        {
            return "This record was updated elsewhere while you were editing. Please refresh the page and try again.";
        }

        var baseMessage = CleanTechnicalText(error.Message);

        if (error.FieldErrors is not { Count: > 0 })
        {
            return string.IsNullOrWhiteSpace(baseMessage)
                ? GetDefaultErrorMessage(error.Type)
                : baseMessage;
        }

        var parts = new List<string>();
        foreach (var (field, messages) in error.FieldErrors)
        {
            if (messages is null || messages.Length == 0)
            {
                continue;
            }

            var label = HumanizeFieldName(field);
            var detail = CleanTechnicalText(messages[0]);
            if (string.IsNullOrWhiteSpace(detail))
            {
                continue;
            }

            parts.Add(string.IsNullOrEmpty(label) ? detail : $"{label}: {detail}");
        }

        if (parts.Count == 0)
        {
            return string.IsNullOrWhiteSpace(baseMessage)
                ? GetDefaultErrorMessage(error.Type)
                : baseMessage;
        }

        return string.Join(" ", parts);
    }

    public static string FormatModelState(ModelStateDictionary modelState)
    {
        ArgumentNullException.ThrowIfNull(modelState);

        var parts = new List<string>();

        foreach (var (rawKey, entry) in modelState)
        {
            if (entry.Errors.Count == 0)
            {
                continue;
            }

            var fieldLabel = HumanizeFieldName(rawKey);
            var rawError = entry.Errors[0].ErrorMessage;

            var friendly = NormalizeModelBindingError(rawError, fieldLabel);
            if (!string.IsNullOrWhiteSpace(friendly) && !parts.Contains(friendly, StringComparer.Ordinal))
            {
                parts.Add(friendly);
            }
        }

        return parts.Count > 0
            ? string.Join(" ", parts)
            : "Some of the submitted information is invalid. Please review your input and try again.";
    }

    public static (int StatusCode, string Message) FormatDatabaseException(DbUpdateException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is DbUpdateConcurrencyException)
        {
            return (
                StatusCodes.Status409Conflict,
                "This record was updated elsewhere while you were editing. Please refresh the page and try again.");
        }

        if (exception.InnerException is PostgresException pg)
        {
            return pg.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => (
                    StatusCodes.Status409Conflict,
                    FormatUniqueViolation(pg.ConstraintName)),

                PostgresErrorCodes.ForeignKeyViolation => (
                    StatusCodes.Status409Conflict,
                    "This action could not be completed because a linked record is missing or other records still depend on this item."),

                PostgresErrorCodes.NotNullViolation => (
                    StatusCodes.Status400BadRequest,
                    string.IsNullOrWhiteSpace(pg.ColumnName)
                        ? "A required field was left blank. Please fill in all required fields and try again."
                        : $"{HumanizeFieldName(pg.ColumnName)} is required."),

                PostgresErrorCodes.CheckViolation => (
                    StatusCodes.Status400BadRequest,
                    "One or more submitted values are outside the allowed range. Please check your input and try again."),

                PostgresErrorCodes.StringDataRightTruncation => (
                    StatusCodes.Status400BadRequest,
                    "One or more text fields exceed the maximum allowed length. Please shorten your input and try again."),

                PostgresErrorCodes.NumericValueOutOfRange => (
                    StatusCodes.Status400BadRequest,
                    "One or more numeric values are too large or out of range. Please check the numbers entered."),

                _ => (
                    StatusCodes.Status400BadRequest,
                    "Unable to save changes to the database. Please verify your information and try again.")
            };
        }

        return (
            StatusCodes.Status500InternalServerError,
            "Unable to save your changes right now due to a database error. Please try again shortly.");
    }

    private static string FormatUniqueViolation(string? constraintName)
    {
        if (string.IsNullOrWhiteSpace(constraintName))
        {
            return "A record with these details already exists. Please use a unique value.";
        }

        var lower = constraintName.ToLowerInvariant();
        if (lower.Contains("email", StringComparison.Ordinal))
        {
            return "This email address is already registered. Please sign in or use a different email.";
        }

        if (lower.Contains("phone", StringComparison.Ordinal))
        {
            return "This phone number is already registered. Please use a different phone number.";
        }

        if (lower.Contains("code", StringComparison.Ordinal))
        {
            return "This code is already in use. Please enter a different code.";
        }

        if (lower.Contains("license", StringComparison.Ordinal))
        {
            return "This license number is already registered to an organization or profile.";
        }

        if (lower.Contains("member", StringComparison.Ordinal))
        {
            return "This person is already a member or has a pending invitation in this organization.";
        }

        return "A record with these details already exists. Please check for duplicates and try again.";
    }

    private static string NormalizeModelBindingError(string? rawError, string fieldLabel)
    {
        if (string.IsNullOrWhiteSpace(rawError))
        {
            return string.IsNullOrEmpty(fieldLabel)
                ? "Please provide a valid value."
                : $"{fieldLabel}: Please provide a valid value.";
        }

        if (rawError.Contains("The request field is required", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("non-empty request body is required", StringComparison.OrdinalIgnoreCase))
        {
            return "Request details are missing. Please fill in the form and try again.";
        }

        if (rawError.Contains("could not be converted to System.Guid", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrEmpty(fieldLabel)
                ? "Please select a valid item."
                : $"{fieldLabel}: Please select a valid option.";
        }

        if (rawError.Contains("could not be converted to", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("is not valid for", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("JSON", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrEmpty(fieldLabel)
                ? "One of the fields has an invalid format. Please check your input."
                : $"{fieldLabel}: Invalid format or selection.";
        }

        var cleaned = CleanTechnicalText(rawError);
        return !string.IsNullOrEmpty(fieldLabel) && !cleaned.StartsWith(fieldLabel, StringComparison.OrdinalIgnoreCase)
            ? $"{fieldLabel}: {cleaned}"
            : cleaned;
    }

    private static string CleanTechnicalText(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return string.Empty;
        }

        var text = message.Trim();
        if (text.Contains("Idempotency-Key", StringComparison.OrdinalIgnoreCase))
        {
            return "This action was already submitted or is still being processed. Please wait a moment and try again.";
        }

        if (text.Contains("expected_version", StringComparison.OrdinalIgnoreCase))
        {
            return "This record was updated elsewhere. Please refresh the page and try again.";
        }

        return text;
    }

    private static string HumanizeFieldName(string? rawField)
    {
        if (string.IsNullOrWhiteSpace(rawField))
        {
            return string.Empty;
        }

        var cleaned = rawField.Trim();
        if (cleaned.StartsWith("$.", StringComparison.Ordinal))
        {
            cleaned = cleaned[2..];
        }

        if (string.Equals(cleaned, "$", StringComparison.Ordinal) ||
            string.Equals(cleaned, "request", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        var lastSegment = cleaned.Split('.').Last();
        var bracketIdx = lastSegment.IndexOf('[', StringComparison.Ordinal);
        if (bracketIdx > 0)
        {
            lastSegment = lastSegment[..bracketIdx];
        }

        var words = lastSegment
            .Replace("_en", " (English)", StringComparison.OrdinalIgnoreCase)
            .Replace("_my", " (Myanmar)", StringComparison.OrdinalIgnoreCase)
            .Replace("_id", "", StringComparison.OrdinalIgnoreCase)
            .Split('_', StringSplitOptions.RemoveEmptyEntries);

        if (words.Length == 0)
        {
            return string.Empty;
        }

        words[0] = char.ToUpperInvariant(words[0][0]) + words[0][1..];
        return string.Join(' ', words);
    }

    private static string GetDefaultErrorMessage(ErrorType type) =>
        type switch
        {
            ErrorType.Validation => "Please check the highlighted fields and try again.",
            ErrorType.Unauthorized => "Your session has expired or you are not signed in. Please sign in to continue.",
            ErrorType.Forbidden => "You do not have permission to perform this action.",
            ErrorType.NotFound => "The requested item could not be found or is no longer available.",
            ErrorType.Conflict => "This action conflicts with the current state of the record. Please refresh and try again.",
            ErrorType.RateLimited => "Too many attempts in a short period. Please wait a moment before trying again.",
            ErrorType.Unavailable => "The service is temporarily unavailable. Please try again shortly.",
            _ => "Something went wrong while processing your request. Please try again."
        };
}
