using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TteLcl.CsvTools.Writing;

/// <summary>
/// Minimalistic interface for something that can write fields (in some framing
/// format)
/// </summary>
public interface IFieldWriter
{
  /// <summary>
  /// Accepts the <paramref name="span"/> as a new field to write.
  /// </summary>
  /// <param name="span"></param>
  void AppendField(ReadOnlySpan<char> span);
}

