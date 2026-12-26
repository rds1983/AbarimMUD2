namespace AbarimMUD.Model;

/// <summary>The new level and attribute gains from one level up.</summary>
public readonly record struct LevelUpGain(int Level, int Hitpoints, int Mana, int Moves);
