using System;
using System.IO;

using Xunit;

using TteLcl.CsvTools.Reading;

namespace UnitTests.TteLcl.CsvTools;

public class CoreReadingTests
{
  [Fact]
  public void BasicParsing()
  {
    var text = """
      a,b,c
      0,1,2
      one

      d,e,f,g
      "a, ""b",c,
      """;
    var reader = new XsvReader(',', '"');
    using var source = new StringReader(text);
    
    var row = reader.ReadRow(source);
    Assert.NotNull(row);
    Assert.Same(reader.Buffer, row);
    Assert.Equal(3, row.Count);
    var fields = row.Export();
    Assert.Equal(3, fields.Length);
    Assert.Equal(["a", "b", "c"], fields);

    Assert.Empty(reader.Header);

    row = reader.ReadRow(source);
    Assert.NotNull(row);
    Assert.Equal(3, row.Count);
    fields = row.Export();
    Assert.Equal(["0", "1", "2"], fields);

    row = reader.ReadRow(source);
    Assert.NotNull(row);
    Assert.Equal(1, row.Count);
    fields = row.Export();
    Assert.Equal(["one"], fields);

    row = reader.ReadRow(source);
    Assert.NotNull(row);
    Assert.Equal(1, row.Count);
    fields = row.Export();
    Assert.Equal([""], fields);

    row = reader.ReadRow(source);
    Assert.NotNull(row);
    Assert.Equal(4, row.Count);
    fields = row.Export();
    Assert.Equal(["d", "e", "f", "g"], fields);

    row = reader.ReadRow(source);
    Assert.NotNull(row);
    Assert.Equal(3, row.Count);
    fields = row.Export();
    Assert.Equal(["a, \"b", "c", ""], fields);

    row = reader.ReadRow(source);
    Assert.Null(row);
  }

  [Fact]
  public void HeaderedReading()
  {
    var text = """
      a,b,c
      0,1,2
      one

      d,e,f
      "a, b",c,
      """;
    var reader = new XsvReader(',', '"');
    using var source = new StringReader(text);

    var ok = reader.ReadHeaderRow(source);
    Assert.True(ok);
    Assert.NotEmpty(reader.Header);
    Assert.Equal(["a", "b", "c"], reader.Header);
    var row = reader.ReadDataRow(source, true, -1);
    Assert.NotNull(row);
    Assert.Equal(["0", "1", "2"], row.Export());
    Assert.Throws<InvalidOperationException>(
      () => reader.ReadDataRow(source, true, -1));
    // Despite the error, reading can continue, just skipping over the "one" line.
    row = reader.ReadDataRow(source, true /* relevant now */, -1);
    Assert.NotNull(row);
    Assert.Equal(["d", "e", "f"], row.Export());
  }
}
