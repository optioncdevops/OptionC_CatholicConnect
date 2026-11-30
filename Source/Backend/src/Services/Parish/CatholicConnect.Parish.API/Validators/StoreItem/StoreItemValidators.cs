namespace CatholicConnect.Parish.API.Validators.StoreItem
{
    /// <summary>
    /// FluentValidation validator for StoreItemBaseDTO: the category, the name required and within its column, the code, descriptions, price note and note for the
    /// office within their columns, the quantity 0 to 99,999, the unit 1 to 5, the low stock level 0 to 99,998 and the price 0.00 to 999,999.99 with two decimals when
    /// given. Whether the category is in use, the name is free in the category and the code in the parish are rules of the procedure.
    /// </summary>
    public class StoreItemBaseDTOValidator: AbstractValidator<StoreItemBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the item forms.
        /// </summary>
        public StoreItemBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.StoreItemCategoryRequired);
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.StoreItemNameRequired).MaximumLength(StoreLimits.ItemNameMaxLength).WithMessage(ParishMessages.StoreItemNameTooLong);
            RuleFor(input => input.Code).MaximumLength(StoreLimits.ItemCodeMaxLength).WithMessage(ParishMessages.StoreItemCodeTooLong);
            RuleFor(input => input.ShortDescription).MaximumLength(StoreLimits.ShortDescriptionMaxLength).WithMessage(ParishMessages.StoreShortDescriptionTooLong);
            RuleFor(input => input.FullDescription).MaximumLength(StoreLimits.FullDescriptionMaxLength).WithMessage(ParishMessages.StoreFullDescriptionTooLong);
            RuleFor(input => input.Quantity).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.StoreQuantityNegative).LessThanOrEqualTo(StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreQuantityTooLarge);
            RuleFor(input => input.UnitId).InclusiveBetween(StoreLimits.UnitMin, StoreLimits.UnitMax).WithMessage(ParishMessages.StoreUnitInvalid).When(input => input.UnitId is not null);
            RuleFor(input => input.LowStockLevel).InclusiveBetween(0, StoreLimits.LowStockLevelMax).WithMessage(ParishMessages.StoreLowStockLevelInvalid).When(input => input.LowStockLevel is not null);
            RuleFor(input => input.Price).InclusiveBetween(0m, StoreLimits.PriceMax).WithMessage(ParishMessages.StorePriceInvalid)
                .Must(price => price is not null && decimal.Round(price.Value, 2) == price.Value).WithMessage(ParishMessages.StorePriceInvalid)
                .When(input => input.Price is not null);
            RuleFor(input => input.PriceNote).MaximumLength(StoreLimits.PriceNoteMaxLength).WithMessage(ParishMessages.StorePriceNoteTooLong);
            RuleFor(input => input.NotesForOffice).MaximumLength(StoreLimits.NotesForOfficeMaxLength).WithMessage(ParishMessages.StoreNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreItemDTO (add): the shared rules.
    /// </summary>
    public class StoreItemDTOValidator: AbstractValidator<StoreItemDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public StoreItemDTOValidator()
        {
            Include(new StoreItemBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreItemUpdateDTO (update): the shared rules, the identifier and the row version the form was loaded with.
    /// </summary>
    public class StoreItemUpdateDTOValidator: AbstractValidator<StoreItemUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public StoreItemUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
            RuleFor(input => input.RowVersion).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
            Include(new StoreItemBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreItemQueryDTO: the shared paging, search and sort rules, the sort whitelist (name, code, category, quantity, status, updated)
    /// and the filters (a category, an availability 1 to 3, a publish status 1 to 4).
    /// </summary>
    public class StoreItemQueryDTOValidator: AbstractValidator<StoreItemQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public StoreItemQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByName or StoreLimits.SortByCode or StoreLimits.SortByCategory or StoreLimits.SortByQuantity or StoreLimits.SortByStatus or StoreLimits.SortByUpdated)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.StoreCategoryInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.AvailabilityId).InclusiveBetween(StoreLimits.AvailabilityAvailable, StoreLimits.AvailabilityOutOfStock).WithMessage(ParishMessages.StoreAvailabilityInvalid).When(input => input.AvailabilityId is not null);
            RuleFor(input => input.PublishStatus).InclusiveBetween(StoreLimits.PublishStatusDraft, StoreLimits.PublishStatusArchived).WithMessage(ParishMessages.StorePublishStatusInvalid).When(input => input.PublishStatus is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreItemQuantityDTO: the item, a quantity 0 to 99,999 (or an adjustment from -99,999 to 99,999) and a required reason within its column (the change is an Adjustment movement of the stock ledger).
    /// </summary>
    public class StoreItemQuantityDTOValidator: AbstractValidator<StoreItemQuantityDTO>
    {
        /// <summary>
        /// Declares the rules of the Update Quantity box.
        /// </summary>
        public StoreItemQuantityDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
            RuleFor(input => input.Quantity).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.StoreQuantityNegative).When(input => !input.IsAdjustment);
            RuleFor(input => input.Quantity).LessThanOrEqualTo(StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreQuantityTooLarge).When(input => !input.IsAdjustment);
            RuleFor(input => input.Quantity).InclusiveBetween(-StoreLimits.QuantityMax, StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreQuantityOutOfRange).When(input => input.IsAdjustment);
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.StoreReasonRequired).MaximumLength(StoreLimits.ReasonMaxLength).WithMessage(ParishMessages.StoreReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreItemQuantitiesDTO: one to 200 rows, each item once and positive, each quantity 0 to 99,999, and a required reason within its column (one Adjustment movement for each changed item).
    /// </summary>
    public class StoreItemQuantitiesDTOValidator: AbstractValidator<StoreItemQuantitiesDTO>
    {
        /// <summary>
        /// Declares the rules of the quantity grid.
        /// </summary>
        public StoreItemQuantitiesDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Rows).NotEmpty().WithMessage(ParishMessages.StoreItemsRequired)
                .Must(rows => rows.Count <= StoreLimits.BulkMax && rows.Select(row => row.ItemId).Distinct().Count() == rows.Count).WithMessage(ParishMessages.StoreItemsTooMany);
            RuleForEach(input => input.Rows).ChildRules(row =>
            {
                row.RuleFor(item => item.ItemId).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
                row.RuleFor(item => item.Quantity).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.StoreQuantityNegative).LessThanOrEqualTo(StoreLimits.QuantityMax).WithMessage(ParishMessages.StoreQuantityTooLarge);
            });
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.StoreReasonRequired).MaximumLength(StoreLimits.ReasonMaxLength).WithMessage(ParishMessages.StoreReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreItemStatusDTO: one to 200 different positive items and an operation 1 to 6.
    /// </summary>
    public class StoreItemStatusDTOValidator: AbstractValidator<StoreItemStatusDTO>
    {
        /// <summary>
        /// Declares the rules of the status change.
        /// </summary>
        public StoreItemStatusDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Ids).NotEmpty().WithMessage(ParishMessages.StoreItemsRequired)
                .Must(ids => ids.Count <= StoreLimits.BulkMax && ids.Distinct().Count() == ids.Count).WithMessage(ParishMessages.StoreItemsTooMany);
            RuleForEach(input => input.Ids).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
            RuleFor(input => input.Operation).InclusiveBetween(StoreLimits.OperationPublish, StoreLimits.OperationUnfeature).WithMessage(ParishMessages.StoreOperationInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreItemImageDTO: the item and a photo of at most 2 MB with a file name that fits its column and a JPEG or PNG extension. Whether
    /// the bytes carry a JPEG or PNG signature is checked by the service (422), whether the item has room for another photo by the procedure.
    /// </summary>
    public class StoreItemImageDTOValidator: AbstractValidator<StoreItemImageDTO>
    {
        /// <summary>
        /// Declares the rules of the photo upload.
        /// </summary>
        public StoreItemImageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(ParishMessages.StoreImageRequired)
                .Must(file => file is not null && file.Length <= StoreLimits.MaxImageBytes).WithMessage(ParishMessages.StoreImageTooLarge)
                .Must(file => file is not null && Path.GetFileName(file.FileName).Length <= StoreLimits.OriginalFileNameMaxLength).WithMessage(ParishMessages.StoreImageNameTooLong)
                .Must(file =>
                {
                    string extension = file is null ? string.Empty : Path.GetExtension(file.FileName);
                    return string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                }).WithMessage(ParishMessages.StoreImageInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreItemMainImageDTO: the item and the photo, both positive.
    /// </summary>
    public class StoreItemMainImageDTOValidator: AbstractValidator<StoreItemMainImageDTO>
    {
        /// <summary>
        /// Declares the rules of the Make Main action.
        /// </summary>
        public StoreItemMainImageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ItemId).GreaterThan(0).WithMessage(ParishMessages.StoreItemInvalid);
            RuleFor(input => input.ImageId).GreaterThan(0).WithMessage(ParishMessages.StoreImageIdInvalid);
        }
    }
}
