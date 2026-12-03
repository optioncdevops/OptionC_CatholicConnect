namespace CatholicConnect.Event.API.Validators.Budget
{
    /// <summary>
    /// FluentValidation validator for BudgetDTO (add and update, decision P7-3): the name (1 to 100 characters), the category (a positive identifier; whether it is of
    /// the parish is a business rule of the procedure), the estimated cost and the fund allotted (0 to 99,999,999.99 with at most two decimals) and the notes (at most
    /// 500) and the fund allotted, which cannot be more than the estimated cost (QA defect D48). The fund allotted against the expenses is a business rule of the procedure.
    /// </summary>
    public class BudgetDTOValidator: AbstractValidator<BudgetDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public BudgetDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(EventMessages.BudgetNameRequired).Must(name => name.Trim().Length <= BudgetLimits.NameMaxLength).WithMessage(EventMessages.BudgetNameRequired);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(EventMessages.OperationsCategoryRequired);
            RuleFor(input => input.EstimatedAmount).InclusiveBetween(0, BudgetLimits.AmountMax).WithMessage(EventMessages.BudgetEstimatedInvalid).PrecisionScale(18, BudgetLimits.AmountScale, true).WithMessage(EventMessages.BudgetEstimatedInvalid);
            RuleFor(input => input.FundAllotted).InclusiveBetween(0, BudgetLimits.AmountMax).WithMessage(EventMessages.BudgetAllottedInvalid).PrecisionScale(18, BudgetLimits.AmountScale, true).WithMessage(EventMessages.BudgetAllottedInvalid);
            RuleFor(input => input.FundAllotted).LessThanOrEqualTo(input => input.EstimatedAmount).WithMessage(EventMessages.BudgetAllottedOverEstimate).When(input => input.EstimatedAmount >= 0 && input.FundAllotted >= 0);
            RuleFor(input => input.Notes).MaximumLength(BudgetLimits.NotesMaxLength).WithMessage(EventMessages.OperationsNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for BudgetIdsDTO (the multi delete, decision P7-6): 1 to 100 positive identifiers, each once. Whether they are budgets of the event is
    /// decided by the procedure.
    /// </summary>
    public class BudgetIdsDTOValidator: AbstractValidator<BudgetIdsDTO>
    {
        /// <summary>
        /// Declares the rules of the delete list.
        /// </summary>
        public BudgetIdsDTOValidator()
        {
            RuleFor(input => input.Ids).Must(ids => ids.Count > 0 && ids.Count <= BudgetLimits.DeleteIdsMax && ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(EventMessages.BudgetIdsInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ExpenseDTO (add and update, decision P7-4): "Payment For" (1 to 150), the amount (0.01 to 99,999,999.99 with at most two
    /// decimals), the status (1 Pending, 2 Paid) and the payment date: a yyyy-MM-dd date for a Paid expense, none for a Pending one. Whether the date is after today
    /// in the event's time zone and the balance are business rules of the procedure.
    /// </summary>
    public class ExpenseDTOValidator: AbstractValidator<ExpenseDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public ExpenseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(EventMessages.ExpenseNameRequired).Must(name => name.Trim().Length <= BudgetLimits.ExpenseNameMaxLength).WithMessage(EventMessages.ExpenseNameRequired);
            RuleFor(input => input.Amount).InclusiveBetween(BudgetLimits.ExpenseAmountMin, BudgetLimits.AmountMax).WithMessage(EventMessages.ExpenseAmountInvalid).PrecisionScale(18, BudgetLimits.AmountScale, true).WithMessage(EventMessages.ExpenseAmountInvalid);
            RuleFor(input => input.Status).InclusiveBetween(BudgetLimits.StatusPending, BudgetLimits.StatusPaid).WithMessage(EventMessages.ExpenseStatusInvalid);
            RuleFor(input => input.PaymentDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.ExpensePaymentDateInvalid).When(input => input.Status == BudgetLimits.StatusPaid);
            RuleFor(input => input.PaymentDate).Empty().WithMessage(EventMessages.ExpensePaymentDateInvalid).When(input => input.Status == BudgetLimits.StatusPending);
        }
    }

    /// <summary>
    /// FluentValidation validator for ExpenseQueryDTO (the expense table of a budget): the event, paging, search and sort rules of EventContentQueryDTOValidator and the
    /// budget, a positive identifier.
    /// </summary>
    public class ExpenseQueryDTOValidator: AbstractValidator<ExpenseQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ExpenseQueryDTOValidator()
        {
            Include(new EventContentQueryDTOValidator());
            RuleFor(input => input.BudgetId).GreaterThan(0).WithMessage(EventMessages.ExpenseBudgetRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ExpenseAttachmentDTO (decision P7-5): a file is sent, at most 2 MB, a declared name of at most 100 characters, and a PDF, PNG or
    /// JPEG file by both its extension and its first bytes (the content type the client sends is never trusted).
    /// </summary>
    public class ExpenseAttachmentDTOValidator: AbstractValidator<ExpenseAttachmentDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public ExpenseAttachmentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.File).NotNull().WithMessage(EventMessages.ExpenseAttachmentRequired).Must(file => file is not null && file.Length > 0).WithMessage(EventMessages.ExpenseAttachmentRequired).Must(file => file is not null && file.Length <= BudgetLimits.AttachmentMaxBytes).WithMessage(EventMessages.ExpenseAttachmentTooLarge).Must(file => file is not null && file.FileName.Length <= EventLimits.FileNameMaxLength).WithMessage(EventMessages.ExpenseAttachmentNameTooLong).Must(file =>
            {
                if (file is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(file.FileName);
                Span<byte> header = stackalloc byte[EventLimits.ImageSignatureLength];
                using var stream = file.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPdf = bytes.StartsWith(BudgetLimits.PdfSignature) && string.Equals(extension, BudgetLimits.PdfExtension, StringComparison.OrdinalIgnoreCase);
                bool isPng = bytes.StartsWith(EventLimits.PngSignature) && string.Equals(extension, EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(EventLimits.JpegSignature) && (string.Equals(extension, EventLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, EventLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPdf || isPng || isJpeg;
            }).WithMessage(EventMessages.ExpenseAttachmentInvalidType);
        }
    }
}
