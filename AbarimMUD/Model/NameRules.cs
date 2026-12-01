namespace AbarimMUD.Model;

public static class NameRules
{
    public const int MinLength = 2;
    public const int MaxLength = 20;

    public static bool IsValid(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        var trimmed = name.Trim();
        return trimmed.Length is >= MinLength and <= MaxLength
            && trimmed.All(char.IsAsciiLetterOrDigit);
    }
}
