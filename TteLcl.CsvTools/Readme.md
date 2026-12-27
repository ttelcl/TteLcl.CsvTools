# TteLcl.CsvTools

Utilities for reading and writing CSV files (and similar).

## Overview

This library provides CSV support at different levels:

* At low level the `TteLcl.CsvTools.Core` namespace provides a basic
CSV parser (`XsvParserState`) for converting a sequence of characters
(representing CSV data) to callbacks to fill a buffer (`IXsvReadBuffer`,
concretely implemented by `FieldBuffer`).
* At higher level the `TteLcl.CsvTools.Reading` namespace provides logic
for reading CSV data from a stream and access specified columns in a
typed interface: `XsvReader` reads and buffers the rows from a CSV stream,
while `NamedReadCellSet` allows you to set up up a collection of accessors
(`NamedReadCell<T>`) to read specific columns in a strongly typed fashion.
Functionality for parsing the CSV text to types is abstracted via the
delegate `ColumnTypeAdapter<T>`; the static class `ColumnTypeAdapters`
provides a collection of them, alongside some factory methods to construct
more.
* On the flip side, the `TteLcl.CsvTools.Writing` namespace provides logic
for writing CSV data to a stream. The class `XsvWriter` buffers data
for one CSV row for writing to a stream. For strongly typed column access
there is a `NamedWriteCellSet` for configuring a collection of columns to
write, specifying a column and formatter for each column. In this case the
type conversion is abstracted via the `ColumnTypeFormatter<T>` delegate,
and the static class `ColumnTypeFormatters` provides a handful of them
as well as some factories to help roll your own easily.

## XSV?

Several types in this libraries hint at "XSV" rather than "CSV": that is
used to indicate that the library supports not only traditional CSV, but
also other similar formats, using different field separators or
quoting characters.

## Example use for (typed) reading

Example that reads a CSV file that includes a text column 'name' and
an integer column 'count'. Any additionally columns are ignored. The
position of the columns is not constrained.

```csharp
var xr = new XsvReader();
var columns = new NamedReadCellSet(xr);
var colName = columns.Add("key", ColumnTypeAdapters.StringAdapter);
var colCount = columns.Add("count", ColumnTypeAdapters.Int32Adapter);
using(var source = File.OpenRead("myfile.csv")) {
  // Load the header from the file
  xr.ReadHeaderRow(source);
  // Now we know the actual column names, bind the column accessors
  var missing = columns.TryBindAll();
  // Handle binding failures. Kept simple here for demo's sake.
  if(missing.Count > 0) {
    throw new InvalidOperationException("Missing columns!!");
  }
  // Iterate over the rows.
  foreach(var row in xr.ReadDataRows(source)) {
    var name = colName.GetValue();
    var count = colCount.GetValue();
    // Now use name and count as you need
    ...
  }
  // (Alternatively call xr.ReadDataRow() repeatedly instead of
  // iterating with xr.ReadDataRows())
}
```

The typed reading API assumes well formatted CSV-like data, with
each row containing the same number of fields. The lower level API
supports also 'ragged' XSV data, such as multi-segment CSV files.

## Example use for (typed) writing

This example writes a CSV file with three columns: a text column
'key', an integer column 'code' and a boolean column 'flag'.
The boolean column will be written with values 'true' or 'false'.

```csharp
public record Data(string Key, int Code, bool Flag);
var data = new Data[] {
  new("a", 0, true),
  new("b", 1, false),
};

var xw = new XsvWriter();
var columns = new NamedWriteCellSet(xw);
var colKey = columns.Add("key", ColumnTypeFormatters.FormatString);
var colCode = columns.Add("code", ColumnTypeFormatters.FormatInt32);
var colFlag = columns.Add("flag", ColumnTypeFormatters.FormatTrueFalse);
using(var sink = File.OpenWrite("file.csv")) {
  // First write the header row
  columns.SendHeaderRow(sink);
  // Then write the data rows
  foreach(var x in data)
  {
    colKey.Set(x.Key);
    colCode.Set(x.Code);
    colFlag.Set(x.Flag);
    columns.SendValuesRow(sink);
  }
}
```

## Features

* Both `XsvReader` and `XsvWriter` take the separator and quoting character
to use as constructor arguments (defaulting to `,` and `"`).
* `XsvWriter` will handle quoting automattically. If a field needs quoting,
the field is quoted. As per CSV convention, quotes inside a field are
doubled to escape them.
* Fields are quoted in the following cases:
  * The field contains the separator character
  * The field contains the quoting character
  * The field starts or ends with whitespace
  * The field contains a line break anywhere
* Both `XsvReader` and `XsvWriter` support fields with line breaks.
  * Keep in mind that line breaks in CSV fields are a bit of a gray area.
  Not all CSV processing libraries properly support these.
