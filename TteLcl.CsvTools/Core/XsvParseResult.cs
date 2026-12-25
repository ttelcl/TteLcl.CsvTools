using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Core;

/// <summary>
/// Result codes from <see cref="XsvParserState.ParseChar(char)"/>
/// </summary>
public enum XsvParseResult
{
  /// <summary>
  /// No actionable result yet, continue parsing more characters (or the 
  /// '\0' character to indicate there are no more characters to parse)
  /// </summary>
  Continue,

  /// <summary>
  /// A new row is available for immediate use. Parsing more characters will
  /// clear the row data.
  /// </summary>
  Row,

  /// <summary>
  /// Parsing is complete, all parsed rows were reported before.
  /// </summary>
  Eof,
}
