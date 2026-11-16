namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// Builds the .xlsx file of an exported list (a report of any service, decision P74 of the Parish migration): the title lines, a bold header row with a
    /// filter, one row per record (text as inline strings, so a value is never read as a formula; dates and numbers typed) and the footer line, in one
    /// worksheet with the header frozen.
    /// </summary>
    /// <remarks>
    /// Written with the OpenXML SDK (the package BSoft.XlsxForge is built on) in one pass: the cell and range writers of BSoft.XlsxForge 1.2.0 slow down with
    /// the square of the row count (measured 2026-11-14 on 10 columns: cell by cell 5.4 s for 1,000 rows; one range 0.5 s for 1,000 rows and 12.8 s for
    /// 5,000), so a 20,000-row export would take minutes; the import templates stay on XlsxForge (ExcelWorkbookHelper.BuildTemplate).
    /// </remarks>
    public static class ExcelListWriter
    {
        /// <summary>
        /// The longest worksheet name Excel accepts.
        /// </summary>
        public const int MaxSheetNameLength = 31;

        /// <summary>
        /// The longest text Excel keeps in one cell.
        /// </summary>
        public const int MaxCellTextLength = 32767;

        /// <summary>
        /// The narrowest column width (characters).
        /// </summary>
        public const int MinColumnWidth = 8;

        /// <summary>
        /// The widest column width (characters); longer text wraps on screen only when the user widens the column.
        /// </summary>
        public const int MaxColumnWidth = 60;

        /// <summary>
        /// The number of data rows measured to size a column.
        /// </summary>
        public const int WidthSampleRows = 500;

        /// <summary>
        /// The width of a date column (characters).
        /// </summary>
        public const int DateColumnWidth = 12;

        /// <summary>
        /// The width of a date and time column (characters).
        /// </summary>
        public const int DateTimeColumnWidth = 17;

        /// <summary>
        /// The cell style of the first title line (bold, larger).
        /// </summary>
        public const uint TitleStyle = 1;

        /// <summary>
        /// The cell style of the header row (bold on a light fill).
        /// </summary>
        public const uint HeaderStyle = 2;

        /// <summary>
        /// The cell style of a date (yyyy-mm-dd).
        /// </summary>
        public const uint DateStyle = 3;

        /// <summary>
        /// The cell style of a date and time (yyyy-mm-dd hh:mm).
        /// </summary>
        public const uint DateTimeStyle = 4;

        /// <summary>
        /// The custom number format id of a date.
        /// </summary>
        public const uint DateFormatId = 164;

        /// <summary>
        /// The custom number format id of a date and time.
        /// </summary>
        public const uint DateTimeFormatId = 165;

        /// <summary>
        /// The worksheet name used when the definition gives none that Excel accepts.
        /// </summary>
        public const string DefaultSheetName = "Report";

        /// <summary>
        /// Builds the workbook of an exported list.
        /// </summary>
        /// <param name="definition">The title lines, the columns, the rows and the footer line.</param>
        /// <returns>The .xlsx file (media type ExcelWorkbookHelper.ContentType).</returns>
        public static byte[] Build(ExcelListDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);
            var columns = definition.Columns;
            using var buffer = new MemoryStream();
            using (var document = SpreadsheetDocument.Create(buffer, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook))
            {
                var workbookPart = document.AddWorkbookPart();
                workbookPart.Workbook = new OpenXml.Workbook();
                var stylesPart = workbookPart.AddNewPart<WorkbookStylesPart>();
                stylesPart.Stylesheet = BuildStylesheet();
                var sheetPart = workbookPart.AddNewPart<WorksheetPart>();

                var sheetData = new OpenXml.SheetData();
                uint rowIndex = 0;
                foreach (string line in definition.TitleLines.Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => line!.Trim()))
                {
                    rowIndex++;
                    sheetData.Append(TextRow(rowIndex, line, rowIndex == 1 ? TitleStyle : 0));
                }

                rowIndex += rowIndex > 0 ? 2u : 1u;
                uint headerRow = rowIndex;
                var header = new OpenXml.Row { RowIndex = headerRow };
                for (int column = 0; column < columns.Count; column++)
                {
                    header.Append(TextCell(column + 1, headerRow, columns[column].Header, HeaderStyle));
                }

                sheetData.Append(header);
                foreach (var values in definition.Rows)
                {
                    rowIndex++;
                    sheetData.Append(DataRow(rowIndex, columns, values));
                }

                uint lastDataRow = rowIndex;
                if (!string.IsNullOrWhiteSpace(definition.FooterLine))
                {
                    rowIndex += 2;
                    sheetData.Append(TextRow(rowIndex, definition.FooterLine.Trim(), 0));
                }

                string sheetName = SheetName(definition.SheetName);
                var worksheet = new OpenXml.Worksheet();
                worksheet.Append(new OpenXml.SheetViews(new OpenXml.SheetView(new OpenXml.Pane
                {
                    VerticalSplit = headerRow,
                    TopLeftCell = $"A{headerRow + 1}",
                    ActivePane = OpenXml.PaneValues.BottomLeft,
                    State = OpenXml.PaneStateValues.Frozen
                })
                { TabSelected = true, WorkbookViewId = 0U }));
                if (columns.Count > 0)
                {
                    worksheet.Append(ColumnWidths(definition));
                }

                worksheet.Append(sheetData);
                string filterRange = columns.Count > 0 ? $"A{headerRow}:{ExcelWorkbookHelper.ColumnLetter(columns.Count)}{lastDataRow}" : string.Empty;
                if (columns.Count > 0)
                {
                    worksheet.Append(new OpenXml.AutoFilter { Reference = filterRange });
                }

                sheetPart.Worksheet = worksheet;
                workbookPart.Workbook.Append(new OpenXml.Sheets(new OpenXml.Sheet { Id = workbookPart.GetIdOfPart(sheetPart), SheetId = 1U, Name = sheetName }));
                if (columns.Count > 0)
                {
                    string absolute = $"$A${headerRow}:${ExcelWorkbookHelper.ColumnLetter(columns.Count)}${lastDataRow}";
                    workbookPart.Workbook.Append(new OpenXml.DefinedNames(new OpenXml.DefinedName($"'{sheetName.Replace("'", "''", StringComparison.Ordinal)}'!{absolute}")
                    {
                        Name = "_xlnm._FilterDatabase",
                        LocalSheetId = 0U,
                        Hidden = true
                    }));
                }
            }

            return buffer.ToArray();
        }

        /// <summary>
        /// Returns the worksheet name Excel accepts: the characters : \ / ? * [ ] replaced by a space, at most 31 characters, DefaultSheetName when empty.
        /// </summary>
        /// <param name="name">The name asked for.</param>
        /// <returns>The name used.</returns>
        public static string SheetName(string? name)
        {
            var cleaned = new StringBuilder();
            foreach (char character in name ?? string.Empty)
            {
                cleaned.Append(character is ':' or '\\' or '/' or '?' or '*' or '[' or ']' ? ' ' : character);
            }

            string text = cleaned.ToString().Trim();
            if (text.Length > MaxSheetNameLength)
            {
                text = text[..MaxSheetNameLength].TrimEnd();
            }

            return text.Length == 0 ? DefaultSheetName : text;
        }

        /// <summary>
        /// Returns the text of a cell: the control characters an XML document cannot hold removed (tab, line feed and carriage return kept), at most
        /// MaxCellTextLength characters.
        /// </summary>
        /// <param name="text">The text, or null.</param>
        /// <returns>The text to write.</returns>
        public static string CellText(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var cleaned = new StringBuilder(text.Length);
            foreach (char character in text)
            {
                if (!char.IsControl(character) || character is '\t' or '\n' or '\r')
                {
                    cleaned.Append(character);
                }
            }

            return cleaned.Length > MaxCellTextLength ? cleaned.ToString(0, MaxCellTextLength) : cleaned.ToString();
        }

        /// <summary>
        /// Builds the stylesheet: the default style, the bold title, the header (bold on a light fill), the date and the date-and-time styles.
        /// </summary>
        /// <returns>The stylesheet.</returns>
        private static OpenXml.Stylesheet BuildStylesheet()
        {
            var numberingFormats = new OpenXml.NumberingFormats(
                new OpenXml.NumberingFormat { NumberFormatId = DateFormatId, FormatCode = "yyyy-mm-dd" },
                new OpenXml.NumberingFormat { NumberFormatId = DateTimeFormatId, FormatCode = "yyyy-mm-dd hh:mm" })
            { Count = 2U };
            var fonts = new OpenXml.Fonts(
                new OpenXml.Font(new OpenXml.FontSize { Val = 11D }, new OpenXml.FontName { Val = "Calibri" }),
                new OpenXml.Font(new OpenXml.Bold(), new OpenXml.FontSize { Val = 14D }, new OpenXml.FontName { Val = "Calibri" }),
                new OpenXml.Font(new OpenXml.Bold(), new OpenXml.FontSize { Val = 11D }, new OpenXml.FontName { Val = "Calibri" }))
            { Count = 3U };
            var fills = new OpenXml.Fills(
                new OpenXml.Fill(new OpenXml.PatternFill { PatternType = OpenXml.PatternValues.None }),
                new OpenXml.Fill(new OpenXml.PatternFill { PatternType = OpenXml.PatternValues.Gray125 }),
                new OpenXml.Fill(new OpenXml.PatternFill(new OpenXml.ForegroundColor { Rgb = "FFE2E8F0" }) { PatternType = OpenXml.PatternValues.Solid }))
            { Count = 3U };
            var borders = new OpenXml.Borders(new OpenXml.Border()) { Count = 1U };
            var styleFormats = new OpenXml.CellStyleFormats(new OpenXml.CellFormat()) { Count = 1U };
            var cellFormats = new OpenXml.CellFormats(
                new OpenXml.CellFormat(),
                new OpenXml.CellFormat { FontId = 1U, ApplyFont = true },
                new OpenXml.CellFormat { FontId = 2U, FillId = 2U, ApplyFont = true, ApplyFill = true },
                new OpenXml.CellFormat { NumberFormatId = DateFormatId, ApplyNumberFormat = true },
                new OpenXml.CellFormat { NumberFormatId = DateTimeFormatId, ApplyNumberFormat = true })
            { Count = 5U };
            var cellStyles = new OpenXml.CellStyles(new OpenXml.CellStyle { Name = "Normal", FormatId = 0U, BuiltinId = 0U }) { Count = 1U };
            return new OpenXml.Stylesheet(numberingFormats, fonts, fills, borders, styleFormats, cellFormats, cellStyles);
        }

        /// <summary>
        /// Builds a row holding one text in its first cell.
        /// </summary>
        /// <param name="rowIndex">The one-based row number.</param>
        /// <param name="text">The text.</param>
        /// <param name="style">The cell style.</param>
        /// <returns>The row.</returns>
        private static OpenXml.Row TextRow(uint rowIndex, string text, uint style)
        {
            return new OpenXml.Row(TextCell(1, rowIndex, text, style)) { RowIndex = rowIndex };
        }

        /// <summary>
        /// Builds one data row: a cell per column written as the column's kind; a null value leaves no cell.
        /// </summary>
        /// <param name="rowIndex">The one-based row number.</param>
        /// <param name="columns">The columns.</param>
        /// <param name="values">The values of the row, one per column.</param>
        /// <returns>The row.</returns>
        private static OpenXml.Row DataRow(uint rowIndex, IReadOnlyList<ExcelListColumn> columns, IReadOnlyList<object?> values)
        {
            var row = new OpenXml.Row { RowIndex = rowIndex };
            for (int column = 0; column < columns.Count && column < values.Count; column++)
            {
                object? value = values[column];
                if (value is null)
                {
                    continue;
                }

                var kind = columns[column].Kind;
                var date = kind is ExcelListValueKind.Date or ExcelListValueKind.DateTime ? ToDate(value) : null;
                double? number = kind == ExcelListValueKind.Number ? ToNumber(value) : null;
                if (date is { } day)
                {
                    row.Append(NumberCell(column + 1, rowIndex, day.ToOADate(), kind == ExcelListValueKind.Date ? DateStyle : DateTimeStyle));
                }
                else if (number is { } amount)
                {
                    row.Append(NumberCell(column + 1, rowIndex, amount, 0));
                }
                else
                {
                    row.Append(TextCell(column + 1, rowIndex, ConversionHelper.ToText(value), 0));
                }
            }

            return row;
        }

        /// <summary>
        /// Builds a text cell (an inline string).
        /// </summary>
        /// <param name="column">The one-based column number.</param>
        /// <param name="rowIndex">The one-based row number.</param>
        /// <param name="text">The text.</param>
        /// <param name="style">The cell style.</param>
        /// <returns>The cell.</returns>
        private static OpenXml.Cell TextCell(int column, uint rowIndex, string? text, uint style)
        {
            return new OpenXml.Cell(new OpenXml.InlineString(new OpenXml.Text(CellText(text))))
            {
                CellReference = $"{ExcelWorkbookHelper.ColumnLetter(column)}{rowIndex}",
                DataType = OpenXml.CellValues.InlineString,
                StyleIndex = style
            };
        }

        /// <summary>
        /// Builds a number cell (also a date, as its serial number with a date style).
        /// </summary>
        /// <param name="column">The one-based column number.</param>
        /// <param name="rowIndex">The one-based row number.</param>
        /// <param name="value">The number.</param>
        /// <param name="style">The cell style.</param>
        /// <returns>The cell.</returns>
        private static OpenXml.Cell NumberCell(int column, uint rowIndex, double value, uint style)
        {
            return new OpenXml.Cell(new OpenXml.CellValue(value))
            {
                CellReference = $"{ExcelWorkbookHelper.ColumnLetter(column)}{rowIndex}",
                DataType = OpenXml.CellValues.Number,
                StyleIndex = style
            };
        }

        /// <summary>
        /// Returns the date of a DateTime, DateOnly or DateTimeOffset value, or null for any other value (written as text).
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The date, or null.</returns>
        private static DateTime? ToDate(object value)
        {
            return value switch
            {
                DateTime date => date,
                DateOnly day => day.ToDateTime(TimeOnly.MinValue),
                DateTimeOffset moment => moment.DateTime,
                _ => null
            };
        }

        /// <summary>
        /// Returns the number of an integer or decimal value, or null for any other value (written as text).
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The number, or null.</returns>
        private static double? ToNumber(object value)
        {
            return value is byte or short or int or long or decimal or double or float ? Convert.ToDouble(value, CultureInfo.InvariantCulture) : null;
        }

        /// <summary>
        /// Builds the column widths: dates and date-times fixed, other columns from the longest of the header and the first WidthSampleRows values, between
        /// MinColumnWidth and MaxColumnWidth.
        /// </summary>
        /// <param name="definition">The exported list.</param>
        /// <returns>The column definitions of the worksheet.</returns>
        private static OpenXml.Columns ColumnWidths(ExcelListDefinition definition)
        {
            var widths = new OpenXml.Columns();
            for (int column = 0; column < definition.Columns.Count; column++)
            {
                var kind = definition.Columns[column].Kind;
                int length = definition.Columns[column].Header.Length;
                if (kind is not (ExcelListValueKind.Date or ExcelListValueKind.DateTime))
                {
                    foreach (var values in definition.Rows.Take(WidthSampleRows))
                    {
                        if (column < values.Count && values[column] is { } value)
                        {
                            length = Math.Max(length, ConversionHelper.ToText(value).Length);
                        }
                    }
                }

                int width = kind switch
                {
                    ExcelListValueKind.Date => Math.Max(DateColumnWidth, length + 2),
                    ExcelListValueKind.DateTime => Math.Max(DateTimeColumnWidth, length + 2),
                    ExcelListValueKind.Text or ExcelListValueKind.Number => Math.Clamp(length + 2, MinColumnWidth, MaxColumnWidth),
                    _ => MinColumnWidth
                };
                widths.Append(new OpenXml.Column { Min = (uint)(column + 1), Max = (uint)(column + 1), Width = width, CustomWidth = true });
            }

            return widths;
        }
    }
}
