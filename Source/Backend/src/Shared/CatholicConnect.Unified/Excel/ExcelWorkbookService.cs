namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// BSoft.XlsxForge implementation of <see cref="IExcelWorkbookService"/>. The workbook is created and read in memory (no file, no folder); the library types never leave this class.
    /// </summary>
    public class ExcelWorkbookService: IExcelWorkbookService
    {
        /// <summary>
        /// Builds an .xlsx workbook from worksheet descriptions.
        /// </summary>
        /// <remarks>
        /// Purpose: Generate a template for a download.
        /// Request Flow: Feature service -> ExcelWorkbookService.CreateWorkbook() -> BSoft.XlsxForge Workbook.
        /// Validation Details: At least one worksheet is required.
        /// Business Logic: The first description is written into the worksheet a new workbook starts with, each next one into a worksheet added after it; text cells are written as text (a line break stays), the first row can be bold, the date columns get the date format below the first row, the widths are applied by column.
        /// Response Details: The bytes of the workbook.
        /// </remarks>
        /// <param name="sheets">The worksheets to write, in order.</param>
        /// <returns>The bytes of the workbook.</returns>
        /// <exception cref="ArgumentException">Thrown when no worksheet is given.</exception>
        public byte[] CreateWorkbook(IReadOnlyList<ExcelSheetData> sheets)
        {
            ArgumentNullException.ThrowIfNull(sheets);
            if (sheets.Count == 0)
            {
                throw new ArgumentException("At least one worksheet is required.", nameof(sheets));
            }

            using var workbook = new Workbook();
            for (int sheetIndex = 0; sheetIndex < sheets.Count; sheetIndex++)
            {
                var data = sheets[sheetIndex];
                var sheet = sheetIndex == 0 ? workbook.Worksheets[1] : workbook.Worksheets.Add(data.Name);
                sheet.Name = data.Name;
                for (int rowIndex = 0; rowIndex < data.Rows.Count; rowIndex++)
                {
                    var row = data.Rows[rowIndex];
                    for (int columnIndex = 0; columnIndex < row.Count; columnIndex++)
                    {
                        string? text = row[columnIndex];
                        if (string.IsNullOrEmpty(text))
                        {
                            continue;
                        }

                        sheet.Cells[rowIndex + 1, columnIndex + 1].Value = text;
                        if (data.BoldFirstRow && rowIndex == 0)
                        {
                            sheet.Cells[1, columnIndex + 1].Font.Bold = true;
                        }
                    }
                }

                foreach (int column in data.DateColumns)
                {
                    for (int row = 2; row <= data.DateRows + 1; row++)
                    {
                        sheet.Cells[row, column].NumberFormat = data.DateFormat;
                    }
                }

                for (int columnIndex = 0; columnIndex < data.ColumnWidths.Count; columnIndex++)
                {
                    sheet.SetColumnWidth(columnIndex + 1, data.ColumnWidths[columnIndex]);
                }
            }

            using var stream = workbook.ToStream();
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }

        /// <summary>
        /// Reads the first worksheet of an .xlsx workbook as text.
        /// </summary>
        /// <remarks>
        /// Purpose: Read an uploaded workbook for validation or import.
        /// Request Flow: Feature service -> ExcelWorkbookService.ReadFirstSheet() -> BSoft.XlsxForge Workbook.Open().
        /// Validation Details: A stream that is not a readable workbook (not a zip package, a package whose parts declare more than ExcelWorkbookHelper.MaxUncompressedBytes uncompressed, or a
        /// package without a workbook) raises InvalidDataException; the library's own exception is its inner exception.
        /// Business Logic: The used range of the worksheet gives the last row and column; the rows are read cell by cell up to the limits. A date cell is written as yyyy-MM-dd (the time is dropped), a number as its invariant text, an empty cell as null.
        /// Response Details: The rows read and whether the worksheet has more rows than the limit.
        /// </remarks>
        /// <param name="stream">A seekable stream holding the workbook.</param>
        /// <param name="maxRows">The most rows to read.</param>
        /// <param name="maxColumns">The most columns to read.</param>
        /// <returns>The content of the first worksheet.</returns>
        /// <exception cref="InvalidDataException">Thrown when the stream is not a readable .xlsx workbook.</exception>
        public ExcelSheetContent ReadFirstSheet(Stream stream, int maxRows, int maxColumns)
        {
            ArgumentNullException.ThrowIfNull(stream);
            try
            {
                if (!ExcelWorkbookHelper.IsWithinUncompressedLimit(stream))
                {
                    throw new InvalidDataException("The stream is not a zip package or is larger than the allowed uncompressed size.");
                }

                using var workbook = Workbook.Open(stream);
                var sheet = workbook.Worksheets[1];
                var content = new ExcelSheetContent { Name = sheet.Name };
                string address = sheet.UsedRange?.Address ?? string.Empty;
                if (address.Length == 0)
                {
                    return content;
                }

                string last = address[(address.LastIndexOf(':') + 1)..].Replace("$", string.Empty, StringComparison.Ordinal);
                int digitsStart = 0;
                int usedColumns = 0;
                while (digitsStart < last.Length && char.IsLetter(last[digitsStart]))
                {
                    usedColumns = (usedColumns * 26) + char.ToUpperInvariant(last[digitsStart]) - 'A' + 1;
                    digitsStart++;
                }

                int usedRows = ConversionHelper.ToInt32(last[digitsStart..]);
                int rowCount = Math.Min(usedRows, maxRows);
                int columnCount = Math.Min(usedColumns, maxColumns);
                var rows = new List<IReadOnlyList<string?>>(rowCount);
                for (int rowIndex = 1; rowIndex <= rowCount; rowIndex++)
                {
                    string?[] cells = new string?[columnCount];
                    for (int columnIndex = 1; columnIndex <= columnCount; columnIndex++)
                    {
                        object? value = sheet.Cells[rowIndex, columnIndex].Value;
                        cells[columnIndex - 1] = value switch
                        {
                            null => null,
                            DateTime date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                            string text => text,
                            _ => ConversionHelper.ToText(value)
                        };
                    }

                    rows.Add(cells);
                }

                content.Rows = rows;
                content.HasMoreRows = usedRows > maxRows;
                return content;
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or InvalidOperationException or ArgumentException or KeyNotFoundException or FormatException or System.Xml.XmlException or DocumentFormat.OpenXml.Packaging.OpenXmlPackageException)
            {
                throw new InvalidDataException("The stream is not a readable .xlsx workbook.", ex);
            }
        }
    }
}
