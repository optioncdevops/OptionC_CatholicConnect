namespace CatholicConnect.Event.API.Tests.Validators.Budget
{
    /// <summary>
    /// Tests for the budget, delete list, expense, expense query and attachment validators (decisions P7-3 to P7-6): each rule with a valid value and each failing
    /// value with its message.
    /// </summary>
    public class BudgetValidatorTests
    {
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31];
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00];

        private static BudgetDTO ValidBudget()
        {
            return new BudgetDTO { Name = "Food", CategoryId = 5, EstimatedAmount = 100m, FundAllotted = 80.5m, Notes = "Lunch" };
        }

        private static ExpenseDTO ValidExpense()
        {
            return new ExpenseDTO { Name = "Rice", Amount = 10.25m, Status = BudgetLimits.StatusPaid, PaymentDate = "2026-11-01" };
        }

        private static string[] BudgetMessages(BudgetDTO input)
        {
            return [.. new BudgetDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] ExpenseMessages(ExpenseDTO input)
        {
            return [.. new ExpenseDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] AttachmentMessages(FormFile? file)
        {
            return [.. new ExpenseAttachmentDTOValidator().Validate(new ExpenseAttachmentDTO { File = file }).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(string name, byte[] content, long? length = null)
        {
            return new FormFile(new MemoryStream(content), 0, length ?? content.Length, "file", name);
        }

        [Fact]
        public void Budget_Valid_HasNoError()
        {
            Assert.Empty(BudgetMessages(ValidBudget()));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Budget_NameMissing_FailsWithNameRequired(string name)
        {
            var input = ValidBudget();
            input.Name = name;

            Assert.Equal([EventMessages.BudgetNameRequired], BudgetMessages(input));
        }

        [Fact]
        public void Budget_NameOf101_FailsWithNameRequired()
        {
            var input = ValidBudget();
            input.Name = new string('a', BudgetLimits.NameMaxLength + 1);

            Assert.Equal([EventMessages.BudgetNameRequired], BudgetMessages(input));
        }

        [Fact]
        public void Budget_NoCategory_FailsWithCategoryRequired()
        {
            var input = ValidBudget();
            input.CategoryId = 0;

            Assert.Equal([EventMessages.OperationsCategoryRequired], BudgetMessages(input));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(100000000)]
        [InlineData(1.005)]
        public void Budget_EstimatedOutOfRangeOrThreeDecimals_FailsWithEstimatedInvalid(double amount)
        {
            var input = ValidBudget();
            input.EstimatedAmount = (decimal)amount;
            input.FundAllotted = 0m;

            Assert.Equal([EventMessages.BudgetEstimatedInvalid], BudgetMessages(input));
        }

        [Fact]
        public void Budget_AllottedNegative_FailsWithAllottedInvalid()
        {
            var input = ValidBudget();
            input.FundAllotted = -0.01m;

            Assert.Equal([EventMessages.BudgetAllottedInvalid], BudgetMessages(input));
        }

        [Fact]
        public void Budget_AllottedMoreThanEstimated_FailsWithAllottedOverEstimate()
        {
            var input = ValidBudget();
            input.EstimatedAmount = 500m;
            input.FundAllotted = 900m;

            Assert.Equal([EventMessages.BudgetAllottedOverEstimate], BudgetMessages(input));
        }

        [Fact]
        public void Budget_AllottedEqualToEstimated_IsValid()
        {
            var input = ValidBudget();
            input.EstimatedAmount = 500m;
            input.FundAllotted = 500m;

            Assert.Empty(BudgetMessages(input));
        }

        [Fact]
        public void Budget_ZeroAmountsAndTheMaximum_AreValid()
        {
            var input = ValidBudget();
            input.EstimatedAmount = BudgetLimits.AmountMax;
            input.FundAllotted = BudgetLimits.AmountMax;

            Assert.Empty(BudgetMessages(input));
        }

        [Fact]
        public void Budget_NotesOf501_FailsWithNotesTooLong()
        {
            var input = ValidBudget();
            input.Notes = new string('n', BudgetLimits.NotesMaxLength + 1);

            Assert.Equal([EventMessages.OperationsNotesTooLong], BudgetMessages(input));
        }

        [Fact]
        public void BudgetIds_OneToHundredDistinct_AreValid()
        {
            Assert.True(new BudgetIdsDTOValidator().Validate(new BudgetIdsDTO { Ids = [.. Enumerable.Range(1, 100)] }).IsValid);
        }

        [Theory]
        [InlineData(new int[0])]
        [InlineData(new[] { 4, 4 })]
        [InlineData(new[] { 0 })]
        public void BudgetIds_EmptyDuplicateOrZero_FailsWithIdsInvalid(int[] ids)
        {
            var errors = new BudgetIdsDTOValidator().Validate(new BudgetIdsDTO { Ids = [.. ids] }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([EventMessages.BudgetIdsInvalid], errors);
        }

        [Fact]
        public void BudgetIds_HundredAndOne_FailsWithIdsInvalid()
        {
            Assert.False(new BudgetIdsDTOValidator().Validate(new BudgetIdsDTO { Ids = [.. Enumerable.Range(1, 101)] }).IsValid);
        }

        [Fact]
        public void Expense_PaidWithDate_IsValid()
        {
            Assert.Empty(ExpenseMessages(ValidExpense()));
        }

        [Fact]
        public void Expense_PendingWithoutDate_IsValid()
        {
            var input = ValidExpense();
            input.Status = BudgetLimits.StatusPending;
            input.PaymentDate = null;

            Assert.Empty(ExpenseMessages(input));
        }

        [Fact]
        public void Expense_NameMissing_FailsWithNameRequired()
        {
            var input = ValidExpense();
            input.Name = string.Empty;

            Assert.Equal([EventMessages.ExpenseNameRequired], ExpenseMessages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(100000000)]
        [InlineData(0.001)]
        public void Expense_AmountOutOfRange_FailsWithAmountInvalid(double amount)
        {
            var input = ValidExpense();
            input.Amount = (decimal)amount;

            Assert.Equal([EventMessages.ExpenseAmountInvalid], ExpenseMessages(input));
        }

        [Fact]
        public void Expense_StatusThree_FailsWithStatusInvalid()
        {
            var input = ValidExpense();
            input.Status = 3;

            Assert.Equal([EventMessages.ExpenseStatusInvalid], ExpenseMessages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("01/11/2026")]
        public void Expense_PaidWithoutAValidDate_FailsWithPaymentDateInvalid(string? date)
        {
            var input = ValidExpense();
            input.PaymentDate = date;

            Assert.Equal([EventMessages.ExpensePaymentDateInvalid], ExpenseMessages(input));
        }

        [Fact]
        public void Expense_PendingWithDate_FailsWithPaymentDateInvalid()
        {
            var input = ValidExpense();
            input.Status = BudgetLimits.StatusPending;

            Assert.Equal([EventMessages.ExpensePaymentDateInvalid], ExpenseMessages(input));
        }

        [Fact]
        public void ExpenseQuery_NoBudget_FailsWithBudgetRequired()
        {
            var errors = new ExpenseQueryDTOValidator().Validate(new ExpenseQueryDTO { EventId = 3 }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([EventMessages.ExpenseBudgetRequired], errors);
        }

        [Fact]
        public void ExpenseQuery_EventAndBudget_IsValid()
        {
            Assert.True(new ExpenseQueryDTOValidator().Validate(new ExpenseQueryDTO { EventId = 3, BudgetId = 4 }).IsValid);
        }

        [Fact]
        public void Attachment_PdfPngAndJpeg_AreValid()
        {
            Assert.Empty(AttachmentMessages(File("r.pdf", _pdf)));
            Assert.Empty(AttachmentMessages(File("r.PNG", _png)));
            Assert.Empty(AttachmentMessages(File("r.jpeg", _jpeg)));
        }

        [Fact]
        public void Attachment_NoFile_FailsWithAttachmentRequired()
        {
            Assert.Equal([EventMessages.ExpenseAttachmentRequired], AttachmentMessages(null));
        }

        [Fact]
        public void Attachment_Over2Mb_FailsWithTooLarge()
        {
            Assert.Equal([EventMessages.ExpenseAttachmentTooLarge], AttachmentMessages(File("r.pdf", _pdf, BudgetLimits.AttachmentMaxBytes + 1)));
        }

        [Fact]
        public void Attachment_NameOf101_FailsWithNameTooLong()
        {
            Assert.Equal([EventMessages.ExpenseAttachmentNameTooLong], AttachmentMessages(File(new string('a', 97) + ".pdf", _pdf)));
        }

        [Theory]
        [InlineData("r.pdf", true)]
        [InlineData("r.exe", false)]
        public void Attachment_WrongContentOrExtension_FailsWithInvalidType(string name, bool pngContent)
        {
            Assert.Equal([EventMessages.ExpenseAttachmentInvalidType], AttachmentMessages(File(name, pngContent ? _png : _pdf)));
        }
    }
}
