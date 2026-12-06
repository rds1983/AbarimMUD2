using System.Collections;

namespace AbarimMUD.Model;

/// <summary>
/// The list of skills a player has trained. Adding, removing or changing a skill's level
/// raises <see cref="Changed"/> so the owner can invalidate cached stats.
/// </summary>
public sealed class SkillCollection : IList<PlayerSkill>
{
	private readonly List<PlayerSkill> _items = new();
	private Action _onChanged;

	/// <summary>
	/// Creates an empty skill collection. Used by the JSON serializer; call
	/// <see cref="SkillCollection"/> with a callback (via <see cref="OnChanged"/>) to have
	/// mutations invalidate stats.
	/// </summary>
	public SkillCollection()
	{
		_onChanged = () => { };
	}

	internal SkillCollection(Action onChanged)
	{
		_onChanged = onChanged ?? throw new ArgumentNullException(nameof(onChanged));
	}

	/// <summary>Sets the callback raised whenever the collection changes.</summary>
	internal void OnChanged(Action onChanged) =>
		_onChanged = onChanged ?? throw new ArgumentNullException(nameof(onChanged));

	public PlayerSkill this[int index]
	{
		get => _items[index];
		set
		{
			Detach(_items[index]);
			_items[index] = value;
			Attach(value);
			_onChanged();
		}
	}

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	public void Add(PlayerSkill item)
	{
		Attach(item);
		_items.Add(item);
		_onChanged();
	}

	public void Clear()
	{
		foreach (var item in _items)
			Detach(item);

		_items.Clear();
		_onChanged();
	}

	public bool Contains(PlayerSkill item) => _items.Contains(item);

	public void CopyTo(PlayerSkill[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<PlayerSkill> GetEnumerator() => _items.GetEnumerator();

	public int IndexOf(PlayerSkill item) => _items.IndexOf(item);

	public void Insert(int index, PlayerSkill item)
	{
		Attach(item);
		_items.Insert(index, item);
		_onChanged();
	}

	public bool Remove(PlayerSkill item)
	{
		if (!_items.Remove(item))
			return false;

		Detach(item);
		_onChanged();
		return true;
	}

	public void RemoveAt(int index)
	{
		var item = _items[index];
		_items.RemoveAt(index);
		Detach(item);
		_onChanged();
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	private void Attach(PlayerSkill item)
	{
		ArgumentNullException.ThrowIfNull(item);
		item.Changed = _onChanged;
	}

	private static void Detach(PlayerSkill item) => item.Changed = null;
}
