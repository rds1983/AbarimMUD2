namespace AbarimMUD.Model;

public static class SexParser
{
	public static bool TryParse(string? input, out Sex sex)
	{
		sex = default;

		if (string.IsNullOrWhiteSpace(input))
			return false;

		switch (input.Trim().ToLowerInvariant())
		{
			case "m" or "male":
				sex = Sex.Male;
				return true;
			case "f" or "female":
				sex = Sex.Female;
				return true;
			default:
				return false;
		}
	}
}
