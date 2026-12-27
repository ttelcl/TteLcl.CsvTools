using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TteLcl.CsvTools.Core;

namespace TteLcl.CsvTools.Writing;

/// <summary>
/// Low level CSV-style writing 
/// </summary>
public class XsvWriter: IFieldWriter
{
  private readonly CharacterBuffer _buffer;

  /// <summary>
  /// Create a new <see cref="XsvWriter"/> with the given separator and quoting characters
  /// </summary>
  /// <param name="separator">The character to use as separator. Default ','.</param>
  /// <param name="quote">The character to use for quoting. Fields are quoted if necessary,
  /// and left unquoted if not needed.</param>
  public XsvWriter(char separator = ',', char quote = '"')
  {
    Separator = separator;
    Quote = quote;
    _buffer = new CharacterBuffer();
  }

  /// <summary>
  /// The field separator to use. Commonly ',' for the usual 'international' CSV format.
  /// </summary>
  public char Separator { get; }

  /// <summary>
  /// The quoting character to use. Usually '"'.
  /// </summary>
  public char Quote { get; }

  /// <summary>
  /// The number of fields written in the current row so far
  /// </summary>
  public int FieldsInRow { get; private set; }

  /// <summary>
  /// Append the span as a single field.
  /// </summary>
  /// <param name="span">
  /// The span of characters to add. Or something that is automatically converted to a
  /// <see cref="ReadOnlySpan{T}"/>, such as <see langword="string"/>.
  /// </param>
  public void AppendField(ReadOnlySpan<char> span)
  {
    if(FieldsInRow > 0)
    {
      _buffer.Add(Separator);
    }
    FieldsInRow++;
    if(span.Length > 0) // else: nothing to add
    {
      var needsQuoting = Char.IsWhiteSpace(span[0]) || Char.IsWhiteSpace(span[^1]);
      for(var i = 0; i < span.Length && !needsQuoting; i++)
      {
        var ch = span[i];
        needsQuoting = needsQuoting || ch == Separator || ch == Quote || ch == '\n' || ch == '\r';
      }
      if(needsQuoting)
      {
        _buffer.Add(Quote);
        foreach(var ch in span)
        {
          _buffer.Add(ch);
          if(ch == Quote)
          {
            // Double the quote to escape it
            _buffer.Add(Quote);
          }
        }
        _buffer.Add(Quote);
      }
      else
      {
        // shortcut. Just append the characters
        _buffer.Add(span);
      }
    }
  }

  /// <summary>
  /// Write the buffered content as a line to <paramref name="sink"/> and clear the buffer.
  /// </summary>
  /// <param name="sink"></param>
  public void EmitRow(TextWriter sink)
  {
    sink.WriteLine(_buffer.Content);
    _buffer.Clear();
    FieldsInRow = 0;
  }
}
