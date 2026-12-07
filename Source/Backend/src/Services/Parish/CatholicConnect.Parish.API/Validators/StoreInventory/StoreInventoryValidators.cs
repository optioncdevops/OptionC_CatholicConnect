namespace CatholicConnect.Parish.API.Validators.StoreInventory
{
    /// <summary>
    /// FluentValidation validator for StoreStockBaseDTO: the shared rules of every single stock posting (a positive item, a reference and notes within their columns and a
    /// submission key of letters, digits, hyphens and underscores). Included by the validators of the three postings.
    /// </summary>
    public class StoreStockBaseDTOValidator: AbstractValidator<StoreStockBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the stock postings.
        /// </summary>
        public StoreStockBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
            RuleFor(input => input.Reference).MaximumLength(StoreLimits.StockReferenceMaxLength).WithMessage(ParishMessages.StoreReferenceTooLong);
            RuleFor(input => input.Notes).MaximumLength(StoreLimits.StockNotesMaxLength).WithMessage(ParishMessages.StoreStockNotesTooLong);
            RuleFor(input => input.IdempotencyKey).Must(key => key is not null && key.Length > 0 && key.Length <= StoreLimits.IdempotencyKeyMaxLength && key.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')).WithMessage(ParishMessages.StoreIdempotencyKeyInvalid).When(input => input.IdempotencyKey is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreStockInDTO: the shared posting rules, a quantity 1 to 99,999 and a source of 1 (Purchase) or 2 (Donation).
    /// </summary>
    public class StoreStockInDTOValidator: AbstractValidator<StoreStockInDTO>
    {
        /// <summary>
        /// Declares the rules of the Stock In form.
        /// </summary>
        public StoreStockInDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreStockBaseDTOValidator());
            RuleFor(input => input.Quantity).InclusiveBetween(1, StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreStockQuantityInvalid);
            RuleFor(input => input.SourceType).InclusiveBetween(StoreLimits.SourcePurchase, StoreLimits.SourceDonation).WithMessage(ParishMessages.StoreSourceInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreBulkStockInDTO: one to 200 different items, each with a quantity 1 to 99,999, a source of 1 or 2, notes and reference within their columns and a valid key.
    /// </summary>
    public class StoreBulkStockInDTOValidator: AbstractValidator<StoreBulkStockInDTO>
    {
        /// <summary>
        /// Declares the rules of the Stock In grid.
        /// </summary>
        public StoreBulkStockInDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Rows).NotEmpty().WithMessage(ParishMessages.StoreAdjustmentRowsInvalid)
                .Must(rows => rows.Count <= StoreLimits.AdjustmentRowsMax && rows.Select(row => row.ItemId).Distinct().Count() == rows.Count).WithMessage(ParishMessages.StoreAdjustmentRowsInvalid);
            RuleForEach(input => input.Rows).ChildRules(row =>
            {
                row.RuleFor(item => item.ItemId).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
                row.RuleFor(item => item.Quantity).InclusiveBetween(1, StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreStockQuantityInvalid);
            });
            RuleFor(input => input.SourceType).InclusiveBetween(StoreLimits.SourcePurchase, StoreLimits.SourceDonation).WithMessage(ParishMessages.StoreSourceInvalid);
            RuleFor(input => input.Reference).MaximumLength(StoreLimits.StockReferenceMaxLength).WithMessage(ParishMessages.StoreReferenceTooLong);
            RuleFor(input => input.Notes).MaximumLength(StoreLimits.StockNotesMaxLength).WithMessage(ParishMessages.StoreStockNotesTooLong);
            RuleFor(input => input.IdempotencyKey).Must(key => key is not null && key.Length > 0 && key.Length <= StoreLimits.BulkIdempotencyKeyMaxLength && key.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')).WithMessage(ParishMessages.StoreIdempotencyKeyInvalid).When(input => input.IdempotencyKey is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreStockOutDTO: the shared posting rules, a quantity 1 to 99,999 and a reason code 1 to 4.
    /// </summary>
    public class StoreStockOutDTOValidator: AbstractValidator<StoreStockOutDTO>
    {
        /// <summary>
        /// Declares the rules of the Stock Out form.
        /// </summary>
        public StoreStockOutDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreStockBaseDTOValidator());
            RuleFor(input => input.Quantity).InclusiveBetween(1, StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreStockQuantityInvalid);
            RuleFor(input => input.ReasonCode).InclusiveBetween(StoreLimits.ReasonDamage, StoreLimits.ReasonFreeDistribution).WithMessage(ParishMessages.StoreReasonCodeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreAdjustmentDTO: the shared posting rules, a counted quantity 0 to 99,999 and a required reason within its column.
    /// </summary>
    public class StoreAdjustmentDTOValidator: AbstractValidator<StoreAdjustmentDTO>
    {
        /// <summary>
        /// Declares the rules of the Adjustment form.
        /// </summary>
        public StoreAdjustmentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreStockBaseDTOValidator());
            RuleFor(input => input.CountedQuantity).InclusiveBetween(0, StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreCountedQuantityInvalid);
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.StoreReasonRequired).MaximumLength(StoreLimits.StockReasonMaxLength).WithMessage(ParishMessages.StoreStockReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreBulkAdjustmentDTO: one to 200 different positive items, each counted quantity 0 to 99,999, every row with a reason of its own or
    /// the reason of the batch, the reasons within their column and a valid submission key.
    /// </summary>
    public class StoreBulkAdjustmentDTOValidator: AbstractValidator<StoreBulkAdjustmentDTO>
    {
        /// <summary>
        /// Declares the rules of the bulk adjustment grid.
        /// </summary>
        public StoreBulkAdjustmentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Rows).NotEmpty().WithMessage(ParishMessages.StoreAdjustmentRowsInvalid)
                .Must(rows => rows.Count <= StoreLimits.AdjustmentRowsMax && rows.Select(row => row.ItemId).Distinct().Count() == rows.Count).WithMessage(ParishMessages.StoreAdjustmentRowsInvalid);
            RuleForEach(input => input.Rows).ChildRules(row =>
            {
                row.RuleFor(item => item.ItemId).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
                row.RuleFor(item => item.CountedQuantity).InclusiveBetween(0, StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreCountedQuantityInvalid);
                row.RuleFor(item => item.Reason).MaximumLength(StoreLimits.StockReasonMaxLength).WithMessage(ParishMessages.StoreStockReasonTooLong);
            });
            RuleFor(input => input.Reason).MaximumLength(StoreLimits.StockReasonMaxLength).WithMessage(ParishMessages.StoreStockReasonTooLong);
            RuleFor(input => input).Must(input => !string.IsNullOrWhiteSpace(input.Reason) || input.Rows.All(row => !string.IsNullOrWhiteSpace(row.Reason))).WithMessage(ParishMessages.StoreReasonRequired);
            RuleFor(input => input.IdempotencyKey).Must(key => key is not null && key.Length > 0 && key.Length <= StoreLimits.BulkIdempotencyKeyMaxLength && key.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')).WithMessage(ParishMessages.StoreIdempotencyKeyInvalid).When(input => input.IdempotencyKey is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreReversalDTO: a positive movement, a required reason within its column and a valid submission key.
    /// </summary>
    public class StoreReversalDTOValidator: AbstractValidator<StoreReversalDTO>
    {
        /// <summary>
        /// Declares the rules of the Reverse action.
        /// </summary>
        public StoreReversalDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.MovementId).GreaterThan(0).WithMessage(ParishMessages.StoreMovementInvalid);
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.StoreReasonRequired).MaximumLength(StoreLimits.StockReasonMaxLength).WithMessage(ParishMessages.StoreStockReasonTooLong);
            RuleFor(input => input.IdempotencyKey).Must(key => key is not null && key.Length > 0 && key.Length <= StoreLimits.IdempotencyKeyMaxLength && key.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')).WithMessage(ParishMessages.StoreIdempotencyKeyInvalid).When(input => input.IdempotencyKey is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreStockBalanceQueryDTO: the shared paging, search and sort rules, the sort whitelist (name, code, category, quantity) and the
    /// filters (a category, an availability 1 to 3).
    /// </summary>
    public class StoreStockBalanceQueryDTOValidator: AbstractValidator<StoreStockBalanceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the stock balance query.
        /// </summary>
        public StoreStockBalanceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByName or StoreLimits.SortByCode or StoreLimits.SortByCategory or StoreLimits.SortByQuantity)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.StoreCategoryInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.AvailabilityId).InclusiveBetween(StoreLimits.AvailabilityAvailable, StoreLimits.AvailabilityOutOfStock).WithMessage(ParishMessages.StoreAvailabilityInvalid).When(input => input.AvailabilityId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreLowStockQueryDTO: the shared paging, search and sort rules, the sort whitelist (name, quantity) and the category filter.
    /// </summary>
    public class StoreLowStockQueryDTOValidator: AbstractValidator<StoreLowStockQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the low stock query.
        /// </summary>
        public StoreLowStockQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByName or StoreLimits.SortByQuantity).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.StoreCategoryInvalid).When(input => input.CategoryId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreStockMovementQueryDTO: the shared paging, search and sort rules, the sort whitelist (date, item, type, quantity), the filters
    /// (an item, a category, a movement type 1 to 5) and a day range whose start is not after its end.
    /// </summary>
    public class StoreStockMovementQueryDTOValidator: AbstractValidator<StoreStockMovementQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the stock history query.
        /// </summary>
        public StoreStockMovementQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByDate or StoreLimits.SortByItem or StoreLimits.SortByType or StoreLimits.SortByQuantity)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid).When(input => input.ItemId is not null);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.StoreCategoryInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.MovementType).InclusiveBetween(StoreLimits.MovementOpening, StoreLimits.MovementReversal).WithMessage(ParishMessages.StoreMovementTypeInvalid).When(input => input.MovementType is not null);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.StoreDateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreMovementReportQueryDTO: the shared paging, search and sort rules, the sort whitelist (name, code, closing), the filters (an
    /// item, a category) and a period whose start is not after its end.
    /// </summary>
    public class StoreMovementReportQueryDTOValidator: AbstractValidator<StoreMovementReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the movement report query.
        /// </summary>
        public StoreMovementReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByName or StoreLimits.SortByCode or StoreLimits.SortByClosing).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid).When(input => input.ItemId is not null);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.StoreCategoryInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.StoreDateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreStockItemOptionsQueryDTO: a search within the shared length, a positive category and a positive item.
    /// </summary>
    public class StoreStockItemOptionsQueryDTOValidator: AbstractValidator<StoreStockItemOptionsQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the item options query.
        /// </summary>
        public StoreStockItemOptionsQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.StoreCategoryInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid).When(input => input.ItemId is not null);
        }
    }
}
