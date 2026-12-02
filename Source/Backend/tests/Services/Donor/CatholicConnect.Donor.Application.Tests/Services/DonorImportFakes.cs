namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IDonorImportRepository: answers the configured statuses, counts and outcomes, records the inputs, or throws.
    /// </summary>
    public sealed class FakeDonorImportRepository: IDonorImportRepository
    {
        /// <summary>Gets the status answered per e-mail (any other e-mail is New).</summary>
        public Dictionary<string, int> Statuses { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Gets or sets the outcome of Revert.</summary>
        public int RevertOutcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the e-mails of the last status check.</summary>
        public List<string> CheckedEmails { get; } = [];

        /// <summary>Gets the rows of the last commit, or null when Commit was not called.</summary>
        public List<DonorImportRecord>? Committed { get; private set; }

        /// <summary>Gets the last query of the revert list.</summary>
        public DonorImportQueryDTO? LastQuery { get; private set; }

        /// <summary>Answers the configured statuses.</summary>
        /// <param name="emails">The e-mails.</param>
        /// <returns>The statuses.</returns>
        public Task<List<DonorImportEmailStatusResult>> GetEmailStatusesAsync(IReadOnlyCollection<string> emails)
        {
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            CheckedEmails.Clear();
            CheckedEmails.AddRange(emails);
            return Task.FromResult(emails.Select(email => new DonorImportEmailStatusResult { Email = email, Status = Statuses.TryGetValue(email, out int status) ? status : (int)DonorImportEmailStatus.New }).ToList());
        }

        /// <summary>Answers a page of one row.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<DonorImportRevertItemResult>> GetRevertListAsync(DonorImportQueryDTO query)
        {
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<DonorImportRevertItemResult> { Items = [new DonorImportRevertItemResult { UserId = 5, Name = "Doe, Jane", Email = "jane@example.test" }], TotalCount = 1 });
        }

        /// <summary>Records the rows and answers counts.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The counts.</returns>
        public Task<DonorImportCommitResult> CommitAsync(IReadOnlyList<DonorImportRecord> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            Committed = [.. rows];
            return Task.FromResult(new DonorImportCommitResult { Outcome = 1, CreatedCount = rows.Count, JoinedCount = 0, SkippedCount = 0 });
        }

        /// <summary>Answers the configured outcome.</summary>
        /// <returns>The outcome.</returns>
        public Task<DonorImportRevertResult> RevertAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new DonorImportRevertResult { Outcome = RevertOutcome, RevertedCount = RevertOutcome == 1 ? 3 : 0 });
        }
    }

    /// <summary>
    /// Builds import workbooks in memory with BSoft.XlsxForge (the package behind IExcelWorkbookService), so the tests read real .xlsx files.
    /// </summary>
    public static class ImportWorkbooks
    {
        /// <summary>The 20 headers of the template.</summary>
        public static object?[] Header => [.. DonorImportLimits.Headers];

        /// <summary>A valid data row as text cells.</summary>
        /// <param name="email">The e-mail.</param>
        /// <returns>The cells.</returns>
        public static object?[] Row(string email = "jane.doe@e2e.catholicconnect.local")
        {
            return ["Jane", "Doe", "F", email, "01/02/1990", "(555) 123-4567", "", "1 Main St", "", "Albany", "ny", "12207", "", "", "", "", "", "", "", ""];
        }

        /// <summary>Writes the rows (row 1 first) into the first worksheet; a DateTime cell gets a date format, so Excel stores a real date.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The workbook bytes.</returns>
        public static byte[] Build(IEnumerable<object?[]> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            using var workbook = new BSoft.XlsxForge.WorkbookObjectModel.Workbook();
            var sheet = workbook.Worksheets[1];
            int rowIndex = 1;
            foreach (object?[] row in rows)
            {
                for (int column = 0; column < row.Length; column++)
                {
                    switch (row[column])
                    {
                        case null:
                        case "":
                            break;
                        case DateTime date:
                            sheet.Cells[rowIndex, column + 1].Value = date;
                            sheet.Cells[rowIndex, column + 1].NumberFormat = "mm/dd/yyyy";
                            break;
                        default:
                            sheet.Cells[rowIndex, column + 1].Value = row[column];
                            break;
                    }
                }

                rowIndex++;
            }

            using var stream = workbook.ToStream();
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }

        /// <summary>An uploaded file holding the bytes.</summary>
        /// <param name="content">The bytes.</param>
        /// <param name="name">The client file name.</param>
        /// <returns>The file.</returns>
        public static IFormFile File(byte[] content, string name = "donors.xlsx")
        {
            ArgumentNullException.ThrowIfNull(content);
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }
    }
}
