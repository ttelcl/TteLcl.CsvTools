using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Core;

internal enum State
{
  /// <summary>
  /// Something bad happened. Not recoverable
  /// </summary>
  Error,

  /// <summary>
  /// Completed parsing and got an EOF
  /// </summary>
  Done,

  /// <summary>
  /// Initial state (start of row)
  /// </summary>
  Main,

  /// <summary>
  /// A field was completed and the next one is expected
  /// </summary>
  FieldPending,

  /// <summary>
  /// In the middle of a not-quoted field
  /// </summary>
  UnquotedMain,

  /// <summary>
  /// Got a CR, waiting for the LF to follow immediately (DOS/Windows line breaks, i.e. CRLF pair)
  /// </summary>
  WaitForLf,

  /// <summary>
  /// In the middle of a quoted field
  /// </summary>
  QuotedMain,

  /// <summary>
  /// Got a quote character in a quoted field. Could be an escaped (doubled) quote or
  /// the end of the field.
  /// </summary>
  QuotedEscape,
}

/// <summary>
/// The statemachine / logic for parsing CSV style data
/// </summary>
public class XsvParserState
{
  private State _state;
  private readonly char _separator;
  private readonly char _quote;
  private readonly IXsvReadBuffer _buffer;

  /// <summary>
  /// Create a new CSV-style parser state machine.
  /// </summary>
  /// <param name="buffer">
  /// The buffer to receive the parsing events via its <see cref="IXsvReadBuffer"/> interface.
  /// </param>
  /// <param name="separator">
  /// The character to use as separator (default ',').
  /// The combination of  <paramref name="separator"/> and <paramref name="quote"/> must pass
  /// <see cref="IsValidSeparatorAndQuotePair(char, char)"/>.
  /// </param>
  /// <param name="quote">
  /// The character to use as quoting character (default '"').
  /// The combination of  <paramref name="separator"/> and <paramref name="quote"/> must pass
  /// <see cref="IsValidSeparatorAndQuotePair(char, char)"/>.
  /// </param>
  /// <exception cref="InvalidOperationException"></exception>
  public XsvParserState(
    IXsvReadBuffer buffer,
    char separator = ',',
    char quote = '"')
  {
    _buffer = buffer;
    _state = State.Main;
    _separator = separator;
    _quote = quote;
    var error = IsValidSeparatorAndQuotePair(separator, quote);
    if(error != null)
    {
      throw new InvalidOperationException(error);
    }
  }

  /// <summary>
  /// Create a CSV parser (using a comma as separator)
  /// </summary>
  /// <param name="buffer">
  /// The buffer to receive the parsed data rows
  /// </param>
  /// <returns></returns>
  public static XsvParserState CsvParser(IXsvReadBuffer buffer)
  {
    return new XsvParserState(buffer, ',', '"');
  }

  /// <summary>
  /// Create a CSV parser using a semicolon as separator
  /// </summary>
  /// <param name="buffer">
  /// The buffer to receive the parsed data rows
  /// </param>
  /// <returns></returns>
  public static XsvParserState CsvSemicolonParser(IXsvReadBuffer buffer)
  {
    return new XsvParserState(buffer, ';', '"');
  }

  /// <summary>
  /// Create a TSV parser.
  /// </summary>
  /// <remarks>
  /// TSV normally doesn't support quoting; the returned implementation
  /// fakes that behaviour by defaulting to a low ASCII control character (\x01) as 'quote'
  /// character. That character is not encountered in normal text.
  /// </remarks>
  /// <param name="buffer">
  /// The buffer to receive the parsed data rows
  /// </param>
  /// <param name="quote"></param>
  /// <returns></returns>
  public static XsvParserState TsvParser(IXsvReadBuffer buffer, char quote = '\x01')
  {
    return new XsvParserState(buffer, '\t', quote);
  }

  /// <summary>
  /// Test if the given <paramref name="separator"/> and <paramref name="quote"/> characters
  /// are valid for their purpose, returning an error message if not, or <see langword="null"/> if allowed.
  /// </summary>
  /// <remarks>
  /// To succeed the following criteria must be met:
  /// <list type="bullet">
  /// <item>Both must be different</item>
  /// <item>The separator cannot be a line break character (CR or LF)</item>
  /// <item>The quoting character cannot be a whitespace character (including line breaks)</item>
  /// <item>Neither can be a unicode surrogate character</item>
  /// <item>Neither can be the NUL character</item>
  /// </list>
  /// </remarks>
  /// <param name="separator"></param>
  /// <param name="quote"></param>
  /// <returns>
  /// An error description on failure or <see langword="null"/> on success.
  /// </returns>
  public static string? IsValidSeparatorAndQuotePair(char separator, char quote)
  {
    if(separator == quote)
    {
      return "The separator and quoting character cannot be the same";
    }
    if(separator == '\n' || separator == '\r')
    {
      return "Line break characters are not valid as separator";
    }
    if(Char.IsSurrogate(separator))
    {
      return "Surrogate characters are not valid as separator";
    }
    if(Char.IsSurrogate(quote))
    {
      return "Surrogate characters are not valid as quoting character";
    }
    if(Char.IsWhiteSpace(quote))
    {
      return "Whitespace is not valid as quoting character";
    }
    if(separator == '\0' || quote == '\0')
    {
      return "The NUL character is not valid as separator nor as quoting character";
    }
    return null;
  }

  /// <summary>
  /// Reset this state machine to its initial state when it has reached its final state.
  /// This will also reset the buffer. 
  /// </summary>
  public void Reset()
  {
    if(_state == State.Done || _state == State.Main)
    {
      _state = State.Main;
      _buffer.Reset();
    }
    else
    {
      throw new InvalidOperationException(
        $"Cannot reset this state now (requiring state Done or Main, but current state is {_state})");
    }
  }

  /// <summary>
  /// Parse a character. The character '\0' is interpreted as EOF. At EOF keep calling
  /// this with '\0' until this returns <see langword="true"/>.
  /// </summary>
  /// <param name="ch">
  /// The character to parse or '\0' to indicate EOF. 
  /// </param>
  /// <returns>
  /// <see langword="true"/> to indicate the final completion (EOF) with nothing more to report,
  /// <see langword="false"/> to indicate more input is expected or a row completion is reported.
  /// </returns>
  public XsvParseResult ParseChar(char ch)
  {
    //Console.WriteLine("@{0}:{1}",_state,(ch<=' ')?String.Format("0x{0:2X}",(int)ch):ch.ToString());
    switch(_state)
    {
      default:
        throw new InvalidOperationException("Invalid state");
      case State.Error:
        throw new InvalidOperationException("Attempt to recover after previous error");
      case State.Done:
        // Allow passing more EOFs after EOF (without any effect)
        if(ch == '\0')
        {
          return XsvParseResult.Eof;
        }
        _state = State.Error;
        throw new InvalidOperationException("Attempt to parse more data after EOF");
      case State.Main: // start or after a field completion
        {
          switch(ch)
          {
            case '\0':
              _state = State.Done;
              if(_buffer.RowComplete)
              {
                // normal clean EOF; the row was already reported before
                return XsvParseResult.Eof;
              }
              // assume the final row was not delivered yet, fake the missing line break
              _buffer.MarkField();
              _buffer.MarkRow();
              return XsvParseResult.Row;
            case '\r':
              _state = State.WaitForLf;
              return XsvParseResult.Continue;
            case '\n':
              _buffer.MarkField();
              _buffer.MarkRow();
              _state = State.Main;
              return XsvParseResult.Row;
            default:
              if(ch == _quote)
              {
                _state = State.QuotedMain;
                return XsvParseResult.Continue;
              }
              else if(ch == _separator)
              {
                // push an empty field and tag as another field expected
                _buffer.MarkField();
                _state = State.FieldPending;
                return XsvParseResult.Continue;
              }
              else
              {
                _state = State.UnquotedMain;
                _buffer.Put(ch);
                return XsvParseResult.Continue;
              }
          }
        }
      case State.FieldPending: // after a comma indicating next field
        {
          switch(ch)
          {
            case '\0': // A sudden EOF
              _state = State.Done;
              _buffer.MarkField();
              _buffer.MarkRow();
              return XsvParseResult.Row;
            case '\r':
              // ignore, expect a '\n' to follow and let that handle the field and row completion
              _state = State.WaitForLf;
              return XsvParseResult.Continue;
            case '\n':
              // Unix style line break, no preceding CR. Handle right away.
              _buffer.MarkField();
              _buffer.MarkRow();
              _state = State.Main;
              return XsvParseResult.Row;
            default:
              if(ch == _quote)
              {
                _state = State.QuotedMain;
                return XsvParseResult.Continue;
              }
              else if(ch == _separator)
              {
                // push an empty field and tag as another field expected
                _buffer.MarkField();
                _state = State.FieldPending;
                return XsvParseResult.Continue;
              }
              else
              {
                _state = State.UnquotedMain;
                _buffer.Put(ch);
                return XsvParseResult.Continue;
              }
          }
        }
      case State.WaitForLf:
        {
          switch(ch)
          {
            case '\n':
              _state = State.Main;
              _buffer.MarkField();
              _buffer.MarkRow();
              return XsvParseResult.Row;
            default:
              throw new InvalidOperationException("Expecting LF after CR");
          }
        }
      case State.UnquotedMain:
        {
          switch(ch)
          {
            case '\0':
              // EOF with a missing EOLN
              _state = State.Done;
              _buffer.MarkField();
              _buffer.MarkRow();
              return XsvParseResult.Row;
            case '\r':
              _state = State.WaitForLf;
              return XsvParseResult.Continue;
            case '\n':
              // Unix style line break, no preceding CR. Handle right away.
              _buffer.MarkField();
              _buffer.MarkRow();
              _state = State.Main;
              return XsvParseResult.Row;
            default:
              if(ch == _quote)
              {
                _state = State.Error;
                throw new InvalidOperationException("Found a quote marker in an unquoted field (the field should have been quoted)");
              }
              else if(ch == _separator)
              {
                _buffer.MarkField();
                _state = State.FieldPending;
                return XsvParseResult.Continue;
              }
              else
              {
                _state = State.UnquotedMain;
                _buffer.Put(ch);
                return XsvParseResult.Continue;
              }
          }
        }
      case State.QuotedMain:
        {
          switch(ch)
          {
            case '\0':
              _state = State.Error;
              throw new InvalidOperationException("Found EOF in an quoted field");
            default:
              if(ch == _quote)
              {
                // need next character to find out what this means
                _state = State.QuotedEscape;
                return XsvParseResult.Continue;
              }
              _state = State.QuotedMain;
              _buffer.Put(ch);
              return XsvParseResult.Continue;
          }
        }
      case State.QuotedEscape:
        {
          switch(ch)
          {
            case '\0':
              // EOF with a missing EOLN
              _state = State.Done;
              _buffer.MarkField();
              _buffer.MarkRow();
              return XsvParseResult.Row;
            case '\r':
              _state = State.WaitForLf;
              return XsvParseResult.Continue;
            case '\n':
              // Unix style line break, no preceding CR. Handle right away.
              _buffer.MarkField();
              _buffer.MarkRow();
              _state = State.Main;
              return XsvParseResult.Row;
            default:
              if(ch == _quote)
              {
                // it was an escaped (doubled) quote character
                _buffer.Put(_quote);
                _state = State.QuotedMain;
                return XsvParseResult.Continue;
              }
              else if(ch == _separator)
              {
                _buffer.MarkField();
                _state = State.FieldPending;
                return XsvParseResult.Continue;
              }
              else
              {
                _state = State.Error;
                throw new InvalidOperationException(
                  "Expecting quote marker, separator, line break or EOF after a quote character ");
              }
          }
        }
    }
  }

}
