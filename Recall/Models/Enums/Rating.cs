namespace Recall.Models.Enums;

/// <summary>How well a problem was recalled. Stored as a number (1 to 4) in the database.</summary>
public enum Rating
{
    Forgot = 1,
    Struggled = 2,
    Solid = 3,
    Easy = 4
}
