namespace CatholicConnect.Unified.Tests.Excel
{
    /// <summary>
    /// Tests for ExcelListWriter: the layout of an exported list (title lines, header, rows, footer), the typed cells, the cleaned texts and names, and the
    /// time it takes for the largest export a report allows.
    /// </summary>
    public class ExcelListWriterTests
    {
        private static readonly ExcelListColumn[] _columns =
        [
            new ExcelListColumn { Header = "Name" },
            new ExcelListColumn { Header = "Date Of Birth", Kind = ExcelListValueKind.Date },
            new ExcelListColumn { Header = "Members", Kind = ExcelListValueKind.Number },
            new ExcelListColumn { Header = "Added On", Kind = ExcelListValueKind.DateTime }
        ];

        /// <summary>
        /// Reads the cells of the first worksheet of a file as (reference, cell) pairs.
        /// </summary>
        /// <param name="file">The .xlsx file.</param>
        /// <returns>The cells by reference, and the worksheet name.</returns>
        public static (Dictionary<string, OpenXml.Cell> Cells, string SheetName) ReadCells(byte[] file)
        {
            using var document = SpreadsheetDocument.Open(new MemoryStream(file), false);
            var workbookPart = document.WorkbookPart!;
            var sheet = workbookPart.Workbook!.Sheets!.Elements<OpenXml.Sheet>().Single();
            var part = (WorksheetPart)workbookPart.GetPartById(sheet.Id!.Value!);
            var cells = part.Worksheet!.Descendants<OpenXml.Cell>().ToDictionary(cell => cell.CellReference!.Value!, cell => (OpenXml.Cell)cell.CloneNode(true));
            return (cells, sheet.Name!.Value!);
        }

        /// <summary>
        /// Returns the text of an inline-string cell.
        /// </summary>
        /// <param name="cell">The cell.</param>
        /// <returns>The text.</returns>
        public static string Text(OpenXml.Cell cell)
        {
            ArgumentNullException.ThrowIfNull(cell);
            return cell.InlineString?.InnerText ?? string.Empty;
        }

        [Fact]
        public void Build_TitleHeaderRowsAndFooter_AreLaidOutInOrder()
        {
            byte[] file = ExcelListWriter.Build(new ExcelListDefinition
            {
                SheetName = "Birthdays",
                TitleLines = ["Saint Mary Parish", null, "Birthday Report", "From 2026-01-01 To 2026-12-31"],
                Columns = _columns,
                Rows = [["Doe, Jane", new DateTime(1990, 5, 1), 4, new DateTime(2026, 11, 14, 10, 30, 0)], ["Roe, John", null, 2, null]],
                FooterLine = "Printed On 2026-11-14 10:30 By Admin"
            });

            var (cells, sheetName) = ReadCells(file);
            Assert.Equal("Birthdays", sheetName);
            Assert.Equal("Saint Mary Parish", Text(cells["A1"]));
            Assert.Equal(ExcelListWriter.TitleStyle, cells["A1"].StyleIndex!.Value);
            Assert.Equal("Birthday Report", Text(cells["A2"]));
            Assert.Equal("From 2026-01-01 To 2026-12-31", Text(cells["A3"]));
            Assert.Equal("Name", Text(cells["A5"]));
            Assert.Equal("Added On", Text(cells["D5"]));
            Assert.Equal(ExcelListWriter.HeaderStyle, cells["B5"].StyleIndex!.Value);
            Assert.Equal("Doe, Jane", Text(cells["A6"]));
            Assert.Equal("Roe, John", Text(cells["A7"]));
            Assert.False(cells.ContainsKey("B7"));
            Assert.Equal("Printed On 2026-11-14 10:30 By Admin", Text(cells["A9"]));
        }

        [Fact]
        public void Build_DatesAndNumbers_AreTypedCells()
        {
            byte[] file = ExcelListWriter.Build(new ExcelListDefinition
            {
                Columns = _columns,
                Rows = [["Doe, Jane", new DateOnly(1990, 5, 1), 4.5m, new DateTime(2026, 11, 14, 10, 30, 0)]]
            });

            var (cells, _) = ReadCells(file);
            Assert.Equal(OpenXml.CellValues.Number, cells["B2"].DataType!.Value);
            Assert.Equal(ExcelListWriter.DateStyle, cells["B2"].StyleIndex!.Value);
            Assert.Equal(new DateTime(1990, 5, 1), DateTime.FromOADate(double.Parse(cells["B2"].CellValue!.Text, CultureInfo.InvariantCulture)));
            Assert.Equal(4.5D, double.Parse(cells["C2"].CellValue!.Text, CultureInfo.InvariantCulture));
            Assert.Equal(ExcelListWriter.DateTimeStyle, cells["D2"].StyleIndex!.Value);
        }

        [Fact]
        public void Build_FormulaLikeAndControlCharacters_AreWrittenAsCleanText()
        {
            byte[] file = ExcelListWriter.Build(new ExcelListDefinition
            {
                Columns = [new ExcelListColumn { Header = "Notes" }],
                Rows = [["=SUM(A1:A9)"], ["Line\u0001One\nTwo"]]
            });

            var (cells, _) = ReadCells(file);
            Assert.Equal(OpenXml.CellValues.InlineString, cells["A2"].DataType!.Value);
            Assert.Null(cells["A2"].CellFormula);
            Assert.Equal("=SUM(A1:A9)", Text(cells["A2"]));
            Assert.Equal("LineOne\nTwo", Text(cells["A3"]));
        }

        [Fact]
        public void Build_ValueOfAnotherKind_IsWrittenAsText()
        {
            byte[] file = ExcelListWriter.Build(new ExcelListDefinition
            {
                Columns = [new ExcelListColumn { Header = "Date", Kind = ExcelListValueKind.Date }, new ExcelListColumn { Header = "Count", Kind = ExcelListValueKind.Number }],
                Rows = [["Not A Date", "Not A Number"]]
            });

            var (cells, _) = ReadCells(file);
            Assert.Equal("Not A Date", Text(cells["A2"]));
            Assert.Equal("Not A Number", Text(cells["B2"]));
        }

        [Theory]
        [InlineData("Report: 2026/11", "Report  2026 11")]
        [InlineData("   ", ExcelListWriter.DefaultSheetName)]
        [InlineData(null, ExcelListWriter.DefaultSheetName)]
        [InlineData("A Very Long Report Name That Goes On And On", "A Very Long Report Name That Go")]
        public void SheetName_IsCleanedAndCut(string? asked, string expected)
        {
            Assert.Equal(expected, ExcelListWriter.SheetName(asked));
        }

        [Fact]
        public void CellText_LongText_IsCutToTheExcelLimit()
        {
            Assert.Equal(ExcelListWriter.MaxCellTextLength, ExcelListWriter.CellText(new string('x', ExcelListWriter.MaxCellTextLength + 10)).Length);
            Assert.Equal(string.Empty, ExcelListWriter.CellText(null));
        }

        [Fact]
        public void Build_TheLargestExport_OpensAndIsFast()
        {
            const int rows = 20_000;
            var data = new List<IReadOnlyList<object?>>(rows);
            for (int row = 0; row < rows; row++)
            {
                data.Add([$"Member {row}", new DateTime(1950, 1, 1).AddDays(row), row, "Text", "Text", "Text", "Text", "Text", "Text", "Text"]);
            }

            ExcelListColumn[] columns = [.. _columns.Take(3), .. Enumerable.Range(1, 7).Select(index => new ExcelListColumn { Header = $"Column {index}" })];
            var watch = System.Diagnostics.Stopwatch.StartNew();
            byte[] file = ExcelListWriter.Build(new ExcelListDefinition { TitleLines = ["Parish", "Report"], Columns = columns, Rows = data });
            watch.Stop();

            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), $"Took {watch.Elapsed}.");
            var (cells, _) = ReadCells(file);
            Assert.Equal($"Member {rows - 1}", Text(cells[$"A{rows + 4}"]));
        }

        [Fact]
        public void Build_TheFile_OpensInXlsxForge()
        {
            byte[] file = ExcelListWriter.Build(new ExcelListDefinition { TitleLines = ["Parish"], Columns = _columns, Rows = [["Doe, Jane", new DateTime(1990, 5, 1), 4, null]] });

            using var workbook = Workbook.Open(new MemoryStream(file));
            Assert.Equal("Parish", workbook.Worksheets[1].Cells[1, 1].Value);
            Assert.Equal("Doe, Jane", workbook.Worksheets[1].Cells[4, 1].Value);
        }
    }
}
