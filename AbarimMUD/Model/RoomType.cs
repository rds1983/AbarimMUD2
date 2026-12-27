namespace AbarimMUD.Model;

/// <summary>Room terrain types, each mapped to a movement cost in <c>Data/moveCosts.json</c>.</summary>
public enum RoomType
{
	Indoor,
	Street,
	Grassland,
	Woodland,
	Highland,
	Water,
}
