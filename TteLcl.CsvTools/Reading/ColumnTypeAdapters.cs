using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Reading;

/// <summary>
/// A function that converts a <see cref="ReadOnlySpan{T}"/> to <typeparamref name="T"/>.
/// </summary>
/// <remarks>
/// Note that in this case <see cref="Func{T, TResult}"/> seems the logical choice, but
/// that does not allow <see cref="ReadOnlySpan{T}"/> as (input) type parameter.
/// </remarks>
/// <typeparam name="T"></typeparam>
/// <param name="value"></param>
/// <returns></returns>
public delegate T ColumnTypeAdapter<out T>(ReadOnlySpan<char> value);

/// <summary>
/// A collection of type adapters (<see cref="ColumnTypeAdapter{T}"/>) for converting
/// character spans to various other types.
/// </summary>
public static class ColumnTypeAdapters
{

  /// <summary>
  /// Converts to a simple string
  /// </summary>
  /// <param name="value"></param>
  /// <returns></returns>
  public static string StringAdapter(ReadOnlySpan<char> value)
  {
    return new String(value);
  }

  /// <summary>
  /// Converts non-empty spans to a string and empty spans to null.
  /// </summary>
  public static ColumnTypeAdapter<string?> NullStringAdapter { get; } = WrapNull(StringAdapter);

  /// <summary>
  /// Converts decimal to a 64 bit integer
  /// </summary>
  /// <param name="value"></param>
  /// <returns></returns>
  public static long Int64Adapter(ReadOnlySpan<char> value)
  {
    return Int64.Parse(value);
  }

  /// <summary>
  /// Converts decimal to a 32 bit integer
  /// </summary>
  /// <param name="value"></param>
  /// <returns></returns>
  public static int Int32Adapter(ReadOnlySpan<char> value)
  {
    return Int32.Parse(value);
  }

  /// <summary>
  /// Converts a hexadecimal text (without prefix) to an unsigned 64 bit integer
  /// </summary>
  /// <param name="value"></param>
  /// <returns></returns>
  public static ulong Hex64Adapter(ReadOnlySpan<char> value)
  {
    return UInt64.Parse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
  }

  /// <summary>
  /// Converts a hexadecimal text (without prefix) to an unsigned 32 bit integer
  /// </summary>
  /// <param name="value"></param>
  /// <returns></returns>
  public static uint Hex32Adapter(ReadOnlySpan<char> value)
  {
    return UInt32.Parse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
  }

  /// <summary>
  /// An adapter converting character spans to booleans. "false", "0" and "no" are converted to
  /// <see langword="false"/> (case insensitive). "true", "1" and "yes" are converted to
  /// <see langword="true"/> (case insensitive). Other values throw an exception.
  /// </summary>
  public static ColumnTypeAdapter<bool> BoolAdapter { get; } = BooleanAdapterFactory([], []);

  /// <summary>
  /// A factory method to create a <see cref="ColumnTypeAdapter{T}"/> for booleans.
  /// </summary>
  /// <remarks>
  /// Passing an empty collection as either argument when the other is not empty is treated
  /// as the side with empty collection being default, always selected unless the non-empty side
  /// matches. If both collections are empty, predefined collection are used.
  /// </remarks>
  /// <param name="falseValues">
  /// The collection of strings to treat as <see langword="false"/> (case insensitively).
  /// Or an empty collection to have the resulting adapter default to <see langword="false"/>.
  /// If both collections are empty, this defaults to <c>["false", "0", "no"]</c>.
  /// </param>
  /// <param name="trueValues">
  /// The collection of strings to treat as <see langword="true"/> (case insensitively).
  /// Or an empty collection to have the resulting adapter default to <see langword="false"/>.
  /// If both collections are empty, this defaults to <c>["true", "1", "yes"]</c>.
  /// </param>
  /// <returns></returns>
  public static ColumnTypeAdapter<bool> BooleanAdapterFactory(
    IEnumerable<string> falseValues, IEnumerable<string> trueValues)
  {
    var falseSet = new HashSet<string>(falseValues, StringComparer.InvariantCultureIgnoreCase);
    var trueSet = new HashSet<string>(trueValues, StringComparer.InvariantCultureIgnoreCase);
    return value => AdaptBoolean(value, falseSet, trueSet);
  }

  /// <summary>
  /// Wrap a converter for a <b>struct</b> type <typeparamref name="T"/> into a converter to
  /// <c>Nullable&lt;T&gt;</c>, converting an empty string to <see langword="null"/> and
  /// uses the wrapped adapter otherwise.
  /// </summary>
  /// <typeparam name="T"></typeparam>
  /// <param name="rawAdapter"></param>
  /// <returns></returns>
  public static ColumnTypeAdapter<T?> WrapNullable<T>(ColumnTypeAdapter<T> rawAdapter)
    where T : struct
  {
    return value => value.Length == 0 ? null : rawAdapter(value);
  }

  /// <summary>
  /// Wrap a converter for a <b>reference</b> type <typeparamref name="T"/> into a converter that
  /// converts an empty string to <see langword="null"/> and uses the wrapped adapter otherwise.
  /// </summary>
  /// <typeparam name="T"></typeparam>
  /// <param name="rawAdapter"></param>
  /// <returns></returns>
  public static ColumnTypeAdapter<T?> WrapNull<T>(ColumnTypeAdapter<T> rawAdapter)
    where T : class
  {
    return value => value.Length == 0 ? null : rawAdapter(value);
  }

  private static bool AdaptBoolean(ReadOnlySpan<char> value, HashSet<string> falseSet, HashSet<string> trueSet)
  {
    var s = new String(value);
    if(trueSet.Contains(s))
    {
      return true;
    }
    if(falseSet.Contains(s))
    {
      return false;
    }
    // allow defaulting to the set that is empty before throwing
    if(falseSet.Count == 0)
    {
      return false;
    }
    if(trueSet.Count == 0)
    {
      return true;
    }
    throw new InvalidOperationException(
      $"The value is not recognized as a boolean value: '{s}'");
  }


}
