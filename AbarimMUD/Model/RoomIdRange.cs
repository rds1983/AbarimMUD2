namespace AbarimMUD.Model;

public readonly record struct RoomIdRange(int From, int To)
{
    public bool Contains(int roomId) => roomId >= From && roomId <= To;
}
