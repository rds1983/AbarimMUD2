using System.Globalization;

namespace AbarimMUD.Utility;

/// <summary>
/// Builds a simple fixed-width text table: headers, an optional underline and rows whose
/// columns are padded to the widest value in each column.
/// </summary>
public sealed class AsciiTable
{
	private readonly List<string> _headers;
	private readonly List<string[]> _rows = new();
	private readonly HashSet<int> _rightAlignedColumns = new();

	public AsciiTable(params string[] headers)
	{
		ArgumentNullException.ThrowIfNull(headers);
		if (headers.Length == 0)
			throw new ArgumentException("A table needs at least one column.", nameof(headers));

		_headers = new List<string>(headers.Length);
		foreach (var header in headers)
			_headers.Add(header ?? throw new ArgumentException("Table headers must not be null.", nameof(headers)));
	}

	public int ColumnCount => _headers.Count;

	public int Padding { get; set; } = 2;

	public char UnderlineCharacter { get; set; } = '-';

	public AsciiTable AlignRight(params int[] columns)
	{
		ArgumentNullException.ThrowIfNull(columns);

		foreach (var column in columns)
		{
			if (column < 0 || column >= _headers.Count)
				throw new ArgumentOutOfRangeException(nameof(columns), $"Column {column} is out of range.");

			_rightAlignedColumns.Add(column);
		}

		return this;
	}

	public AsciiTable AddRow(params object?[] cells)
	{
		ArgumentNullException.ThrowIfNull(cells);
		if (cells.Length != _headers.Count)
			throw new ArgumentException(
				$"Expected {_headers.Count} cells but received {cells.Length}.",
				nameof(cells));

		var row = new string[cells.Length];
		for (var i = 0; i < cells.Length; i++)
			row[i] = Convert.ToString(cells[i], CultureInfo.InvariantCulture) ?? string.Empty;

		_rows.Add(row);
		return this;
	}

	public IReadOnlyList<string> ToLines()
	{
		var widths = new int[_headers.Count];
		for (var i = 0; i < _headers.Count; i++)
			widths[i] = _headers[i].Length;

		foreach (var row in _rows)
		{
			for (var i = 0; i < widths.Length; i++)
				widths[i] = Math.Max(widths[i], row[i].Length);
		}

		var padding = new string(' ', Math.Max(0, Padding));
		var lines = new List<string>(_rows.Count + 2);

		lines.Add(string.Join(
			padding,
			_headers.Select((header, index) => FormatCell(header, widths[index], index))));

		if (UnderlineCharacter != '\0')
		{
			lines.Add(string.Join(
				padding,
				widths.Select(width => new string(UnderlineCharacter, width))));
		}

		foreach (var row in _rows)
		{
			lines.Add(string.Join(
				padding,
				row.Select((cell, index) => FormatCell(cell, widths[index], index))));
		}

		return lines;
	}

	public override string ToString() => string.Join(Environment.NewLine, ToLines());

	private string FormatCell(string value, int width, int column)
	{
		if (value.Length > width)
			value = value[..width];

		return _rightAlignedColumns.Contains(column)
			? value.PadLeft(width)
			: value.PadRight(width);
	}
}
