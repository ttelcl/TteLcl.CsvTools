using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Reading;

/// <summary>
/// An abstract accessor for a single cell (a single column for the 'current' row in 
/// a <see cref="XsvReader"/>). The subclass <see cref="NamedReadCell{T}"/> is the concrete
/// implementation that provides typed access to the cell's value.
/// </summary>
public abstract class NamedReadCell
{
  /// <summary>
  /// Create a new <see cref="NamedReadCell"/>
  /// </summary>
  /// <param name="source"></param>
  /// <param name="columnName"></param>
  /// <param name="hasDefault"></param>
  protected NamedReadCell(
    XsvReader source,
    string columnName,
    bool hasDefault)
  {
    Source = source;
    HasDefault = hasDefault;
    Index = -1;
    ColumnName = columnName;
  }

  /// <summary>
  /// The <see cref="XsvReader"/> where this cell will look for its data.
  /// </summary>
  public XsvReader Source { get; }

  /// <summary>
  /// The name of the column
  /// </summary>
  public string ColumnName { get; }

  /// <summary>
  /// Get the index of the column. Returns -1 if not bound. Initially -1, and set via
  /// <see cref="TryBind"/>.
  /// </summary>
  public int Index { get; private set; }

  /// <summary>
  /// <see langword="true"/> if this cell supports returning a default value when unbound.
  /// If <see langword="false"/>, accessing this cell when unbound throws an exception instead
  /// </summary>
  public bool HasDefault { get; }

  /// <summary>
  /// Try to bind this <see cref="NamedReadCell"/> to its column, setting its
  /// <see cref="NamedReadCell.Index"/>. Returns <see langword="true"/> on success,
  /// <see langword="false"/> if the column was not found.
  /// </summary>
  /// <remarks>
  /// Returns <see langword="false"/> even if <see cref="HasDefault"/>
  /// is false (and thus a missing column is a fatal error). This gives the caller the
  /// opportunity to fail in a way that befits its UI.
  /// </remarks>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException">
  /// Thrown if no headers were loaded at all yet in <see cref="XsvReader.Header"/> (signifying a logic
  /// error, not a user error)
  /// </exception>
  public bool TryBind()
  {
    int index = -1;
    var header = Source.Header;
    if(header.Count == 0)
    {
      throw new InvalidOperationException(
        $"Cannot bind NamedReadCell '{ColumnName}': No header row loaded / set yet");
    }
    for(var i = 0; i < header.Count; i++)
    {
      if(ColumnName == header[i])
      {
        index = i;
        break;
      }
    }
    if(index < 0)
    {
      Index = -1;
      return false;
    }
    else
    {
      Index = index;
      return true;
    }
  }
}

/// <summary>
/// Concretizes <see cref="NamedReadCell"/>, binding it to a type <typeparamref name="T"/> to
/// return, with the help of a type adapter.
/// </summary>
/// <remarks>
/// Consider using a <see cref="NamedReadCellSet"/> to manage and create instances of this class
/// via the <see cref="NamedReadCellSet.Add{T}(string, ColumnTypeAdapter{T})"/> (no default value)
/// or <see cref="NamedReadCellSet.Add{T}(string, ColumnTypeAdapter{T}, T)"/> (with a default value).
/// methods.
/// </remarks>
/// <typeparam name="T"></typeparam>
public sealed class NamedReadCell<T>: NamedReadCell
{
  /// <summary>
  /// Create a new <see cref="NamedReadCell{T}"/> that does not support a default value
  /// (accessing it when unbound throws an exception)
  /// </summary>
  /// <remarks>
  /// Consider using a <see cref="NamedReadCellSet"/> to manage and create instances of this class
  /// via the <see cref="NamedReadCellSet.Add{T}(string, ColumnTypeAdapter{T})"/>
  /// method instead of using this constructor directly.
  /// </remarks>
  /// <param name="source"></param>
  /// <param name="adapter"></param>
  /// <param name="columnName"></param>
  public NamedReadCell(
    XsvReader source,
    string columnName,
    ColumnTypeAdapter<T> adapter)
    : base(source, columnName, false)
  {
    Adapter = adapter;
    Default = default!;
  }

  /// <summary>
  /// Create a new <see cref="NamedReadCell{T}"/> that uses the default given in <paramref name="defaultValue"/>
  /// as default value (accessing it when unbound returns <see cref="Default"/>).
  /// </summary>
  /// <remarks>
  /// Consider using a <see cref="NamedReadCellSet"/> to manage and create instances of this class
  /// via the <see cref="NamedReadCellSet.Add{T}(string, ColumnTypeAdapter{T}, T)"/>
  /// method instead of using this constructor directly.
  /// </remarks>
  /// <param name="source"></param>
  /// <param name="adapter"></param>
  /// <param name="columnName"></param>
  /// <param name="defaultValue">The default value to return if this cell could not be bound</param>
  public NamedReadCell(
    XsvReader source,
    string columnName,
    ColumnTypeAdapter<T> adapter,
    T defaultValue)
    : base(source, columnName, true)
  {
    Adapter = adapter;
    Default = defaultValue;
  }

  /// <summary>
  /// The type adapter
  /// </summary>
  public ColumnTypeAdapter<T> Adapter { get; }

  /// <summary>
  /// The default value to return if the cell is not bound to a column and <see cref="NamedReadCell.HasDefault"/> is
  /// set to <see langword="true"/>.
  /// </summary>
  public T Default { get; }

  /// <summary>
  /// Get the value of the column identified by <see cref="Index"/>.
  /// (or the <see cref="Default"/> if enabled via <see cref="NamedReadCell.HasDefault"/> and the cell is not validly bound)
  /// </summary>
  /// <remarks>
  /// Depending on the implementing subclass, <see cref="Index"/> may need to be configured first.
  /// For <see cref="NamedReadCell{T}"/> that is set by <see cref="NamedReadCell.TryBind"/>.
  /// it is set by the constructor.
  /// </remarks>
  /// <returns></returns>
  /// <exception cref="KeyNotFoundException"></exception>
  public T GetValue()
  {
    var fields = Source.Buffer;
    if(Index < 0 || Index >= fields.Count)
    {
      if(HasDefault)
      {
        return Default;
      }
      else
      {
        throw new KeyNotFoundException(
          $"Column '{ColumnName}' ({Index}) is not present in the data row and no default is configured");
      }
    }
    var span = fields[Index];
    return Adapter(span);
  }

  /// <summary>
  /// Property wrapper around <see cref="GetValue"/>.
  /// </summary>
  public T Value => GetValue();
}

