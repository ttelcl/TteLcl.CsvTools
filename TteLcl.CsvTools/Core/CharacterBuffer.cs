using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Core;

/// <summary>
/// Buffer storing characters
/// </summary>
public class CharacterBuffer: IReadOnlyList<char>
{
  private char[] _buffer;

  /// <summary>
  /// Create a new empty <see cref="CharacterBuffer"/>
  /// </summary>
  /// <param name="capacity">
  /// The initial capacity (default 64). The minimum value is 8, lower values are
  /// silently increased to 8.
  /// </param>
  /// <param name="wipe">
  /// Sets the <see cref="Wipe"/> flag. If <see langword="true"/>, clearing or resizing the
  /// internal buffer will erase the content of the old buffer to zeros. 
  /// Default <see langword="false"/>.
  /// </param>
  public CharacterBuffer(int capacity = 64, bool wipe = false)
  {
    Wipe = wipe;
    if(capacity < 8)
    {
      capacity = 8;
    }
    _buffer = new char[capacity];
  }

  /// <summary>
  /// If <see langword="true"/>, the underlying buffer is cleared to '\0' by
  /// <see cref="Clear"/> and when <see cref="Reserve(int)"/> reallocates the buffer.
  /// (the latter is automatically called by all methods that add characters).
  /// </summary>
  public bool Wipe { get; }

  /// <summary>
  /// Get the current capacity
  /// </summary>
  public int Capacity => _buffer.Length;

  /// <summary>
  /// The current length of the buffered content
  /// </summary>
  public int Count { get; private set; }

  /// <summary>
  /// Append the character <paramref name="c"/> at the end of the buffer
  /// </summary>
  /// <param name="c"></param>
  public void Add(char c)
  {
    Reserve(1);
    _buffer[Count++] = c;
  }

  /// <summary>
  /// Append the <paramref name="characters"/> at the end of the buffer
  /// </summary>
  /// <param name="characters"></param>
  public void Add(ReadOnlySpan<char> characters)
  {
    Reserve(characters.Length);
    for(var i = 0; i < characters.Length; i++) // avoid allocating an enumerator
    {
      _buffer[Count++] = characters[i];
    }
  }

  /// <summary>
  /// Append the characters in the string <paramref name="s"/> at the end of this buffer
  /// </summary>
  /// <param name="s"></param>
  public void Add(string s)
  {
    Reserve(s.Length);
    for(var i = 0; i < s.Length; i++) // avoid allocating an enumerator
    {
      _buffer[Count++] = s[i];
    }
  }

  /// <summary>
  /// Get or set the character at the given index. Setting [<see cref="Count"/>] is
  /// permitted and is equivalent to <see cref="Add(char)"/>. Other than that,
  /// <paramref name="index"/> must be in the range [0,<see cref="Count"/>).
  /// </summary>
  /// <remarks>
  /// When accessing multiple characters, consider using <see cref="Slice(int, int)"/>
  /// instead (or <see cref="this[int, int]"/>)
  /// </remarks>
  /// <param name="index"></param>
  /// <returns></returns>
  /// <exception cref="ArgumentOutOfRangeException"></exception>
  public char this[int index] {
    get {
      if(index < 0 || index >= Count)
      {
        throw new ArgumentOutOfRangeException(nameof(index));
      }
      return _buffer[index];
    }
    set {
      if(index < 0 || index > Count)
      {
        throw new ArgumentOutOfRangeException(nameof(index));
      }
      if(index == Count)
      {
        Reserve(1);
        _buffer[Count++] = value;
      }
      else
      {
        _buffer[index] = value;
      }
    }
  }

  /// <summary>
  /// Get the range of characters from <paramref name="from"/> up to but not including
  /// <paramref name="tail"/>. Equivalent to <c>Slice(<paramref name="from"/>, 
  /// <paramref name="tail"/>-<paramref name="from"/>)</c>
  /// </summary>
  /// <param name="from"></param>
  /// <param name="tail"></param>
  /// <returns></returns>
  public ReadOnlySpan<char> this[int from, int tail] => Slice(from, tail-from);

  /// <summary>
  /// Clear the buffer and set <see cref="Count"/> back to 0.
  /// </summary>
  public void Clear()
  {
    if(Wipe)
    {
      Array.Clear(_buffer);
    }
    Count = 0;
  }

  /// <summary>
  /// Returns a <see cref="ReadOnlySpan{T}"/> on a slice of the current buffer. 
  /// (alternatively use <see cref="this[int, int]"/>, which wraps this method but uses
  /// a different interpretation of the second argument)
  /// </summary>
  /// <remarks>
  /// Note that the returned value is best considered to become invalid when adding
  /// any content to this <see cref="CharacterBuffer"/>.
  /// </remarks>
  /// <param name="from"></param>
  /// <param name="length"></param>
  /// <returns></returns>
  /// <exception cref="ArgumentOutOfRangeException"></exception>
  public ReadOnlySpan<char> Slice(int from, int length)
  {
    if(from < 0 || from > Count)
    {
      throw new ArgumentOutOfRangeException(nameof(from),
        $"'from' is out of bounds, valid values currently are from 0 to {Count}");
    }
    if(length < 0 || from+length > Count)
    {
      throw new ArgumentOutOfRangeException(nameof(length),
        $"'length' is out of bounds, valid values currently are from 0 to {Count}");
    }
    return _buffer.AsSpan(from, length);
  }

  /// <summary>
  /// Get the full content of this buffer as a <see cref="ReadOnlySpan{T}"/>.
  /// </summary>
  public ReadOnlySpan<char> Content => _buffer.AsSpan(0, Count);

  /// <summary>
  /// Ensure that there is room for at least <paramref name="capacity"/> more characters,
  /// resizing the buffer if necessary.
  /// </summary>
  /// <param name="capacity">The number of characters to reserve space for</param>
  /// <remarks>
  /// In normal use cases there is little reason to call this explicitly, since methods that
  /// append characters call this automatcally.
  /// </remarks>
  /// <returns>
  /// <see langword="true"/> if the buffer was resized, <see langword="false"/> if there
  /// was enough space.
  /// </returns>
  public bool Reserve(int capacity)
  {
    capacity += Count;
    if(capacity >= Capacity)
    {
      // grow exponentially to avoid many small resizes. Increment in steps of abou 50%
      var newCapacity = (Capacity*3) / 2;
      if(newCapacity < capacity)
      {
        // Big jump requested. Derive new size from new needed capacity, but add an extra
        // based on current size.
        newCapacity = capacity + Capacity/4;
      }
      var old = _buffer;
      _buffer = new char[newCapacity];
      Array.Copy(old, _buffer, Count);
      if(Wipe)
      {
        Array.Clear(old);
      }
      return true;
    }
    return false;
  }

  /// <inheritdoc/>
  public IEnumerator<char> GetEnumerator()
  {
    for(int i = 0; i < Count; i++)
    {
      yield return _buffer[i];
    }
  }

  IEnumerator IEnumerable.GetEnumerator()
  {
    return GetEnumerator();
  }
}
