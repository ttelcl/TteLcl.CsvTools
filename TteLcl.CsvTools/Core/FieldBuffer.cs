using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Core;

/// <summary>
/// Wraps a <see cref="CharacterBuffer"/> and keeps track of fields within it
/// </summary>
public sealed class FieldBuffer: IXsvReadBuffer
{
  private readonly CharacterBuffer _buffer;
  private readonly List<int> _tails;

  /// <summary>
  /// Create a new <see cref="FieldBuffer"/>
  /// </summary>
  /// <param name="buffer"></param>
  /// <param name="wipe"></param>
  public FieldBuffer(CharacterBuffer? buffer = null, bool wipe = false)
  {
    _buffer = buffer ?? new CharacterBuffer(wipe: wipe);
    _tails = new List<int>();
  }

  /// <summary>
  /// Returns the <paramref name="index"/>th field marked with <see cref="MarkField"/>.
  /// </summary>
  /// <param name="index"></param>
  /// <returns></returns>
  /// <exception cref="ArgumentOutOfRangeException"></exception>
  public ReadOnlySpan<char> this[int index] {
    get {
      if(index < 0 || index >= _tails.Count)
      {
        throw new ArgumentOutOfRangeException(nameof(index));
      }
      var start = index == 0 ? 0 : _tails[index-1];
      return _buffer[start, _tails[index]];
    }
  }

  /// <summary>
  /// Return the number of fields available
  /// </summary>
  public int Count => _tails.Count;

  /// <summary>
  /// Returns true if there is no buffered content and no more than one field.
  /// </summary>
  public bool IsEmpty => _buffer.Count == 0 && _tails.Count <= 1;

  /// <summary>
  /// Return a new array of strings, containing each of the current fields.
  /// </summary>
  /// <remarks>
  /// While an easy API to use, consider using <see cref="this[int]"/> instead,
  /// to avoid allocating many short lived strings.
  /// </remarks>
  /// <returns></returns>
  public string[] Export()
  {
    var row = new string[Count];
    for(var i = 0; i < Count; i++)
    {
      row[i] = Export(i);
    }
    return row;
  }

  /// <summary>
  /// Export one field to a string value
  /// </summary>
  /// <param name="index"></param>
  /// <returns></returns>
  public string Export(int index)
  {
    return new String(this[index]);
  }

  /// <summary>
  /// Clear both the list of field markers and the underlying character buffer
  /// </summary>
  public void Clear()
  {
    _buffer.Clear();
    _tails.Clear();
    RowComplete = false;
  }

  /// <summary>
  /// Add a new field, using the current length of the underlying <see cref="CharacterBuffer"/>
  /// as the start of the next field.
  /// </summary>
  /// <remarks>
  /// If <see cref="RowComplete"/> is set, the buffer is cleared first (marking an empty field)
  /// </remarks>
  public void MarkField()
  {
    if(RowComplete)
    {
      Reset();
    }
    _tails.Add(_buffer.Count);
  }

  /// <summary>
  /// Appends one character to the underlying <see cref="CharacterBuffer"/>
  /// </summary>
  /// <param name="c"></param>
  public void Add(char c) =>_buffer.Add(c);

  /// <summary>
  /// Appends the range of characters to the underlying <see cref="CharacterBuffer"/>
  /// </summary>
  /// <param name="characters"></param>
  public void Add(ReadOnlySpan<char> characters) => _buffer.Add(characters);

  /// <summary>
  /// Appends the characters in the given string to the underlying <see cref="CharacterBuffer"/>
  /// </summary>
  /// <param name="characters"></param>
  public void Add(string characters) => _buffer.Add(characters);

  /// <inheritdoc/>
  public void Put(char c)
  {
    if(RowComplete)
    {
      Reset();
    }
    Add(c);
  }

  /// <inheritdoc/>
  public void MarkRow()
  {
    if(RowComplete)
    {
      // Two row completions in a row. The second one is empty.
      Reset();
    }
    RowComplete = true;
  }

  /// <inheritdoc/>
  public void Reset()
  {
    Clear();
  }

  /// <inheritdoc/>
  public bool RowComplete { get; private set; }
}
