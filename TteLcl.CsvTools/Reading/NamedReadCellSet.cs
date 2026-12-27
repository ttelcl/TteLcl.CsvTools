using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Reading;

/// <summary>
/// A collection of <see cref="NamedReadCell{T}"/>s for a <see cref="XsvReader"/>
/// </summary>
public class NamedReadCellSet
{
  private readonly Dictionary<Type, object> _typedSubsets;
  private readonly Dictionary<string, NamedReadCell> _cells;

  /// <summary>
  /// Create a new <see cref="NamedReadCellSet"/>.
  /// </summary>
  /// <param name="target">
  /// The target <see cref="XsvReader"/>. If <see langword="null"/> (default) a new one will
  /// be created using default settings (accessible through <see cref="Target"/>)
  /// </param>
  public NamedReadCellSet(
    XsvReader? target = null)
  {
    Target = target ?? new XsvReader();
    _typedSubsets = new Dictionary<Type, object>();
    _cells = new Dictionary<string, NamedReadCell>();
  }

  /// <summary>
  /// The <see cref="XsvReader"/> whose columns are targeted by the cells in this set.
  /// </summary>
  public XsvReader Target { get; }

  /// <summary>
  /// The mapping of column names to the untyped interface for each stored column.
  /// </summary>
  public IReadOnlyDictionary<string, NamedReadCell> Cells => _cells;

  /// <summary>
  /// Bind (or rebind) all cells. Returns the cells that could not be bound (including
  /// both cells that have a default and cells that have no default).
  /// </summary>
  /// <returns></returns>
  public IReadOnlyList<NamedReadCell> TryBindAll()
  {
    if(Target.Header.Count == 0)
    {
      throw new InvalidOperationException(
        "Cannot bind cells to columns: no header has been loaded or set.");
    }
    var unbound = new List<NamedReadCell>();
    foreach(var cell in _cells.Values)
    {
      if(!cell.TryBind())
      {
        unbound.Add(cell);
      }
    }
    return unbound;
  }

  /// <summary>
  /// Add a previously created cell.
  /// </summary>
  /// <typeparam name="T"></typeparam>
  /// <param name="cell"></param>
  /// <exception cref="InvalidOperationException"></exception>
  public void Add<T>(NamedReadCell<T> cell)
  {
    if(_cells.ContainsKey(cell.ColumnName))
    {
      throw new InvalidOperationException(
        $"Duplicate column name '{cell.ColumnName}'");
    }
    var typed = Subset<T>();
    typed.Add(cell);
    _cells[cell.ColumnName] = cell;
  }

  /// <summary>
  /// Create and add a new <see cref="NamedReadCell{T}"/> with no default value.
  /// </summary>
  /// <remarks>
  /// <para>
  /// The created cell is initially unbound. Use <see cref="TryBindAll"/> to bind all added
  /// cells after loading or setting the column headers into <see cref="Target"/>.
  /// </para>
  /// <para>
  /// The created cell has no default value, so accessing its value before binding will
  /// throw an exception.
  /// </para>
  /// </remarks>
  /// <typeparam name="T"></typeparam>
  /// <param name="columnName"></param>
  /// <param name="adapter"></param>
  /// <returns>
  /// The created cell
  /// </returns>
  public NamedReadCell<T> Add<T>(string columnName, ColumnTypeAdapter<T> adapter)
  {
    var cell = new NamedReadCell<T>(Target, columnName, adapter);
    Add(cell);
    return cell;
  }

  /// <summary>
  /// Create and add a new <see cref="NamedReadCell{T}"/> with a default value.
  /// </summary>
  /// <remarks>
  /// <para>
  /// The created cell is initially unbound. Use <see cref="TryBindAll"/> to bind all added
  /// cells after loading or setting the column headers into <see cref="Target"/>.
  /// </para>
  /// <para>
  /// The created cell has <paramref name="defaultValue"/> default value, which is returned
  /// as its value if the column is unbound.
  /// </para>
  /// </remarks>
  /// <typeparam name="T"></typeparam>
  /// <param name="columnName"></param>
  /// <param name="adapter"></param>
  /// <param name="defaultValue"></param>
  /// <returns>
  /// The created cell
  /// </returns>
  public NamedReadCell<T> Add<T>(string columnName, ColumnTypeAdapter<T> adapter, T defaultValue)
  {
    var cell = new NamedReadCell<T>(Target, columnName, adapter, defaultValue);
    Add(cell);
    return cell;
  }

  /// <summary>
  /// Get the typed subset of named columns for the given type <typeparamref name="T"/>,
  /// creating an empty one if it did not exist yet.
  /// </summary>
  /// <typeparam name="T"></typeparam>
  /// <returns></returns>
  public Typed<T> Subset<T>()
  {
    if(!_typedSubsets.TryGetValue(typeof(T), out var o))
    {
      var t = new Typed<T>(this);
      _typedSubsets[typeof(T)] = t;
      return t;
    }
    else
    {
      return (Typed<T>)o;
    }
  }

  /// <summary>
  /// The strongly typed subset containing only <see cref="NamedReadCell{T}"/> instances for type
  /// <typeparamref name="T"/>.
  /// </summary>
  /// <typeparam name="T"></typeparam>
  public class Typed<T>: IReadOnlyDictionary<string, NamedReadCell<T>>
  {
    private readonly Dictionary<string, NamedReadCell<T>> _cells;

    internal Typed(NamedReadCellSet owner)
    {
      Owner = owner;
      _cells = new Dictionary<string, NamedReadCell<T>>();
    }

    /// <summary>
    /// The <see cref="NamedReadCellSet"/> this subset is part of
    /// </summary>
    public NamedReadCellSet Owner { get; }

    internal void Add(NamedReadCell<T> cell)
    {
      // assume duplicate checking has been done already
      _cells[cell.ColumnName] = cell;
    }

    /// <inheritdoc/>
    public bool ContainsKey(string key)
    {
      return _cells.ContainsKey(key);
    }

    /// <inheritdoc/>
    public bool TryGetValue(string key, [MaybeNullWhen(false)] out NamedReadCell<T> value)
    {
      return _cells.TryGetValue(key, out value);
    }

    /// <inheritdoc/>
    public NamedReadCell<T> this[string key] => _cells[key];

    /// <summary>
    /// Return the collection of keys (column names)
    /// </summary>
    public IReadOnlyCollection<string> Keys => _cells.Keys;

    /// <summary>
    /// Return the collection of values
    /// </summary>
    public IReadOnlyCollection<NamedReadCell<T>> Values => _cells.Values;

    /// <inheritdoc/>
    public int Count => _cells.Count;

    /// <inheritdoc/>
    public IEnumerator<KeyValuePair<string, NamedReadCell<T>>> GetEnumerator()
    {
      return _cells.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
      return ((IEnumerable)_cells).GetEnumerator();
    }

    IEnumerable<string> IReadOnlyDictionary<string, NamedReadCell<T>>.Keys =>
      _cells.Keys;

    IEnumerable<NamedReadCell<T>> IReadOnlyDictionary<string, NamedReadCell<T>>.Values =>
      _cells.Values;
  }

}
