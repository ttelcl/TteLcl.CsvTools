using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Writing;

/// <summary>
/// A single cell, that converts a typed value to a named field in a <see cref="XsvWriter"/>.
/// The strongly typed variant is a subclass; this class here is the untyped base
/// </summary>
public abstract class NamedWriteCell
{
  /// <summary>
  /// Create a new <see cref="NamedWriteCell"/>
  /// </summary>
  protected NamedWriteCell(
    XsvWriter target,
    string columnName)
  {
    Target=target;
    ColumnName=columnName;
  }

  /// <summary>
  /// The target where to send the cell value
  /// </summary>
  public XsvWriter Target { get; }

  /// <summary>
  /// The name to use for the column
  /// </summary>
  public string ColumnName { get; }

  /// <summary>
  /// Format and send the buffered value to <see cref="Target"/>.
  /// </summary>
  internal abstract void Send();

  /// <summary>
  /// True if a valid value has been set after calling <see cref="Send"/>.
  /// </summary>
  public abstract bool Valid { get; }
}

/// <summary>
/// A strongly typed subclass of <see cref="NamedWriteCell"/> that caches a
/// value for passing on to its associated <see cref="XsvWriter"/>
/// </summary>
/// <typeparam name="T">The type of the value to cache and convert to characters</typeparam>
public sealed class NamedWriteCell<T>: NamedWriteCell
{
  private bool _valid;

  /// <summary>
  /// Create a new <see cref="NamedWriteCell{T}"/> (called via 
  /// <see cref="NamedWriteCellSet.Add{T}(string, ColumnFormatter{T})"/>)
  /// </summary>
  internal NamedWriteCell(
    XsvWriter target,
    string columnName,
    ColumnFormatter<T> formatter)
    : base(target, columnName)
  {
    Formatter = formatter;
    Value = default!;
    _valid = false;
  }

  /// <summary>
  /// The column formatter to use
  /// </summary>
  public ColumnFormatter<T> Formatter { get; }

  /// <summary>
  /// The buffered value to be sent to <see cref="NamedWriteCell.Target"/>
  /// (set via <see cref="Set(T)"/>)
  /// </summary>
  public T Value { get; private set; }

  /// <summary>
  /// True if a valid value has been set after calling <see cref="NamedWriteCell.Send"/>.
  /// </summary>
  public override bool Valid => _valid;

  /// <summary>
  /// Set <see cref="Value"/> to <paramref name="value"/>, buffering it in this cell until it is ready
  /// to forward it to <see cref="NamedWriteCell.Target"/>. Also marks this cell as <see cref="Valid"/>.
  /// </summary>
  /// <param name="value"></param>
  public void Set(T value)
  {
    Value = value;
    _valid = true;
  }

  /// <summary>
  /// Format <see cref="Value"/> and append it as a field in <see cref="NamedWriteCell.Target"/>.
  /// Requires <see cref="NamedWriteCell.Valid"/> to be set, and clears it.
  /// </summary>
  /// <exception cref="InvalidOperationException"></exception>
  internal override void Send()
  {
    if(!Valid)
    {
      throw new InvalidOperationException(
        $"No value was set for column '{ColumnName}'");
    }
    Formatter(Value, Target);
    _valid = false;
  }
}
