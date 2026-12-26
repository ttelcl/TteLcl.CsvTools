using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Writing;

/// <summary>
/// An ordered and indexed collection of <see cref="NamedWriteCell"/>s,
/// defining the columns to be written by a <see cref="XsvWriter"/>
/// </summary>
public class NamedWriteCellSet
{
  private readonly List<NamedWriteCell> _cells;
  private readonly Dictionary<string, NamedWriteCell> _cellMap;

  /// <summary>
  /// Create a new <see cref="NamedWriteCellSet"/>
  /// </summary>
  public NamedWriteCellSet(XsvWriter target)
  {
    _cells = new List<NamedWriteCell>();
    _cellMap = new Dictionary<string, NamedWriteCell>();
    Target = target;
  }

  /// <summary>
  /// The <see cref="XsvWriter"/> this collection belongs to
  /// </summary>
  public XsvWriter Target { get; }

  /// <summary>
  /// The mapping of columns to (untyped) <see cref="NamedWriteCell"/>s.
  /// </summary>
  public IReadOnlyDictionary<string, NamedWriteCell> Cells => _cellMap;

  /// <summary>
  /// Create a new <see cref="NamedWriteCell{T}"/> and add it to this collection
  /// </summary>
  /// <typeparam name="T"></typeparam>
  /// <param name="columnName"></param>
  /// <param name="formatter"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
  public NamedWriteCell<T> Add<T>(string columnName, ColumnFormatter<T> formatter)
  {
    if(_cellMap.ContainsKey(columnName))
    {
      throw new InvalidOperationException(
        $"Duplicate output column name '{columnName}'");
    }
    var cell = new NamedWriteCell<T>(Target, columnName, formatter);
    _cellMap.Add(columnName, cell);
    _cells.Add(cell);
    return cell;
  }

  /// <summary>
  /// Send the column names to <see cref="Target"/> and then write the buffered header row to
  /// <paramref name="sink"/> and clear the buffer.
  /// </summary>
  /// <param name="sink"></param>
  public void SendHeaderRow(TextWriter sink)
  {
    foreach(var cell in _cells)
    {
      Target.AppendField(cell.ColumnName);
    }
    Target.EmitRow(sink);
  }

  /// <summary>
  /// Send all cached values to <see cref="Target"/> and then write the buffered content to
  /// <paramref name="sink"/> and clear the buffer.
  /// If any cells were not written since the last <see cref="SendValuesRow"/> (or construction)
  /// an exception is raised.
  /// </summary>
  public void SendValuesRow(TextWriter sink)
  {
    foreach(var cell in _cells)
    {
      cell.Send();
    }
    Target.EmitRow(sink);
  }
}
