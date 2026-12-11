using Blackbird.Applications.Sdk.Common.Exceptions;
using Manatee.Trello;

namespace Apps.Trello.Utils;

/// <summary>
/// Translates exceptions thrown by Manatee.Trello into Blackbird plugin exceptions.
/// Only exception types are changed: successful calls are not affected, and exceptions that
/// are already plugin exceptions (or are unknown) are passed through untouched.
/// </summary>
public static class TrelloErrorHandler
{
    public static async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception ex) when (Translate(ex) is { } translated)
        {
            throw translated;
        }
    }

    public static async Task ExecuteAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (Translate(ex) is { } translated)
        {
            throw translated;
        }
    }

    /// <summary>
    /// Returns a plugin exception for known Trello/Manatee errors, or null if the exception should be left as is.
    /// </summary>
    public static Exception? Translate(Exception ex)
    {
        if (ex is PluginApplicationException or PluginMisconfigurationException)
        {
            return null;
        }

        for (var current = ex; current != null; current = current.InnerException)
        {
            if (IsValidationException(current))
            {
                return new PluginMisconfigurationException(
                    $"Trello rejected the provided input: {current.Message} Please check the input values and try again");
            }

            if (current is TrelloInteractionException)
            {
                return TranslateInteraction(current);
            }
        }

        return null;
    }

    private static Exception TranslateInteraction(Exception ex)
    {
        var message = ex.Message ?? string.Empty;
        var details = ex.InnerException?.Message;
        var full = string.IsNullOrWhiteSpace(details) ? message : $"{message} {details}";

        if (Contains(full, "invalid key") || Contains(full, "invalid token"))
        {
            return new PluginMisconfigurationException(
                "Trello connection is invalid. Please reconnect Trello app.");
        }

        if (Contains(full, "invalid id") || Contains(full, "not found") || Contains(full, "unauthorized card permission"))
        {
            return new PluginMisconfigurationException(
                $"Trello could not find the requested item or you do not have access to it ({full.Trim()}). Please check the IDs in your input and try again");
        }

        return new PluginApplicationException(full.Trim(), ex);
    }

    private static bool IsValidationException(Exception ex)
    {
        var type = ex.GetType();
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValidationException<>);
    }

    private static bool Contains(string source, string value)
        => source.Contains(value, StringComparison.OrdinalIgnoreCase);
}
