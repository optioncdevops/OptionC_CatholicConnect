namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// The one wrapper of BSoft.XlsxForge (decision D11) for the import templates of every service: builds a template workbook in memory (bold headers in row 1,
    /// in-cell drop-down lists fed by the hidden "Datasource" sheet, columns fitted) and reads an uploaded workbook back as text per cell, after checking that
    /// every sheet of the template is there with its headers. No template file is kept on disk and the uploaded file is never stored.
    /// </summary>
    /// <remarks>
    /// The reader never resolves a drop-down text to a key: XlsxForge refuses the whole file for one unknown text, while an import must report the row. The
    /// texts go to the service's stored procedure, which resolves them by name and flags the rows it cannot resolve. The file is opened with XlsxForge and its
    /// rows are read in one forward pass over the package it exposes (Workbook.Document): the package's own cell readers grow with the square of the row count
    /// (measured 2026-11-12: 3.1 s for 1,000 rows, 134 s for 10,000 rows of 19 columns), and the pass stops at the first row past the sheet's limit, so a large
    /// file is refused without being read.
    /// </remarks>
    public static class ExcelWorkbookHelper
    {
        /// <summary>
        /// The largest total uncompressed size (50 MB) of the parts of an uploaded workbook; a package declaring more is refused before it is expanded (a zip bomb).
        /// </summary>
        public const long MaxUncompressedBytes = 50L * 1024 * 1024;

        /// <summary>
        /// The row of the column headers.
        /// </summary>
        public const int HeaderRow = 1;

        /// <summary>
        /// The first data row.
        /// </summary>
        public const int DataStartRow = 2;

        /// <summary>
        /// The name of the hidden sheet that holds the drop-down lists.
        /// </summary>
        public const string DataSourceSheetName = "Datasource";

        /// <summary>
        /// The media type of an .xlsx workbook.
        /// </summary>
        public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        /// <summary>
        /// Builds a template workbook: one sheet per definition in order, the headers in row 1 in bold, a drop-down list on every column with choices (for the
        /// definition's data rows), and the hidden datasource sheet.
        /// </summary>
        /// <param name="sheets">The sheets of the template, the first one opens first.</param>
        /// <returns>The .xlsx file.</returns>
        public static byte[] BuildTemplate(IReadOnlyList<ExcelSheetDefinition> sheets)
        {
            ArgumentNullException.ThrowIfNull(sheets);
            using var workbook = new Workbook();
            int dataSourceColumn = 1;
            for (int index = 0; index < sheets.Count; index++)
            {
                var definition = sheets[index];
                var sheet = index == 0 ? workbook.Worksheets[1] : workbook.Worksheets.Add(definition.Name);
                sheet.Name = definition.Name;
                var mappings = new List<ExcelDropdownMappingWithDs>();
                for (int column = 1; column <= definition.Columns.Count; column++)
                {
                    var columnDefinition = definition.Columns[column - 1];
                    sheet.Cells[HeaderRow, column].Value = columnDefinition.Header;
                    if (columnDefinition.Choices.Count > 0)
                    {
                        mappings.Add(new ExcelDropdownMappingWithDs
                        {
                            UserColumn = ColumnLetter(column),
                            DataSourceKeyColumn = ColumnLetter(dataSourceColumn),
                            DataSourceDisplayColumn = ColumnLetter(dataSourceColumn + 1),
                            ApplyValidationToRow = DataStartRow + definition.DataRows - 1,
                            Items = [.. columnDefinition.Choices.Select((choice, position) => new ExcelDropdownItemWithDs { Key = position + 1, Display = choice })]
                        });
                        dataSourceColumn += 2;
                    }
                }

                if (definition.Columns.Count > 0)
                {
                    sheet.Range[$"A{HeaderRow}:{ColumnLetter(definition.Columns.Count)}{HeaderRow}"].Font.Bold = true;
                }

                if (mappings.Count > 0)
                {
                    sheet.PopulateDataSourceMappingsInCells(DataStartRow, mappings, DataSourceSheetName);
                }

                sheet.Autofit();
            }

            using var content = workbook.ToStream();
            using var buffer = new MemoryStream();
            content.CopyTo(buffer);
            return buffer.ToArray();
        }

        /// <summary>
        /// Checks the zip directory of an uploaded workbook before any library expands it: the parts may declare at most MaxUncompressedBytes in total. The stream
        /// position is restored. A stream that cannot seek is not checked here (an IFormFile stream always can).
        /// </summary>
        /// <param name="content">The uploaded file.</param>
        /// <returns>True when the package is within the limit (or the stream cannot seek); false when it declares more, or is not a zip package.</returns>
        public static bool IsWithinUncompressedLimit(Stream content)
        {
            ArgumentNullException.ThrowIfNull(content);
            if (!content.CanSeek)
            {
                return true;
            }

            long start = content.Position;
            try
            {
                using var package = new System.IO.Compression.ZipArchive(content, System.IO.Compression.ZipArchiveMode.Read, true);
                long total = 0;
                foreach (var entry in package.Entries)
                {
                    total += entry.Length;
                    if (total > MaxUncompressedBytes)
                    {
                        return false;
                    }
                }

                return true;
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException)
            {
                // A stream too short for a zip directory raises IOException (seek before the start); garbage raises InvalidDataException.
                return false;
            }
            finally
            {
                content.Position = start;
            }
        }

        /// <summary>
        /// Reads an uploaded workbook against its template: every sheet must exist with the template headers in row 1 (in order) and at most its DataRows
        /// filled rows; the filled rows of each sheet are returned as text (ConversionHelper.ToCellText), empty rows skipped.
        /// </summary>
        /// <param name="content">The uploaded file.</param>
        /// <param name="sheets">The sheets of the template.</param>
        /// <returns>The rows of every sheet, or the reason the file cannot be read (not a workbook or larger than MaxUncompressedBytes once expanded, a sheet missing,
        /// other headers, too many rows).</returns>
        public static ExcelReadResult ReadSheets(Stream content, IReadOnlyList<ExcelSheetDefinition> sheets)
        {
            ArgumentNullException.ThrowIfNull(content);
            ArgumentNullException.ThrowIfNull(sheets);
            if (!IsWithinUncompressedLimit(content))
            {
                return new ExcelReadResult { Status = ExcelReadStatus.NotAWorkbook };
            }

            SpreadsheetDocument document;
            try
            {
                document = SpreadsheetDocument.Open(content, false);
            }
            catch (Exception exception) when (exception is FileFormatException or InvalidDataException or OpenXmlPackageException or ArgumentException)
            {
                return new ExcelReadResult { Status = ExcelReadStatus.NotAWorkbook };
            }

            using (document)
            {
                // One forward pass over the rows of the package (the OpenXML SDK XlsxForge is built on): the cell readers of BSoft.XlsxForge 1.2.0
                // (ReadRowsWithDs, Range.Value) slow down with the square of the row count (about 134 s for 10,000 rows of 19 columns, measured 2026-11-12) and
                // the package it opens is not public, so the upload is read here directly.
                var workbookPart = document.WorkbookPart;
                var entries = workbookPart?.Workbook?.Sheets?.Elements<OpenXml.Sheet>().ToList() ?? [];
                string[] sharedStrings = [.. workbookPart?.SharedStringTablePart?.SharedStringTable?.Elements<OpenXml.SharedStringItem>().Select(item => item.InnerText) ?? []];
                var dateStyles = DateStyles(workbookPart?.WorkbookStylesPart?.Stylesheet);
                var read = new Dictionary<string, IReadOnlyList<ExcelSheetRow>>(StringComparer.Ordinal);
                foreach (var definition in sheets)
                {
                    string? partId = entries.Find(entry => string.Equals(entry.Name?.Value, definition.Name, StringComparison.Ordinal))?.Id?.Value;
                    if (workbookPart is null || partId is null || !workbookPart.TryGetPartById(partId, out var found) || found is not WorksheetPart part)
                    {
                        return new ExcelReadResult { Status = ExcelReadStatus.SheetMissing, SheetName = definition.Name };
                    }

                    var rows = new List<ExcelSheetRow>();
                    bool headersMatch = definition.Columns.Count == 0;
                    uint rowNumber = 0;
                    foreach (var row in part.Worksheet?.GetFirstChild<OpenXml.SheetData>()?.Elements<OpenXml.Row>() ?? [])
                    {
                        rowNumber = row.RowIndex?.Value ?? (rowNumber + 1);
                        var cells = ReadCells(row, sharedStrings, dateStyles);
                        if (rowNumber == HeaderRow)
                        {
                            headersMatch = definition.Columns.Select((column, index) => string.Equals(ConversionHelper.ToCellText(cells.GetValueOrDefault(index + 1), false, false), column.Header, StringComparison.Ordinal)).All(match => match);
                            if (!headersMatch)
                            {
                                return new ExcelReadResult { Status = ExcelReadStatus.HeaderMismatch, SheetName = definition.Name };
                            }
                        }
                        else if (rowNumber >= DataStartRow)
                        {
                            var values = new Dictionary<string, string?>(StringComparer.Ordinal);
                            for (int column = 1; column <= definition.Columns.Count; column++)
                            {
                                var columnDefinition = definition.Columns[column - 1];
                                values[columnDefinition.Header] = ConversionHelper.ToCellText(cells.GetValueOrDefault(column), columnDefinition.IsDate, columnDefinition.KeepSpaces);
                            }

                            if (values.Values.Any(value => value is not null))
                            {
                                rows.Add(new ExcelSheetRow { RowNumber = (int)rowNumber, Values = values });
                                if (rows.Count > definition.DataRows)
                                {
                                    return new ExcelReadResult { Status = ExcelReadStatus.TooManyRows, SheetName = definition.Name };
                                }
                            }
                        }
                    }

                    if (!headersMatch)
                    {
                        return new ExcelReadResult { Status = ExcelReadStatus.HeaderMismatch, SheetName = definition.Name };
                    }

                    read[definition.Name] = rows;
                }

                return new ExcelReadResult { Status = ExcelReadStatus.Read, Sheets = read };
            }
        }

        /// <summary>
        /// Returns the letters of a column number (1 = A, 27 = AA).
        /// </summary>
        /// <param name="column">The one-based column number.</param>
        /// <returns>The column letters.</returns>
        public static string ColumnLetter(int column)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(column, 1);
            var letters = new StringBuilder();
            int remaining = column;
            while (remaining > 0)
            {
                int digit = (remaining - 1) % 26;
                letters.Insert(0, (char)('A' + digit));
                remaining = (remaining - 1) / 26;
            }

            return letters.ToString();
        }

        /// <summary>
        /// Returns the column number of a cell reference (A1 = 1, AB12 = 28).
        /// </summary>
        /// <param name="reference">The A1-style reference.</param>
        /// <returns>The one-based column number, or 0 when the reference has no letters.</returns>
        public static int ColumnNumber(string reference)
        {
            ArgumentNullException.ThrowIfNull(reference);
            int column = 0;
            foreach (char letter in reference)
            {
                if (letter is < 'A' or > 'Z')
                {
                    break;
                }

                column = (column * 26) + letter - 'A' + 1;
            }

            return column;
        }

        /// <summary>
        /// Says whether a built-in number format of Excel shows a date (14 to 17, 22, 27 to 36, 50 to 58; the time-only formats are not dates).
        /// </summary>
        /// <param name="numberFormatId">The number format identifier.</param>
        /// <returns>True for a date format.</returns>
        public static bool IsBuiltInDateFormat(uint numberFormatId)
        {
            return BuiltInDateFormats.Contains(numberFormatId);
        }

        /// <summary>
        /// The built-in number formats of Excel that show a date (14 to 17, 22, 27 to 36, 50 to 58).
        /// </summary>
        public static IReadOnlySet<uint> BuiltInDateFormats { get; } = new HashSet<uint> { 14, 15, 16, 17, 22, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 50, 51, 52, 53, 54, 55, 56, 57, 58 };

        /// <summary>
        /// Says whether a custom number format shows a date: it has a day or a year part once the quoted text and the bracketed sections are removed.
        /// </summary>
        /// <param name="formatCode">The format code, for example "yyyy-mm-dd" or "0.00".</param>
        /// <returns>True for a date format.</returns>
        public static bool IsDateFormatCode(string? formatCode)
        {
            if (string.IsNullOrEmpty(formatCode))
            {
                return false;
            }

            var visible = new StringBuilder();
            bool quoted = false;
            bool bracketed = false;
            foreach (char character in formatCode)
            {
                if (character == '"')
                {
                    quoted = !quoted;
                }
                else if (!quoted && character == '[')
                {
                    bracketed = true;
                }
                else if (!quoted && character == ']')
                {
                    bracketed = false;
                }
                else if (!quoted && !bracketed)
                {
                    visible.Append(char.ToLowerInvariant(character));
                }
            }

            string text = visible.ToString();
            return text.Contains('y', StringComparison.Ordinal) || text.Contains('d', StringComparison.Ordinal);
        }

        /// <summary>
        /// Reads the values of the cells of one row, keyed by column number.
        /// </summary>
        /// <param name="row">The row of the sheet data.</param>
        /// <param name="sharedStrings">The shared string table of the workbook.</param>
        /// <param name="dateStyles">The cell style indexes that show a date.</param>
        /// <returns>The values (string, double, DateTime or bool; null for an empty cell).</returns>
        private static Dictionary<int, object?> ReadCells(OpenXml.Row row, string[] sharedStrings, HashSet<uint> dateStyles)
        {
            var cells = new Dictionary<int, object?>();
            int position = 0;
            foreach (var cell in row.Elements<OpenXml.Cell>())
            {
                position = cell.CellReference?.Value is { } reference ? ColumnNumber(reference) : position + 1;
                cells[position] = CellValue(cell, sharedStrings, dateStyles);
            }

            return cells;
        }

        /// <summary>
        /// Decodes the value of one cell: a shared or inline string, a boolean, a formula's text result, or a number (a DateTime when the cell style shows a date).
        /// </summary>
        /// <param name="cell">The cell.</param>
        /// <param name="sharedStrings">The shared string table of the workbook.</param>
        /// <param name="dateStyles">The cell style indexes that show a date.</param>
        /// <returns>The value, or null for an empty cell.</returns>
        private static object? CellValue(OpenXml.Cell cell, string[] sharedStrings, HashSet<uint> dateStyles)
        {
            var type = cell.DataType?.Value;
            if (type == OpenXml.CellValues.InlineString)
            {
                return cell.InlineString?.InnerText;
            }

            string? raw = cell.CellValue?.Text;
            if (raw is null)
            {
                return null;
            }

            if (type == OpenXml.CellValues.SharedString)
            {
                return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int index) && index >= 0 && index < sharedStrings.Length ? sharedStrings[index] : null;
            }

            if (type == OpenXml.CellValues.Boolean)
            {
                return raw == "1";
            }

            if (type == OpenXml.CellValues.String || type == OpenXml.CellValues.Error || type == OpenXml.CellValues.Date)
            {
                return raw;
            }

            if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
            {
                return raw;
            }

            bool isDate = cell.StyleIndex?.Value is uint style && dateStyles.Contains(style) && number >= ConversionHelper.FirstCellDateSerial && number <= ConversionHelper.LastCellDateSerial;
            return isDate ? DateTime.FromOADate(number) : number;
        }

        /// <summary>
        /// Returns the indexes of the cell styles of a workbook that show a date (a built-in date format or a custom one with a day or a year part).
        /// </summary>
        /// <param name="stylesheet">The stylesheet of the workbook, or null.</param>
        /// <returns>The style indexes.</returns>
        private static HashSet<uint> DateStyles(OpenXml.Stylesheet? stylesheet)
        {
            var customDates = new HashSet<uint>();
            foreach (var format in stylesheet?.NumberingFormats?.Elements<OpenXml.NumberingFormat>() ?? [])
            {
                if (format.NumberFormatId?.Value is uint id && IsDateFormatCode(format.FormatCode?.Value))
                {
                    customDates.Add(id);
                }
            }

            var styles = new HashSet<uint>();
            uint index = 0;
            foreach (var cellFormat in stylesheet?.CellFormats?.Elements<OpenXml.CellFormat>() ?? [])
            {
                uint formatId = cellFormat.NumberFormatId?.Value ?? 0;
                if (IsBuiltInDateFormat(formatId) || customDates.Contains(formatId))
                {
                    styles.Add(index);
                }

                index++;
            }

            return styles;
        }
    }
}
