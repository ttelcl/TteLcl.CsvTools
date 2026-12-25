using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Reading;

/// <summary>
/// Combines information about a single column: which <see cref="XsvReader"/> it belongs to,
/// which type converter to use, and how to find the column based on thos information. This
/// class is abstract. Use one of the two subclasses depending on whether the column is
/// identified by name (<see cref="NamedReadCell{T}"/>) or index (<see cref="IndexedReadCell{T}"/>).
/// </summary>
public abstract class ReadCell<T>
{
  /// <summary>
  /// Create a new <see cref="ReadCell{T}"/> that does not support a default value
  /// (accessing it when unbound throws an exception)
  /// </summary>
  /// <param name="reader"></param>
  /// <param name="adapter"></param>
  /// <param name="keyName"></param>
  protected ReadCell(
    XsvReader reader,
    ColumnTypeAdapter<T> adapter,
    string keyName)
  {
    Reader = reader;
    Adapter = adapter;
    HasDefault = false;
    Default = default(T)!;
    Index = -1;
    KeyName = keyName;
  }
  /// <summary>
  /// Create a new <see cref="ReadCell{T}"/> that does not support a default value
  /// (accessing it when unbound throws an exception)
  /// </summary>
  /// <param name="reader"></param>
  /// <param name="adapter"></param>
  /// <param name="keyName"></param>
  /// <param name="def">The default value to return if this cell could not be bound</param>
  protected ReadCell(
    XsvReader reader,
    ColumnTypeAdapter<T> adapter,
    string keyName,
    T def)
  {
    Reader = reader;
    Adapter = adapter;
    HasDefault = true;
    Default = def;
    Index = -1;
    KeyName = keyName;
  }

  /// <summary>
  /// The <see cref="XsvReader"/> where this view will look for its data.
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
  /// Bind the cell to its column (setting <see cref="Index"/> to a valid value). 
  /// </summary>
  public abstract void Bind();

  /// <summary>
  /// The name for this cell for use in error messages
  /// </summary>
  public string KeyName { get; }

  /// <summary>
  /// Get the value of the column that was bound to this cell with <see cref="Bind()"/>
  /// (or the <see cref="Default"/> if enabled via <see cref="HasDefault"/> and the cell is not validly bound)
  /// </summary>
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
        throw new KeyNotFoundException(
          $"Column '{KeyName}' (index {Index}) is not present in the data row and no default is configured");
      }
    }
    var span = fields[Index];
    return Adapter(span);
  }
}

/// <summary>
/// A specialization of <see cref="ReadCell{T}"/> that accesses a column by name. 
/// </summary>
/// <typeparam name="T"></typeparam>
public sealed class NamedReadCell<T>: ReadCell<T>
{
  /// <summary>
  /// Create a new <see cref="ReadCell{T}"/> that does not support a default value
  /// (accessing it when unbound throws an exception)
  /// </summary>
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


  /// <inheritdoc/>
  public override void Bind()
  {
    int index = -1;
    var headers = Reader.Header;
    for(var i = 0; i < headers.Count; i++)
    {
      if(ColumnName == headers[i])
      {
        index = i;
        break;
      }
    }
    if(index < 0)
    {
      if(!HasDefault)
      {
        throw new KeyNotFoundException(
          $"Column '{ColumnName}' is missing and not configured as optional");
      }
      Index = -1;
    }
    else
    {
      Index = index;
    }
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

  /// <inheritdoc/>
  public override void Bind()
  {
    var valid = Index >= 0 && Index < Reader.Header.Count;
    if(!valid && !HasDefault)
    {
      throw new KeyNotFoundException(
        $"Column index '{Index}' is out of range and not configured as optional");
    }
    // there is no rebinding in this case
  }
}

