using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TteLcl.CsvTools.Core;

namespace TteLcl.CsvTools.Reading;

/// <summary>
/// Combines CSV parsing logic and buffering the results
/// </summary>
public class XsvReader
{
  private readonly XsvParserState _state;

  /// <summary>
  /// Create a new <see cref="XsvReader"/> including a new buffer and parser
  /// </summary>
  /// <param name="separator">
  /// The character to use as separator (default ',').
  /// The combination of  <paramref name="separator"/> and <paramref name="quote"/> must pass
  /// <see cref="XsvParserState.IsValidSeparatorAndQuotePair(char, char)"/>.
  /// </param>
  /// <param name="quote">
  /// The character to use as quoting character (default '"').
  /// The combination of  <paramref name="separator"/> and <paramref name="quote"/> must pass
  /// <see cref="XsvParserState.IsValidSeparatorAndQuotePair(char, char)"/>.
  /// </param>
  public XsvReader(char separator = ',', char quote = '"')
  {
    Buffer = new FieldBuffer();
    _state = new XsvParserState(Buffer, separator, quote);
    Header = [];
  }

  /// <summary>
  /// The buffer that will receive results. Several methods will return this also directly.
  /// </summary>
  public FieldBuffer Buffer { get; }

  /// <summary>
  /// The header fields, as loaded with <see cref="ReadHeaderRow(TextReader)"/> or
  /// set directly with <see cref="SetHeader(IEnumerable{string})"/>. Initially this
  /// is an empty list.
  /// </summary>
  public IReadOnlyList<string> Header { get; private set; }

  /// <summary>
  /// Create a new <see cref="NamedColumnSet"/> targeting this reader
  /// </summary>
  /// <returns></returns>
  public NamedColumnSet CreateColumnSet()
  {
    return new NamedColumnSet(this);
  }

  /// <summary>
  /// Sets (or replaces) <see cref="Header"/>.
  /// </summary>
  /// <param name="headerFields"></param>
  public void SetHeader(IEnumerable<string> headerFields)
  {
    Header = headerFields.ToArray();
  }

  /// <summary>
  /// Read the next row from <paramref name="source"/> and set the fields in it as <see cref="Header"/>
  /// (potentially replacing an existing header).
  /// </summary>
  /// <param name="source">The <see cref="TextReader"/> to read data from.</param>
  /// <returns></returns>
  public bool ReadHeaderRow(TextReader source)
  {
    var row = ReadRow(source);
    if(row != null)
    {
      Header = row.Export();
      return true;
    }
    else
    {
      return false;
    }
  }

  /// <summary>
  /// Read the next CSV row from <paramref name="source"/> into <see cref="Buffer"/>.
  /// Returns <see cref="Buffer"/> on success, <see langword="null"/> at EOF.
  /// </summary>
  /// <remarks>
  /// It is the caller's responsibility to determine if the number of fields is as expected.
  /// Make sure to handle empty lines (<see cref="FieldBuffer.IsEmpty"/>) in a reasonable way.
  /// </remarks>
  /// <param name="source"></param>
  /// <returns></returns>
  public FieldBuffer? ReadRow(TextReader source)
  {
    while(true)
    {
      var chi = source.Read();
      var ch = chi == -1 ? '\0' : (char)chi;
      var status = _state.ParseChar(ch);
      if(status == XsvParseResult.Eof)
      {
        return null;
      }
      if(status == XsvParseResult.Row)
      {
        return Buffer;
      }
    }
  }

  /// <summary>
  /// Read the next data row.
  /// </summary>
  /// <param name="source"></param>
  /// <param name="skipEmptyLines">
  /// If <see langword="true"/>, empty lines are skipped and ignored.
  /// </param>
  /// <param name="expectedColumns">
  /// The expected number of columns per row. Or 0 to allow a variable amount for each row,
  /// Or -1 (default) to require the same number as the number of fields in <see cref="Header"/>.
  /// </param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
  public FieldBuffer? ReadDataRow(
    TextReader source,
    bool skipEmptyLines = true,
    int expectedColumns = -1)
  {
    if(expectedColumns == -1 && Header.Count == 0)
    {
      throw new InvalidOperationException(
        "Missing call to ReadHeaderRow() before ReadDataLines(*,*,-1)");
    }
    if(expectedColumns == -1)
    {
      expectedColumns = Header.Count;
    }
    while(true)
    {
      var buffer = ReadRow(source);
      if(buffer == null)
      {
        return null;
      }
      if(skipEmptyLines && buffer.IsEmpty)
      {
        continue;
      }
      if(expectedColumns > 0 && expectedColumns != buffer.Count)
      {
        throw new InvalidOperationException(
          $"Expecting {expectedColumns} columns, but got {buffer.Count}");
      }
      return buffer;
    }
  }

  /// <summary>
  /// Read all remaining data lines from <paramref name="source"/>. The normal usage assumes
  /// that you already called <see cref="ReadHeaderRow(TextReader)"/> before.
  /// </summary>
  /// <param name="source"></param>
  /// <param name="skipEmptyLines">
  /// If <see langword="true"/>, empty lines are skipped and ignored.
  /// </param>
  /// <param name="expectedColumns">
  /// The expected number of columns per row. Or 0 to allow a variable amount for each row,
  /// Or -1 (default) to require the same number as the number of fields in <see cref="Header"/>.
  /// </param>
  /// <returns></returns>
  public IEnumerable<FieldBuffer> ReadDataRows(
    TextReader source,
    bool skipEmptyLines = true,
    int expectedColumns = -1)
  {
    if(expectedColumns == -1 && Header.Count == 0)
    {
      throw new InvalidOperationException(
        "Missing call to ReadHeaderRow() before ReadDataLines(*,*,-1)");
    }
    if(expectedColumns == -1)
    {
      expectedColumns = Header.Count;
    }
    while(true)
    {
      var buffer = ReadRow(source);
      if(buffer == null)
      {
        break;
      }
      if(skipEmptyLines && buffer.IsEmpty)
      {
        continue;
      }
      if(expectedColumns > 0 && expectedColumns != buffer.Count)
      {
        throw new InvalidOperationException(
          $"Expecting {expectedColumns} columns, but got {buffer.Count}");
      }
      yield return buffer;
    }
  }

}
