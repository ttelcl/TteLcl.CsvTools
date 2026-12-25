using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Core;

/// <summary>
/// Represents a buffer that receives the events / data from the XSV parser
/// </summary>
public interface IXsvReadBuffer
{
  /// <summary>
  /// Append the character to the field currently being built.
  /// If <see cref="RowComplete"/> is set, <see cref="Reset"/> will be called first.
  /// </summary>
  /// <param name="c"></param>
  void Put(char c);

  /// <summary>
  /// Mark the field currently being built as complete.
  /// If <see cref="RowComplete"/> is set, <see cref="Reset"/> will be called first.
  /// </summary>
  void MarkField();

  /// <summary>
  /// Mark the row currently being built as complete by setting <see cref="RowComplete"/>.
  /// The next <see cref="Put(char)"/> or <see cref="MarkField"/> will automatically
  /// call <see cref="Reset"/> first.
  /// </summary>
  void MarkRow();

  /// <summary>
  /// Clear the buffer to the initial state
  /// </summary>
  void Reset();

  /// <summary>
  /// Indicates that the current row is complete
  /// </summary>
  bool RowComplete { get; }
}
