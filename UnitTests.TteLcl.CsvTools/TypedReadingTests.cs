using System;
using System.IO;
using System.Linq;

using Xunit;
using Xunit.Abstractions;

using TteLcl.CsvTools.Reading;

namespace UnitTests.TteLcl.CsvTools;

public class TypedReadingTests
{
  private readonly ITestOutputHelper _output;

  public TypedReadingTests(ITestOutputHelper output)
  {
    _output = output;
  }

  [Fact]
  public void ProofOfConcept()
  {
    var text = """
      key,value,number,time,flag
      a,42,42.42,2026-12-30 15:22:21,true
      b,1,-0.42,2026-12-30 15:22,false
      c d,2,0.0,2026-12-30,yes
      e,0,0.0,2026-12-30 15:22:21.1234567,0
      """;

    var xr = new XsvReader();
    var columns = new NamedReadCellSet(xr);
    Assert.NotNull(xr);

    var colKey = columns.Add("key", ColumnTypeAdapters.StringAdapter);
    var colValue = columns.Add("value", ColumnTypeAdapters.Int64Adapter);
    var colNumber = columns.Add("number", ColumnTypeAdapters.DoubleAdapter);
    var colTime = columns.Add("time", ColumnTypeAdapters.SortableTimeAdapter);
    var colFlag = columns.Add("flag", ColumnTypeAdapters.BoolAdapter);
    var colMissing = columns.Add("foobar", ColumnTypeAdapters.Hex64Adapter, 42UL);

    var intColumns = columns.Subset<long>();
    Assert.NotNull(intColumns);
    Assert.Single(intColumns);

    using var source = new StringReader(text);
    Assert.Empty(xr.Header);
    
    xr.ReadHeaderRow(source);
    Assert.NotEmpty(xr.Header);
    Assert.Equal(5, xr.Header.Count);
    Assert.True(columns.Cells.Values.All(inrc => inrc.Index < 0));

    var missing = columns.TryBindAll();
    Assert.Single(missing);
    Assert.Equal("foobar", missing[0].ColumnName);

    xr.ReadDataRow(source);
    var key = colKey.GetValue();
    var value = colValue.GetValue();
    var number = colNumber.GetValue();
    var time = colTime.GetValue();
    var flag = colFlag.GetValue();
    var d = colMissing.GetValue();

    Assert.Equal("a", key);
    Assert.Equal(42, value);
    Assert.Equal(42.42, number);
    var dto = new DateTimeOffset(2026, 12, 30, 15, 22, 21, TimeSpan.Zero);
    Assert.Equal(dto, time);
    Assert.True(flag);
    Assert.Equal(42UL, d); // the configured default

    // for the rest just check that there are no unexpected exceptions
    var count = 0;
    foreach(var row in xr.ReadDataRows(source, true, -1))
    {
      count++;
      key = colKey.GetValue();
      value = colValue.GetValue();
      number = colNumber.GetValue();
      time = colTime.GetValue();
      flag = colFlag.GetValue();
      d = colMissing.GetValue();
      _output.WriteLine($"{key}, {value}, {flag}");
    }
    Assert.Equal(3, count);
  }
}
