namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the budgets and expenses (decisions P7-3 to P7-6), shared by the validators and the repository; they equal the column sizes of script 098.
    /// </summary>
    public static class BudgetLimits
    {
        /// <summary>The longest budget name (Event.Budget.Name).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The largest estimated cost, fund allotted or expense amount (decimal(18,2) with CK 0 to 99,999,999.99).</summary>
        public const decimal AmountMax = 99999999.99m;

        /// <summary>The smallest expense amount.</summary>
        public const decimal ExpenseAmountMin = 0.01m;

        /// <summary>The number of decimals of an amount.</summary>
        public const int AmountScale = 2;

        /// <summary>The longest notes of a budget.</summary>
        public const int NotesMaxLength = 500;

        /// <summary>The most budgets deleted in one call.</summary>
        public const int DeleteIdsMax = 100;

        /// <summary>The longest "Payment For" text of an expense (Event.Expense.Name).</summary>
        public const int ExpenseNameMaxLength = 150;

        /// <summary>The status of a pending expense.</summary>
        public const int StatusPending = 1;

        /// <summary>The status of a paid expense.</summary>
        public const int StatusPaid = 2;

        /// <summary>The largest expense attachment in bytes (2 MB).</summary>
        public const long AttachmentMaxBytes = 2 * 1024 * 1024;

        /// <summary>The extension of a PDF attachment.</summary>
        public const string PdfExtension = ".pdf";

        /// <summary>The media type of a PDF attachment.</summary>
        public const string PdfContentType = "application/pdf";

        /// <summary>The first bytes of a PDF file (%PDF).</summary>
        public static readonly byte[] PdfSignature = [0x25, 0x50, 0x44, 0x46];
    }
}
