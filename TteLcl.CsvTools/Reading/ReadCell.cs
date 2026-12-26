using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Reading;

/// <summary>
/// A specialization of <see cref="ReadCell{T}"/> that accesses a column by name. 
/// </summary>
/// <remarks>
/// Consider using a <see cref="NamedColumnSet"/> to manage and create instances of this class
/// via the <see cref="NamedColumnSet.Add{T}(string, ColumnTypeAdapter{T})"/>
/// or <see cref="NamedColumnSet.Add{T}(string, ColumnTypeAdapter{T}, T)"/>
/// methods.
/// </remarks>
/// <typeparam name="T"></typeparam>
public sealed class NamedReadCell<T>: ReadCell<T>, INamedReadCell
{
  /// <summary>
  /// Create a new <see cref="ReadCell{T}"/> that does not support a default value
  /// (accessing it when unbound throws an exception)
  /// </summary>
  /// <remarks>
  /// Consider using a <see cref="NamedColumnSet"/> to manage and create instances of this class
  /// via the <see cref="NamedColumnSet.Add{T}(string, ColumnTypeAdapter{T})"/>
  /// method instead of using this constructor directly.
  /// </remarks>
  /// <param name="reader"></param>
  /// <param name="adapter"></param>
  /// <param name="columnName"></param>
  public NamedReadCell(
    XsvReader reader,
    ColumnTypeAdapter<T> adapter,
    string columnName)
    : base(reader, adapter, columnName)
  {
    ColumnName = columnName;
  }

  /// <summary>
  /// Create a new <see cref="ReadCell{T}"/> that does not support a default value
  /// (accessing it when unbound throws an exception)
  /// </summary>
  /// <remarks>
  /// Consider using a <see cref="NamedColumnSet"/> to manage and create instances of this class
  /// via the <see cref="NamedColumnSet.Add{T}(string, ColumnTypeAdapter{T}, T)"/>
  /// method instead of using this constructor directly.
  /// </remarks>
  /// <param name="reader"></param>
  /// <param name="adapter"></param>
  /// <param name="columnName"></param>
  /// <param name="def">The default value to return if this cell could not be bound</param>
  public NamedReadCell(
    XsvReader reader,
    ColumnTypeAdapter<T> adapter,
    string columnName,
    T def)
    : base(reader, adapter, columnName, def)
  {
    ColumnName = columnName;
  }

  /// <summary>
  /// The name of the column
  /// </summary>
  public string ColumnName { get; }

  /// <summary>
  /// Try to bind this <see cref="NamedReadCell{T}"/> to its column, setting its
  /// <see cref="ReadCell{T}.Index"/>. Returns <see langword="true"/> on success,
  /// <see langword="false"/> if the column was not found.
  /// </summary>
  /// <remarks>
  /// Returns <see langword="false"/> even if <see cref="ReadCell{T}.HasDefault"/>
  /// is false (and thus a missing columns is a fatal error). This gives the caller the
  /// opportunity to fail in a way that befits its UI.
  /// </remarks>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException">
  /// Thrown if no headers were loaded at all yet (signifying a design error, not a user error)
  /// </exception>
  public bool TryBind()
  {
    int index = -1;
    var header = Reader.Header;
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
/// Interface for <see cref="ReadCell{T}"/> with parts that do not depend on <c>T</c>.
/// </summary>
public interface IReadCell
{
  /// <summary>
  /// The <see cref="XsvReader"/> where this cell will look for its data.
  /// </summary>
  XsvReader Reader { get; }

  /// <summary>
  /// Get the index of the column.
  /// </summary>
  int Index { get; }

  /// <summary>
  /// <see langword="true"/> if this cell supports a default value (when there is no valid column bound to it)
  /// </summary>
  bool HasDefault { get; }
}

/// <summary>
/// Interface for <see cref="NamedReadCell{T}"/> with parts that do not depend on <c>T</c>.
/// </summary>
public interface INamedReadCell: IReadCell
{
  /// <summary>
  /// The name of the column
  /// </summary>
  string ColumnName { get; }

  /// <summary>
  /// Try to bind this cell to the column with the same name, returning false if there
  /// is no matching column. Throws an exception if the headers have not been set up at all.
  /// </summary>
  /// <returns></returns>
  bool TryBind();
}

/// <summary>
/// Combines information about a single column: which <see cref="XsvReader"/> it belongs to,
/// which type converter to use, and how to find the column based on thos information. This
/// class is abstract. Use one of the two subclasses depending on whether the column is
/// identified by name (<see cref="NamedReadCell{T}"/>) or index (<see cref="IndexedReadCell{T}"/>).
/// </summary>
public abstract class ReadCell<T>: IReadCell
{
  /// <summary>
  /// Create a new <see cref="ReadCell{T}"/> that does not support a default value
  /// (accessing it when unbound throws an exception)
  /// </summary>
  /// <param name="reader"></param>
  /// <param name="adapter"></param>
  /// <param name="label"></param>
  protected ReadCell(
    XsvReader reader,
    ColumnTypeAdapter<T> adapter,
    string label)
  {
    Reader = reader;
    Adapter = adapter;
    HasDefault = false;
    Default = default(T)!;
    Index = -1;
    Label = label;
  }

  /// <summary>
  /// Create a new <see cref="ReadCell{T}"/> that supports a default value
  /// (accessing it when unbound returns <paramref name="def"/> instead of throwing an exception)
  /// </summary>
  /// <param name="reader"></param>
  /// <param name="adapter"></param>
  /// <param name="label"></param>
  /// <param name="def">The default value to return if this cell could not be bound</param>
  protected ReadCell(
    XsvReader reader,
    ColumnTypeAdapter<T> adapter,
    string label,
    T def)
  {
    Reader = reader;
    Adapter = adapter;
    HasDefault = true;
    Default = def;
    Index = -1;
    Label = label;
  }

  /// <summary>
  /// The <see cref="XsvReader"/> where this cell will look for its data.
  /// </summary>
  public XsvReader Reader { get; }

  /// <summary>
  /// The type adapter
  /// </summary>
  public ColumnTypeAdapter<T> Adapter { get; }

  /// <summary>
  /// Get the index of the column. Returns -1 if not bound. Subclasses can bind this to a valid column.
  /// </summary>
  public int Index { get; protected set; }

  /// <summary>
  /// <see langword="true"/> if this cell supports default conversion (when there is no column bound to it)
  /// </summary>
  public bool HasDefault { get; }

  /// <summary>
  /// The default value to return if the cell is not bound to a column and <see cref="HasDefault"/> is
  /// set to <see langword="true"/>.
  /// </summary>
  public T Default { get; }

  /// <summary>
  /// The name for this cell for use in error messages
  /// </summary>
  public string Label { get; }

  /// <summary>
  /// Get the value of the column identified by <see cref="Index"/>.
  /// (or the <see cref="Default"/> if enabled via <see cref="HasDefault"/> and the cell is not validly bound)
  /// </summary>
  /// <remarks>
  /// Depending on the implementing subclass, <see cref="Index"/> may need to be configured first.
  /// For <see cref="NamedReadCell{T}"/> that is set by <see cref="NamedReadCell{T}.TryBind"/>.
  /// For <see cref="IndexedReadCell{T}"/> no extra action is needed;
  /// it is set by the constructor.
  /// </remarks>
  /// <returns></returns>
  /// <exception cref="KeyNotFoundException"></exception>
  public T GetValue()
  {
    var fields = Reader.Buffer;
    if(Index < 0 || Index >= fields.Count)
    {
      if(HasDefault)
      {
        return Default;
      }
      else
      {
        var labelPhrase = Index.ToString() == Label ? "" : $" ('{Label}')";
        throw new KeyNotFoundException(
          $"Column {Index}{labelPhrase} is not present in the data row and no default is configured");
      }
    }
    var span = fields[Index];
    return Adapter(span);
  }
}

/// <summary>
/// A specialization of <see cref="ReadCell{T}"/> that accesses a column by index. 
/// </summary>
/// <typeparam name="T"></typeparam>
public sealed class IndexedReadCell<T>: ReadCell<T>
{
  /// <summary>
  /// Create a new <see cref="IndexedReadCell{T}"/> without a default value
  /// </summary>
  /// <param name="reader"></param>
  /// <param name="adapter"></param>
  /// <param name="columnIndex"></param>
  public IndexedReadCell(
    XsvReader reader,
    ColumnTypeAdapter<T> adapter,
    int columnIndex)
    : base(reader, adapter, columnIndex.ToString())
  {
    Index = columnIndex;
  }

  /// <summary>
  /// Create a new <see cref="IndexedReadCell{T}"/> with a default value that
  /// is used if the number of actual columns is too small
  /// </summary>
  /// <param name="reader"></param>
  /// <param name="adapter"></param>
  /// <param name="columnIndex"></param>
  /// <param name="def"></param>
  public IndexedReadCell(
    XsvReader reader,
    ColumnTypeAdapter<T> adapter,
    int columnIndex,
    T def)
    : base(reader, adapter, columnIndex.ToString(), def)
  {
    Index = columnIndex;
  }
}

