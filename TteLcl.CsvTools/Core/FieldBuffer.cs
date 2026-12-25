using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Core;

/// <summary>
/// Wraps a <see cref="CharacterBuffer"/> and keeps track of fields within it
/// </summary>
public sealed class FieldBuffer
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
  /// Clear both the list of field markers and the underlying character buffer
  /// </summary>
  public void Clear()
  {
    _buffer.Clear();
    _tails.Clear();
  }

  /// <summary>
  /// Add a new field, using the current length of the underlying <see cref="CharacterBuffer"/>
  /// as the start of the next field.
  /// </summary>
  /// <returns>
  /// The index of the field that was marked and is now accessible through <see cref="this[int]"/>
  /// </returns>
  public int MarkField()
  {
    var index = _tails.Count;
    _tails.Add(_buffer.Count);
    return index;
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

}
