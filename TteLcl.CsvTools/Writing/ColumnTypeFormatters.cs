using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Writing;

/// <summary>
/// Represents a way to format a value of type <typeparamref name="T"/> and write it as
/// a field to <paramref name="destination"/>.
/// </summary>
/// <typeparam name="T"></typeparam>
/// <param name="value"></param>
/// <param name="destination"></param>
public delegate void ColumnFormatter<in T>(T value, IFieldWriter destination);

/// <summary>
/// A collection of <see cref="ColumnFormatter{T}"/> implementations (either as function
/// or as delegate instance), as well as factories to roll your own.
/// </summary>
public static class ColumnTypeFormatters
{
  /*
   * Design note:
   * Q: why expose instances typed as ColumnFormatter{T} when the method implementing it is also present?
   * A: They are _almost_ equivalent, but the explicit instance carries more type information, allowing
   *    to drop the type parameter from a generic method when there is a ColumnFormatter argument.
   * So: this allows writing
   *   var myStringCol = namedWriteCellSet.Add("name", ColumnTypeFormatters.FormatString)
   * instead of having to write
   *   var myStringCol = namedWriteCellSet.Add<string>("name", ColumnTypeFormatters.FormatString)
   */

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see langword="string"/>.
  /// </summary>
  public static ColumnFormatter<string> FormatString { get; } =
    // Cannot use FormatterFactory(), because string does not implement IFormattable.
    _FormatString;

  private static void _FormatString(string value, IFieldWriter destination)
  {
    destination.AppendField(value);
  }

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see langword="long"/>.
  /// Formats the integer in normal decimal format.
  /// </summary>
  public static ColumnFormatter<long> FormatInt64 { get; } = FormatterFactory<long>(null);

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see langword="int"/>.
  /// Formats the integer in normal decimal format.
  /// </summary>
  public static ColumnFormatter<int> FormatInt32 { get; } = FormatterFactory<int>(null);

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see langword="uint"/>.
  /// Formats the integer in normal decimal format.
  /// </summary>
  public static ColumnFormatter<ulong> FormatUInt64 { get; } = FormatterFactory<ulong>(null);

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see langword="ulong"/>.
  /// Formats the integer in normal decimal format.
  /// </summary>
  public static ColumnFormatter<uint> FormatUInt32 { get; } = FormatterFactory<uint>(null);

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see langword="ulong"/>.
  /// Formats the integer in hexadecimal without prefix (using uppercase letters and no specific digit count)
  /// </summary>
  public static ColumnFormatter<ulong> FormatHex64 { get; } = FormatterFactory<ulong>("X");

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see langword="uint"/>.
  /// Formats the integer in hexadecimal without prefix (using uppercase letters and no specific digit count)
  /// </summary>
  public static ColumnFormatter<uint> FormatHex32 { get; } = FormatterFactory<uint>("X");

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see langword="bool"/>.
  /// Formats <see langword="false"/> to "false" and <see langword="true"/> to "true".
  /// </summary>
  public static ColumnFormatter<bool> FormatTrueFalse { get; } = BooleanFormatterFactory("false", "true");

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see langword="bool"/>.
  /// Formats <see langword="false"/> to "False" and <see langword="true"/> to "True" (i.e. using 'Pascal casing').
  /// </summary>
  public static ColumnFormatter<bool> FormatTrueFalsePascal { get; } = BooleanFormatterFactory("False", "True");

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see langword="bool"/>.
  /// Formats <see langword="false"/> to "0" and <see langword="true"/> to "1".
  /// </summary>
  public static ColumnFormatter<bool> FormatOneZero { get; } = BooleanFormatterFactory("0", "1");

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see langword="bool"/>.
  /// Formats <see langword="false"/> to "no" and <see langword="true"/> to "yes".
  /// </summary>
  public static ColumnFormatter<bool> FormatYesNo { get; } = BooleanFormatterFactory("no", "yes");

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see cref="DateTimeOffset"/>, formatting only
  /// the date part, using the ISO date format 'yyyy-MM-dd' (sortable)
  /// </summary>
  public static ColumnFormatter<DateTimeOffset> FormatDate { get; }
    = FormatterFactory<DateTimeOffset>("yyyy-MM-dd");

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see cref="DateTimeOffset"/>, formatting
  /// date and minute precision using a sortable format 'yyyy-MM-dd HH:mm'
  /// </summary>
  public static ColumnFormatter<DateTimeOffset> FormatToMinutes { get; }
    = FormatterFactory<DateTimeOffset>("yyyy-MM-dd HH:mm");

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see cref="DateTimeOffset"/>, formatting
  /// date and time to seconds precision using a sortable format 'yyyy-MM-dd HH:mm:ss'
  /// </summary>
  public static ColumnFormatter<DateTimeOffset> FormatToSeconds { get; }
    = FormatterFactory<DateTimeOffset>("yyyy-MM-dd HH:mm:ss");

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see cref="DateTimeOffset"/>, formatting
  /// date and time to seconds precision using a sortable filename safe format 'yyyyMMdd-HHmmss'
  /// </summary>
  public static ColumnFormatter<DateTimeOffset> FormatToFilenameSeconds { get; }
    = FormatterFactory<DateTimeOffset>("yyyyMMdd-HHmmss");

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see cref="DateTimeOffset"/>, formatting
  /// date and time to milliseconds precision using a sortable filename safe format 'yyyyMMdd-HHmmss-fff'
  /// </summary>
  public static ColumnFormatter<DateTimeOffset> FormatToFilenameMillis { get; }
    = FormatterFactory<DateTimeOffset>("yyyyMMdd-HHmmss-fff");

  /// <summary>
  /// Implements <see cref="ColumnFormatter{T}"/> for <see cref="DateTimeOffset"/>, formatting
  /// date and time to ticks precision using a sortable filename safe format 'yyyyMMdd-HHmmss-fffffff'
  /// </summary>
  public static ColumnFormatter<DateTimeOffset> FormatToFilenameMax { get; }
    = FormatterFactory<DateTimeOffset>("yyyyMMdd-HHmmss-fffffff");

  /// <summary>
  /// Returns a <see cref="ColumnFormatter{T}"/> for a type <typeparamref name="T"/> that implements
  /// <see cref="IFormattable"/>, using the specified <paramref name="format"/> and 
  /// <see cref="CultureInfo.InvariantCulture"/>
  /// </summary>
  /// <typeparam name="T"></typeparam>
  /// <param name="format"></param>
  /// <returns></returns>
  public static ColumnFormatter<T> FormatterFactory<T>(string? format)
    where T : IFormattable
  {
    return (T t, IFieldWriter fw) => fw.AppendField(t.ToString(format, CultureInfo.InvariantCulture));
  }

  /// <summary>
  /// Returns a <see cref="ColumnFormatter{T}"/> for a type <typeparamref name="T"/> that implements
  /// <see cref="IFormattable"/>, using the specified <paramref name="format"/> and 
  /// <see cref="CultureInfo.InvariantCulture"/>
  /// </summary>
  /// <typeparam name="T"></typeparam>
  /// <param name="format"></param>
  /// <param name="formatProvider"></param>
  /// <returns></returns>
  public static ColumnFormatter<T> FormatterFactory<T>(string? format, IFormatProvider? formatProvider)
    where T : IFormattable
  {
    return (T t, IFieldWriter fw) => fw.AppendField(t.ToString(format, formatProvider));
  }

  /// <summary>
  /// Returns a <see cref="ColumnFormatter{T}"/> for <see langword="bool"/>, converting the value to
  /// <paramref name="trueValue"/> or <paramref name="falseValue"/> depending on the input.
  /// </summary>
  /// <param name="falseValue"></param>
  /// <param name="trueValue"></param>
  /// <returns></returns>
  public static ColumnFormatter<bool> BooleanFormatterFactory(string falseValue, string trueValue)
  {
    return (bool b, IFieldWriter fw) => fw.AppendField(b ? trueValue : falseValue);
  }
}
