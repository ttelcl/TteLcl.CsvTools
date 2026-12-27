using System;
using System.IO;
using System.Linq;

using Xunit;
using Xunit.Abstractions;

using TteLcl.CsvTools.Writing;

namespace UnitTests.TteLcl.CsvTools;

public record Data(string Key, int Code, bool Flag);

public class WritingTests
{
  private readonly ITestOutputHelper _output;

  public WritingTests(ITestOutputHelper output)
  {
    _output = output;
  }

  [Fact]
  public void LowLevelWritingTest()
  {
    // The empty line is needed to ensure the multiline string ends with a line break.
    var expected = """
      key,code,flag
      a,0,true
      b,1,false

      """; 

    var w = new XsvWriter();
    string sunk;
    using(var sink = new StringWriter())
    {
      w.AppendField("key");
      w.AppendField("code");
      w.AppendField("flag");
      w.EmitRow(sink);
      w.AppendField("a");
      w.AppendField("0");
      w.AppendField("true");
      w.EmitRow(sink);
      w.AppendField("b");
      w.AppendField("1");
      w.AppendField("false");
      w.EmitRow(sink);
      sunk = sink.ToString();
    }
    Assert.Equal(expected, sunk);
  }

  [Fact]
  public void TypedWritingTest()
  {
    // The empty line is needed to ensure the multiline string ends with a line break.
    var expected = """
      key,code,flag
      a,0,true
      b,1,false

      """;

    var xw = new XsvWriter();
    var columns = new NamedWriteCellSet(xw);
    var colKey = columns.Add("key", ColumnTypeFormatters.FormatString);
    var colCode = columns.Add("code", ColumnTypeFormatters.FormatInt32);
    var colFlag = columns.Add("flag", ColumnTypeFormatters.FormatTrueFalse);
    string sunk;
    using(var sink = new StringWriter())
    {
      columns.SendHeaderRow(sink);

      colKey.Set("a");
      colCode.Set(0);
      colFlag.Set(true);
      columns.SendValuesRow(sink);
      
      colKey.Set("b");
      colCode.Set(1);
      colFlag.Set(false);
      columns.SendValuesRow(sink);
      
      sunk = sink.ToString();
    }
    Assert.Equal(expected, sunk);
  }


  [Fact]
  public void TypedDataWritingTest()
  {
    // The empty line is needed to ensure the multiline string ends with a line break.
    var expected = """
      key,code,flag
      a,0,true
      b,1,false
      "c, d",42,true

      """;
    var data = new Data[] {
      new("a", 0, true),
      new("b", 1, false),
      new("c, d", 42, true),
    };

    var xw = new XsvWriter();
    var columns = new NamedWriteCellSet(xw);
    var colKey = columns.Add("key", ColumnTypeFormatters.FormatString);
    var colCode = columns.Add("code", ColumnTypeFormatters.FormatInt32);
    var colFlag = columns.Add("flag", ColumnTypeFormatters.FormatTrueFalse);
    string sunk;
    using(var sink = new StringWriter())
    {
      columns.SendHeaderRow(sink);

      foreach(var x in data)
      {
        colKey.Set(x.Key);
        colCode.Set(x.Code);
        colFlag.Set(x.Flag);
        columns.SendValuesRow(sink);
      }

      sunk = sink.ToString();
    }
    Assert.Equal(expected, sunk);
  }
}
