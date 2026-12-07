namespace AbarimMUD.Model;

public static class NameRules
{
	public const int MinLength = 2;
	public const int MaxLength = 20;

	public static string Normalize(string? name) => name?.Trim() ?? string.Empty;

	public static bool IsValid(string? name)
	{
		if (string.IsNullOrWhiteSpace(name))
			return false;

		var trimmed = name.Trim();
		return trimmed.Length is >= MinLength and <= MaxLength
			&& trimmed.All(char.IsAsciiLetterOrDigit);
	}

	/// <summary>
	/// Account names use <see cref="IsValid"/> and must also start with a letter, so purely
	/// numeric logins like <c>1</c> or <c>123</c> are refused.
	/// </summary>
	public static bool IsValidAccountName(string? name) =>
		IsValid(name) && char.IsAsciiLetter(name!.Trim()[0]);
}
