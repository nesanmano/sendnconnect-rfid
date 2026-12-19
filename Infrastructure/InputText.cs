using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace CardManagement.Api.Infrastructure;

/// <summary>Cleans optional text from forms, which send "" for a field left blank.</summary>
public static class InputText
{
    public static string? NullIfBlank(this string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Blank becomes null; anything else must be valid JSON, because the column only accepts JSON.</summary>
    public static string? JsonOrNull(this string? value, string fieldName)
    {
        var json = value.NullIfBlank();
        if (json is null) return null;

        try
        {
            using var _ = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            throw new ArgumentException($"{fieldName} must be valid JSON, for example {{\"company\":\"Acme\"}}.");
        }
        return json;
    }
}

/// <summary>Like [EmailAddress], but accepts blank so an optional email can be left out or cleared.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class OptionalEmailAddressAttribute : ValidationAttribute
{
    private static readonly EmailAddressAttribute Email = new();

    public OptionalEmailAddressAttribute() : base("The {0} field is not a valid e-mail address.") { }

    public override bool IsValid(object? value) => value is string s && string.IsNullOrWhiteSpace(s) || Email.IsValid(value);
}
