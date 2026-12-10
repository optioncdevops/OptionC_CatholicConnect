namespace CatholicConnect.Unified.Tests.Excel
{
    /// <summary>
    /// Tests for ExcelWorkbookHelper: the template it builds (sheets, headers, hidden drop-down source) and the reading of a filled workbook against it.
    /// </summary>
    public class ExcelWorkbookHelperTests
    {
        private static readonly ExcelSheetDefinition _people = new()
        {
            Name = "People",
            DataRows = 50,
            Columns =
            [
                new ExcelColumnDefinition { Header = "First Name *" },
                new ExcelColumnDefinition { Header = "Gender *", Choices = ["Male", "Female"] },
                new ExcelColumnDefinition { Header = "Date Of Birth *", IsDate = true },
                new ExcelColumnDefinition { Header = "Password", KeepSpaces = true }
            ]
        };

        private static readonly ExcelSheetDefinition _notes = new()
        {
            Name = "Notes",
            DataRows = 20,
            Columns = [new ExcelColumnDefinition { Header = "Person Ref *" }, new ExcelColumnDefinition { Header = "Kind", Choices = ["Short", "Long"] }]
        };

        [Fact]
        public void BuildTemplate_TwoSheets_HasTheSheetsInOrderTheHeadersAndAHiddenSource()
        {
            byte[] file = ExcelWorkbookHelper.BuildTemplate([_people, _notes]);

            using var workbook = Workbook.Open(new MemoryStream(file));
            var names = workbook.Worksheets.Select(sheet => sheet.Name).ToList();
            Assert.Equal(["People", "Notes"], names.Where(name => name != ExcelWorkbookHelper.DataSourceSheetName));
            Assert.Contains(ExcelWorkbookHelper.DataSourceSheetName, names);
            Assert.Equal("First Name *", workbook.Worksheets["People"].Cells[1, 1].Value);
            Assert.Equal("Password", workbook.Worksheets["People"].Cells[1, 4].Value);
            Assert.Equal("Kind", workbook.Worksheets["Notes"].Cells[1, 2].Value);
        }

        [Fact]
        public void BuildTemplate_ListColumns_PutEveryChoiceOnTheSourceSheet()
        {
            byte[] file = ExcelWorkbookHelper.BuildTemplate([_people, _notes]);

            using var workbook = Workbook.Open(new MemoryStream(file));
            var source = workbook.Worksheets[ExcelWorkbookHelper.DataSourceSheetName];
            var texts = new List<string>();
            for (int row = 1; row <= 2; row++)
            {
                for (int column = 1; column <= 4; column++)
                {
                    texts.Add(ConversionHelper.ToText(source.Cells[row, column].Value));
                }
            }

            Assert.Contains("Male", texts);
            Assert.Contains("Female", texts);
            Assert.Contains("Short", texts);
            Assert.Contains("Long", texts);
        }

        [Fact]
        public void ReadSheets_EmptyTemplate_ReadsNoRows()
        {
            byte[] file = ExcelWorkbookHelper.BuildTemplate([_people, _notes]);

            var result = ExcelWorkbookHelper.ReadSheets(new MemoryStream(file), [_people, _notes]);

            Assert.Equal(ExcelReadStatus.Read, result.Status);
            Assert.Empty(result.Rows("People"));
            Assert.Empty(result.Rows("Notes"));
        }

        [Fact]
        public void ReadSheets_FilledTemplate_ReadsEveryFilledRowAsText()
        {
            byte[] file = Fill(ExcelWorkbookHelper.BuildTemplate([_people, _notes]), workbook =>
            {
                var people = workbook.Worksheets["People"];
                people.Cells[2, 1].Value = "  Anna ";
                people.Cells[2, 2].Value = "Female";
                people.Cells[2, 3].Value = new DateTime(1990, 5, 17, 0, 0, 0, DateTimeKind.Unspecified);
                people.Cells[2, 4].Value = " Secret#1 ";
                people.Cells[4, 1].Value = "Ben";
                people.Cells[4, 2].Value = "Unknown";
                workbook.Worksheets["Notes"].Cells[2, 1].Value = 7d;
            });

            var result = ExcelWorkbookHelper.ReadSheets(new MemoryStream(file), [_people, _notes]);

            Assert.Equal(ExcelReadStatus.Read, result.Status);
            var rows = result.Rows("People");
            Assert.Equal(2, rows.Count);
            Assert.Equal(2, rows[0].RowNumber);
            Assert.Equal("Anna", rows[0].Text("First Name *"));
            Assert.Equal("Female", rows[0].Text("Gender *"));
            Assert.Equal("1990-05-17", rows[0].Text("Date Of Birth *"));
            Assert.Equal(" Secret#1 ", rows[0].Text("Password"));
            Assert.Equal(4, rows[1].RowNumber);
            Assert.Equal("Unknown", rows[1].Text("Gender *"));
            Assert.Null(rows[1].Text("Date Of Birth *"));
            Assert.Null(rows[1].Text("No Such Column"));
            Assert.Equal("7", Assert.Single(result.Rows("Notes")).Text("Person Ref *"));
        }

        [Fact]
        public void ReadSheets_NotAWorkbook_IsRefused()
        {
            var result = ExcelWorkbookHelper.ReadSheets(new MemoryStream(Encoding.UTF8.GetBytes("First Name,Gender")), [_people]);

            Assert.Equal(ExcelReadStatus.NotAWorkbook, result.Status);
            Assert.Empty(result.Sheets);
        }

        [Fact]
        public void ReadSheets_SheetMissing_NamesTheSheet()
        {
            byte[] file = ExcelWorkbookHelper.BuildTemplate([_people]);

            var result = ExcelWorkbookHelper.ReadSheets(new MemoryStream(file), [_people, _notes]);

            Assert.Equal(ExcelReadStatus.SheetMissing, result.Status);
            Assert.Equal("Notes", result.SheetName);
        }

        [Fact]
        public void ReadSheets_HeaderChanged_NamesTheSheet()
        {
            byte[] file = Fill(ExcelWorkbookHelper.BuildTemplate([_people, _notes]), workbook => workbook.Worksheets["Notes"].Cells[1, 2].Value = "Type");

            var result = ExcelWorkbookHelper.ReadSheets(new MemoryStream(file), [_people, _notes]);

            Assert.Equal(ExcelReadStatus.HeaderMismatch, result.Status);
            Assert.Equal("Notes", result.SheetName);
        }

        [Fact]
        public void ReadSheets_MoreRowsThanTheSheetTakes_StopsWithTooManyRows()
        {
            var small = new ExcelSheetDefinition { Name = "People", DataRows = 2, Columns = _people.Columns };
            byte[] file = Fill(ExcelWorkbookHelper.BuildTemplate([small]), workbook =>
            {
                for (int row = 2; row <= 4; row++)
                {
                    workbook.Worksheets["People"].Cells[row, 1].Value = "Name";
                }
            });

            var result = ExcelWorkbookHelper.ReadSheets(new MemoryStream(file), [small]);

            Assert.Equal(ExcelReadStatus.TooManyRows, result.Status);
            Assert.Equal("People", result.SheetName);
        }

        [Fact]
        public void ReadSheets_ExcelStyleCells_DecodesSharedStringsNumbersBooleansAndDates()
        {
            byte[] file = ExcelLikeWorkbook();

            var result = ExcelWorkbookHelper.ReadSheets(new MemoryStream(file), [_people]);

            Assert.Equal(ExcelReadStatus.Read, result.Status);
            var row = Assert.Single(result.Rows("People"));
            Assert.Equal(3, row.RowNumber);
            Assert.Equal("Anna", row.Text("First Name *"));
            Assert.Equal("Yes", row.Text("Gender *"));
            Assert.Equal("1990-05-17", row.Text("Date Of Birth *"));
            Assert.Equal("1990-05-17", row.Text("Password"));
        }

        [Theory]
        [InlineData(new byte[0])]
        [InlineData(new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x00, 0x01 })]
        public void ReadSheets_EmptyOrTruncated_IsNotAWorkbook(byte[] content)
        {
            Assert.Equal(ExcelReadStatus.NotAWorkbook, ExcelWorkbookHelper.ReadSheets(new MemoryStream(content), [_people]).Status);
        }

        [Fact]
        public void ReadSheets_ZipThatIsNotAWorkbook_IsRefused()
        {
            using var buffer = new MemoryStream();
            using (var zip = new System.IO.Compression.ZipArchive(buffer, System.IO.Compression.ZipArchiveMode.Create, true))
            {
                using var writer = new StreamWriter(zip.CreateEntry("readme.txt").Open());
                writer.Write("hello");
            }

            var result = ExcelWorkbookHelper.ReadSheets(new MemoryStream(buffer.ToArray()), [_people]);

            Assert.NotEqual(ExcelReadStatus.Read, result.Status);
        }

        private static MemoryStream ZipBomb()
        {
            var buffer = new MemoryStream();
            using (var zip = new System.IO.Compression.ZipArchive(buffer, System.IO.Compression.ZipArchiveMode.Create, true))
            {
                using var part = zip.CreateEntry("xl/bomb.xml", System.IO.Compression.CompressionLevel.SmallestSize).Open();
                byte[] block = new byte[1024 * 1024];
                for (long written = 0; written <= ExcelWorkbookHelper.MaxUncompressedBytes; written += block.Length)
                {
                    part.Write(block, 0, block.Length);
                }
            }

            buffer.Position = 0;
            return buffer;
        }

        [Fact]
        public void ReadSheets_PartsLargerThanTheLimitOnceExpanded_IsNotAWorkbook()
        {
            using var bomb = ZipBomb();

            Assert.Equal(ExcelReadStatus.NotAWorkbook, ExcelWorkbookHelper.ReadSheets(bomb, [_people]).Status);
        }

        [Fact]
        public void IsWithinUncompressedLimit_Template_IsTrueAndKeepsThePosition()
        {
            using var file = new MemoryStream(ExcelWorkbookHelper.BuildTemplate([_people]));

            Assert.True(ExcelWorkbookHelper.IsWithinUncompressedLimit(file));
            Assert.Equal(0, file.Position);
        }

        [Fact]
        public void IsWithinUncompressedLimit_ZipBombOrText_IsFalse()
        {
            using var bomb = ZipBomb();
            using var text = new MemoryStream(Encoding.UTF8.GetBytes("not a zip"));

            Assert.False(ExcelWorkbookHelper.IsWithinUncompressedLimit(bomb));
            Assert.False(ExcelWorkbookHelper.IsWithinUncompressedLimit(text));
        }

        [Theory]
        [InlineData("A1", 1)]
        [InlineData("Z9", 26)]
        [InlineData("AB12", 28)]
        [InlineData("12", 0)]
        public void ColumnNumber_Reference_IsTheColumn(string reference, int expected)
        {
            Assert.Equal(expected, ExcelWorkbookHelper.ColumnNumber(reference));
        }

        [Theory]
        [InlineData("yyyy-mm-dd", true)]
        [InlineData("d-mmm", true)]
        [InlineData("[$-409]mmmm yyyy", true)]
        [InlineData("0.00", false)]
        [InlineData("h:mm:ss", false)]
        [InlineData("\"day\" 0", false)]
        [InlineData("[Red]0", false)]
        [InlineData(null, false)]
        public void IsDateFormatCode_Code_SaysWhetherItShowsADate(string? code, bool expected)
        {
            Assert.Equal(expected, ExcelWorkbookHelper.IsDateFormatCode(code));
        }

        [Theory]
        [InlineData(14u, true)]
        [InlineData(22u, true)]
        [InlineData(20u, false)]
        [InlineData(0u, false)]
        public void IsBuiltInDateFormat_Id_SaysWhetherItShowsADate(uint id, bool expected)
        {
            Assert.Equal(expected, ExcelWorkbookHelper.IsBuiltInDateFormat(id));
        }

        [Theory]
        [InlineData(1, "A")]
        [InlineData(26, "Z")]
        [InlineData(27, "AA")]
        [InlineData(52, "AZ")]
        [InlineData(703, "AAA")]
        public void ColumnLetter_Number_IsTheExcelLetters(int column, string expected)
        {
            Assert.Equal(expected, ExcelWorkbookHelper.ColumnLetter(column));
        }

        [Fact]
        public void ColumnLetter_Zero_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ExcelWorkbookHelper.ColumnLetter(0));
        }

        /// <summary>
        /// Builds a workbook the way Excel saves one: shared strings, a boolean, a number in a built-in date style and a number in a custom date style, an empty
        /// row element, and cells without references.
        /// </summary>
        /// <returns>The workbook.</returns>
        private static byte[] ExcelLikeWorkbook()
        {
            using var buffer = new MemoryStream();
            using (var document = SpreadsheetDocument.Create(buffer, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook))
            {
                var workbookPart = document.AddWorkbookPart();
                workbookPart.Workbook = new OpenXml.Workbook();
                var strings = workbookPart.AddNewPart<SharedStringTablePart>();
                strings.SharedStringTable = new OpenXml.SharedStringTable(
                    new OpenXml.SharedStringItem(new OpenXml.Text("First Name *")),
                    new OpenXml.SharedStringItem(new OpenXml.Text("Gender *")),
                    new OpenXml.SharedStringItem(new OpenXml.Text("Date Of Birth *")),
                    new OpenXml.SharedStringItem(new OpenXml.Text("Password")),
                    new OpenXml.SharedStringItem(new OpenXml.Text("Anna")));
                var styles = workbookPart.AddNewPart<WorkbookStylesPart>();
                styles.Stylesheet = new OpenXml.Stylesheet(
                    new OpenXml.NumberingFormats(new OpenXml.NumberingFormat { NumberFormatId = 164U, FormatCode = "yyyy-mm-dd" }),
                    new OpenXml.CellFormats(new OpenXml.CellFormat { NumberFormatId = 0U }, new OpenXml.CellFormat { NumberFormatId = 14U }, new OpenXml.CellFormat { NumberFormatId = 164U }));
                string serial = new DateTime(1990, 5, 17, 0, 0, 0, DateTimeKind.Unspecified).ToOADate().ToString(CultureInfo.InvariantCulture);
                var header = new OpenXml.Row { RowIndex = 1U };
                header.Append(
                    new OpenXml.Cell { CellReference = "A1", DataType = OpenXml.CellValues.SharedString, CellValue = new OpenXml.CellValue("0") },
                    new OpenXml.Cell { CellReference = "B1", DataType = OpenXml.CellValues.SharedString, CellValue = new OpenXml.CellValue("1") },
                    new OpenXml.Cell { CellReference = "C1", DataType = OpenXml.CellValues.SharedString, CellValue = new OpenXml.CellValue("2") },
                    new OpenXml.Cell { CellReference = "D1", DataType = OpenXml.CellValues.SharedString, CellValue = new OpenXml.CellValue("3") });
                var filled = new OpenXml.Row { RowIndex = 3U };
                filled.Append(
                    new OpenXml.Cell { DataType = OpenXml.CellValues.SharedString, CellValue = new OpenXml.CellValue("4") },
                    new OpenXml.Cell { DataType = OpenXml.CellValues.Boolean, CellValue = new OpenXml.CellValue("1") },
                    new OpenXml.Cell { StyleIndex = 1U, CellValue = new OpenXml.CellValue(serial) },
                    new OpenXml.Cell { StyleIndex = 2U, CellValue = new OpenXml.CellValue(serial) });
                var data = new OpenXml.SheetData(header, new OpenXml.Row { RowIndex = 2U }, filled);
                var sheetPart = workbookPart.AddNewPart<WorksheetPart>();
                sheetPart.Worksheet = new OpenXml.Worksheet(data);
                workbookPart.Workbook.AppendChild(new OpenXml.Sheets(new OpenXml.Sheet { Name = "People", SheetId = 1U, Id = workbookPart.GetIdOfPart(sheetPart) }));
            }

            return buffer.ToArray();
        }

        /// <summary>
        /// Opens a workbook, lets the test change it as a user would, and returns the saved file.
        /// </summary>
        /// <param name="file">The workbook.</param>
        /// <param name="change">The change.</param>
        /// <returns>The changed workbook.</returns>
        private static byte[] Fill(byte[] file, Action<Workbook> change)
        {
            using var workbook = Workbook.Open(new MemoryStream(file));
            change(workbook);
            using var content = workbook.ToStream();
            using var buffer = new MemoryStream();
            content.CopyTo(buffer);
            return buffer.ToArray();
        }
    }
}
