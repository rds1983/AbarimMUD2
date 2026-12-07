namespace AbarimMUD.Model;

public readonly record struct IdRange(int From, int To)
{
	public bool Contains(int roomId) => roomId >= From && roomId <= To;
}
