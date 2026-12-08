namespace CatholicConnect.Unified.Tests.Excel
{
    /// <summary>
    /// Tests for <see cref="ExcelWorkbookService"/>: a workbook built in memory reads back cell for cell, a real Excel date style becomes yyyy-MM-dd, and input that is not a workbook is refused with InvalidDataException.
    /// </summary>
    public class ExcelWorkbookServiceTests
    {
        private readonly ExcelWorkbookService _service = new();

        /// <summary>
        /// Builds the smallest .xlsx package by hand, with one worksheet holding the given sheetData XML and the built-in date styles 14 (m/d/yyyy) and 15 (d-mmm-yy), the way Excel stores a date.
        /// </summary>
        /// <param name="sheetData">The XML of the rows, placed inside the sheetData element.</param>
        /// <returns>The bytes of the package.</returns>
        private static byte[] BuildPackage(string sheetData)
        {
            using var memory = new MemoryStream();
            using (var zip = new System.IO.Compression.ZipArchive(memory, System.IO.Compression.ZipArchiveMode.Create, true))
            {
                void Add(string name, string content)
                {
                    var entry = zip.CreateEntry(name);
                    using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
                    writer.Write(content);
                }

                const string header = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>";
                Add("[Content_Types].xml", header + "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/><Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/></Types>");
                Add("_rels/.rels", header + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
                Add("xl/workbook.xml", header + "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Reading\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
                Add("xl/_rels/workbook.xml.rels", header + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/><Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");
                Add("xl/styles.xml", header + "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><fonts count=\"1\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts><fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills><borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders><cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs><cellXfs count=\"3\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/><xf numFmtId=\"14\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/><xf numFmtId=\"15\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/></cellXfs></styleSheet>");
                Add("xl/worksheets/sheet1.xml", header + "<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>" + sheetData + "</sheetData></worksheet>");
            }

            return memory.ToArray();
        }

        [Fact]
        public void CreateWorkbook_TwoSheets_ReturnsAZipPackageThatReadsBack()
        {
            var sheets = new List<ExcelSheetData>
            {
                new() { Name = "Reading", Rows = [["Date *", "Title *"], ["2095-03-04", "A Title"]], BoldFirstRow = true },
                new() { Name = "Instructions", Rows = [["Fill the first sheet."]] }
            };

            byte[] bytes = _service.CreateWorkbook(sheets);
            var content = _service.ReadFirstSheet(new MemoryStream(bytes), 10, 10);

            Assert.Equal((byte)'P', bytes[0]);
            Assert.Equal((byte)'K', bytes[1]);
            Assert.Equal("Reading", content.Name);
            Assert.Equal(2, content.Rows.Count);
            Assert.Equal("Date *", content.Rows[0][0]);
            Assert.Equal("Title *", content.Rows[0][1]);
            Assert.Equal("2095-03-04", content.Rows[1][0]);
            Assert.Equal("A Title", content.Rows[1][1]);
            Assert.False(content.HasMoreRows);
        }

        [Fact]
        public void CreateWorkbook_LineBreaksAndUnicode_AreKeptExactly()
        {
            string text = "First line\nSecond line\r\nThird Ωдא 日本😀";

            byte[] bytes = _service.CreateWorkbook([new ExcelSheetData { Name = "Reading", Rows = [[text]] }]);
            var content = _service.ReadFirstSheet(new MemoryStream(bytes), 10, 10);

            Assert.Equal(text.Replace("\r\n", "\n", StringComparison.Ordinal), content.Rows[0][0]?.Replace("\r\n", "\n", StringComparison.Ordinal));
        }

        [Fact]
        public void CreateWorkbook_EmptyAndNullCells_ReadBackAsNull()
        {
            byte[] bytes = _service.CreateWorkbook([new ExcelSheetData { Name = "Reading", Rows = [["A", null, "C"], [null, "", "z"]] }]);

            var content = _service.ReadFirstSheet(new MemoryStream(bytes), 10, 10);

            Assert.Equal(3, content.Rows[0].Count);
            Assert.Null(content.Rows[0][1]);
            Assert.Null(content.Rows[1][0]);
            Assert.Null(content.Rows[1][1]);
            Assert.Equal("z", content.Rows[1][2]);
        }

        [Fact]
        public void CreateWorkbook_DateColumn_GetsTheDateFormatBelowTheHeader()
        {
            byte[] bytes = _service.CreateWorkbook([new ExcelSheetData { Name = "Reading", Rows = [["Date *", "Title *"]], BoldFirstRow = true, DateColumns = [1], DateRows = 5, ColumnWidths = [14, 40] }]);

            var content = _service.ReadFirstSheet(new MemoryStream(bytes), 100, 10);

            Assert.Equal(6, content.Rows.Count);
            Assert.Equal("Date *", content.Rows[0][0]);
            Assert.All(content.Rows.Skip(1), row => Assert.Null(row[0]));
        }

        [Fact]
        public void CreateWorkbook_NoSheet_Throws()
        {
            Assert.Throws<ArgumentException>(() => _service.CreateWorkbook([]));
        }

        [Fact]
        public void ReadFirstSheet_BuiltInExcelDateStyles_BecomeIsoDates()
        {
            byte[] package = BuildPackage("<row r=\"1\"><c r=\"A1\" t=\"inlineStr\"><is><t>Date *</t></is></c></row><row r=\"2\"><c r=\"A2\" s=\"1\"><v>45000</v></c></row><row r=\"3\"><c r=\"A3\" s=\"2\"><v>45001</v></c></row>");

            var content = _service.ReadFirstSheet(new MemoryStream(package), 10, 10);

            Assert.Equal("2023-03-15", content.Rows[1][0]);
            Assert.Equal("2023-03-16", content.Rows[2][0]);
        }

        [Fact]
        public void ReadFirstSheet_NumberWithoutDateStyleAndLogicalValue_AreInvariantText()
        {
            byte[] package = BuildPackage("<row r=\"1\"><c r=\"A1\"><v>45002</v></c><c r=\"B1\"><v>1.5</v></c><c r=\"C1\" t=\"b\"><v>1</v></c></row>");

            var content = _service.ReadFirstSheet(new MemoryStream(package), 10, 10);

            Assert.Equal("45002", content.Rows[0][0]);
            Assert.Equal("1.5", content.Rows[0][1]);
            Assert.Equal("True", content.Rows[0][2]);
        }

        [Fact]
        public void ReadFirstSheet_MoreRowsThanTheLimit_ReadsTheLimitAndSaysThereIsMore()
        {
            var rows = Enumerable.Range(1, 12).Select(index => (IReadOnlyList<string?>)[index.ToString(CultureInfo.InvariantCulture)]).ToList();
            byte[] bytes = _service.CreateWorkbook([new ExcelSheetData { Name = "Reading", Rows = rows }]);

            var content = _service.ReadFirstSheet(new MemoryStream(bytes), 5, 10);

            Assert.Equal(5, content.Rows.Count);
            Assert.True(content.HasMoreRows);
        }

        [Fact]
        public void ReadFirstSheet_MoreColumnsThanTheLimit_ReadsOnlyTheLimit()
        {
            byte[] bytes = _service.CreateWorkbook([new ExcelSheetData { Name = "Reading", Rows = [["a", "b", "c", "d"]] }]);

            var content = _service.ReadFirstSheet(new MemoryStream(bytes), 5, 2);

            Assert.Equal(2, content.Rows[0].Count);
        }

        [Fact]
        public void ReadFirstSheet_EmptyWorksheet_ReturnsNoRows()
        {
            byte[] bytes = _service.CreateWorkbook([new ExcelSheetData { Name = "Reading" }]);

            var content = _service.ReadFirstSheet(new MemoryStream(bytes), 5, 5);

            Assert.Empty(content.Rows);
            Assert.False(content.HasMoreRows);
        }

        [Fact]
        public void ReadFirstSheet_TextThatIsNotAZipPackage_ThrowsInvalidData()
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes("this is not a workbook"));

            Assert.Throws<InvalidDataException>(() => _service.ReadFirstSheet(stream, 5, 5));
        }

        [Fact]
        public void ReadFirstSheet_ZipPackageWithoutAWorkbook_ThrowsInvalidData()
        {
            using var memory = new MemoryStream();
            using (var zip = new System.IO.Compression.ZipArchive(memory, System.IO.Compression.ZipArchiveMode.Create, true))
            {
                var entry = zip.CreateEntry("readme.txt");
                using var writer = new StreamWriter(entry.Open());
                writer.Write("not a workbook");
            }

            memory.Position = 0;

            Assert.Throws<InvalidDataException>(() => _service.ReadFirstSheet(memory, 5, 5));
        }

        [Fact]
        public void ReadFirstSheet_PartsLargerThanTheLimitOnceExpanded_ThrowsInvalidData()
        {
            using var memory = new MemoryStream();
            using (var zip = new System.IO.Compression.ZipArchive(memory, System.IO.Compression.ZipArchiveMode.Create, true))
            {
                var entry = zip.CreateEntry("xl/bomb.xml", System.IO.Compression.CompressionLevel.SmallestSize);
                using var part = entry.Open();
                byte[] block = new byte[1024 * 1024];
                for (long written = 0; written <= ExcelWorkbookHelper.MaxUncompressedBytes; written += block.Length)
                {
                    part.Write(block, 0, block.Length);
                }
            }

            memory.Position = 0;

            var error = Assert.Throws<InvalidDataException>(() => _service.ReadFirstSheet(memory, 5, 5));
            Assert.Contains("uncompressed size", error.InnerException?.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void ReadFirstSheet_WorkbookUnderTheLimit_RestoresThePositionAndReads()
        {
            byte[] bytes = _service.CreateWorkbook([new ExcelSheetData { Name = "Sheet", Rows = [["A"]] }]);
            using var memory = new MemoryStream(bytes);

            var content = _service.ReadFirstSheet(memory, 5, 5);

            Assert.Equal("A", Assert.Single(content.Rows)[0]);
        }

        [Fact]
        public void ReadFirstSheet_NullStream_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _service.ReadFirstSheet(null!, 5, 5));
        }

        [Fact]
        public void AddExcelWorkbookSetup_RegistersTheService()
        {
            var services = new ServiceCollection();

            services.AddExcelWorkbookSetup();

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            Assert.IsType<ExcelWorkbookService>(scope.ServiceProvider.GetRequiredService<IExcelWorkbookService>());
        }
    }
}
