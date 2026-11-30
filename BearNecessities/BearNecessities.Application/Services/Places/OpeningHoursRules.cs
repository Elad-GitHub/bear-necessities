using BearNecessities.Domain.Entities;

namespace BearNecessities.Application.Services.Places;

/// <summary>Checks opening hours typed into the place forms: empty is fine, anything else must be readable by the schedule.</summary>
public static class OpeningHoursRules
{
    public const string FieldName = "openingHours";

    public static string? FindError(string? openingHours)
    {
        var trimmed = openingHours?.Trim();
        if (string.IsNullOrEmpty(trimmed)) return null;
        if (trimmed.Length > Place.MaxOpeningHoursLength)
            return $"Opening hours must not exceed {Place.MaxOpeningHoursLength} characters.";
        return OpeningHoursSchedule.Parse(trimmed) is null
            ? "Use the OpenStreetMap format, e.g. \"Mo-Fr 09:00-18:00; Sa 10:00-14:00\"."
            : null;
    }
}
