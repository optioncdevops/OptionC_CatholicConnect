namespace CatholicConnect.Parish.API.Validators.StoreDelivery
{
    /// <summary>
    /// FluentValidation validator for StoreDeliveryZoneIdDTO: the zone identifier is above 0.
    /// </summary>
    public class StoreDeliveryZoneIdDTOValidator: AbstractValidator<StoreDeliveryZoneIdDTO>
    {
        /// <summary>
        /// Declares the rule of the zone identifier.
        /// </summary>
        public StoreDeliveryZoneIdDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ZoneId).GreaterThan(0).WithMessage(ParishMessages.StoreZoneInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryZoneQueryDTO: the shared paging, search and sort rules and the sort whitelist (name, fee).
    /// </summary>
    public class StoreDeliveryZoneQueryDTOValidator: AbstractValidator<StoreDeliveryZoneQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the delivery zones query.
        /// </summary>
        public StoreDeliveryZoneQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByName or StoreLimits.SortByFee)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryZoneBaseDTO: a name within its column, 1 to 40 ZIP prefixes of 3 to 10 letters, digits or hyphens within the 200-character column,
    /// and a fee and a free-above amount of 0 to 99,999,999.99.
    /// </summary>
    public class StoreDeliveryZoneBaseDTOValidator: AbstractValidator<StoreDeliveryZoneBaseDTO>
    {
        /// <summary>
        /// Declares the rules of the editable columns of a delivery zone.
        /// </summary>
        public StoreDeliveryZoneBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.StoreZoneNameRequired)
                .MaximumLength(StoreLimits.ZoneNameMaxLength).WithMessage(ParishMessages.StoreZoneNameTooLong);
            RuleFor(input => input.ZipPrefixes).NotEmpty().WithMessage(ParishMessages.StoreZipPrefixesInvalid)
                .MaximumLength(StoreLimits.ZipPrefixesMaxLength).WithMessage(ParishMessages.StoreZipPrefixesTooLong)
                .Must(prefixes => prefixes.Split(',').Select(prefix => prefix.Trim()).ToList() is { Count: >= 1 and <= StoreLimits.ZipPrefixesMax } list
                    && list.All(prefix => prefix.Length is >= StoreLimits.ZipPrefixMinLength and <= StoreLimits.ZipPrefixMaxLength && prefix.All(letter => char.IsAsciiLetterOrDigit(letter) || letter == '-')))
                .WithMessage(ParishMessages.StoreZipPrefixesInvalid);
            RuleFor(input => input.Fee).InclusiveBetween(0m, StoreLimits.ZoneAmountMax).WithMessage(ParishMessages.StoreZoneFeeInvalid);
            RuleFor(input => input.FreeAbove).Must(amount => amount is > 0m and <= StoreLimits.ZoneAmountMax).WithMessage(ParishMessages.StoreZoneFreeAboveInvalid).When(input => input.FreeAbove is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryZoneSaveDTO: the rules of the editable columns and a zone identifier above 0 when a zone is being changed.
    /// </summary>
    public class StoreDeliveryZoneSaveDTOValidator: AbstractValidator<StoreDeliveryZoneSaveDTO>
    {
        /// <summary>
        /// Declares the rules of the save of a delivery zone.
        /// </summary>
        public StoreDeliveryZoneSaveDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreDeliveryZoneBaseDTOValidator());
            RuleFor(input => input.ZoneId).GreaterThan(0).WithMessage(ParishMessages.StoreZoneInvalid).When(input => input.ZoneId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryQueryDTO: the shared paging, search and sort rules, the sort whitelist (date, number, status), the filters (a status 1 to 11, a zone)
    /// and a day range whose start is not after its end.
    /// </summary>
    public class StoreDeliveryQueryDTOValidator: AbstractValidator<StoreDeliveryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the delivery queue query.
        /// </summary>
        public StoreDeliveryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByDate or StoreLimits.SortByNumber or StoreLimits.SortByStatus)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.OrderStatus).InclusiveBetween(StoreLimits.OrderStatusNew, StoreLimits.OrderStatusAwaitingPayment).WithMessage(ParishMessages.StoreOrderStatusInvalid).When(input => input.OrderStatus is not null);
            RuleFor(input => input.ZoneId).GreaterThan(0).WithMessage(ParishMessages.StoreZoneInvalid).When(input => input.ZoneId is not null);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.StoreDateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryStepDTO: a positive order and a note within its column.
    /// </summary>
    public class StoreDeliveryStepDTOValidator: AbstractValidator<StoreDeliveryStepDTO>
    {
        /// <summary>
        /// Declares the rules of a delivery step with a note.
        /// </summary>
        public StoreDeliveryStepDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreOrderIdDTOValidator());
            RuleFor(input => input.Note).MaximumLength(StoreLimits.DeliveryNoteMaxLength).WithMessage(ParishMessages.StoreDeliveryNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryShipDTO: the rules of a step, a carrier that is required and within its column and a tracking number within its column.
    /// </summary>
    public class StoreDeliveryShipDTOValidator: AbstractValidator<StoreDeliveryShipDTO>
    {
        /// <summary>
        /// Declares the rules of the shipping of a delivery order.
        /// </summary>
        public StoreDeliveryShipDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreDeliveryStepDTOValidator());
            RuleFor(input => input.Carrier).NotEmpty().WithMessage(ParishMessages.StoreCarrierRequired)
                .MaximumLength(StoreLimits.CarrierMaxLength).WithMessage(ParishMessages.StoreCarrierTooLong);
            RuleFor(input => input.TrackingNumber).MaximumLength(StoreLimits.TrackingNumberMaxLength).WithMessage(ParishMessages.StoreTrackingNumberTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryDeliveredDTO: the rules of the completion of an order (payments, notes and key) with the notes within the 300-character column of
    /// the delivery.
    /// </summary>
    public class StoreDeliveryDeliveredDTOValidator: AbstractValidator<StoreDeliveryDeliveredDTO>
    {
        /// <summary>
        /// Declares the rules of the hand-over of a delivery order.
        /// </summary>
        public StoreDeliveryDeliveredDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreOrderCompleteDTOValidator());
            RuleFor(input => input.Notes).MaximumLength(StoreLimits.DeliveryNoteMaxLength).WithMessage(ParishMessages.StoreDeliveryNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryFailedDTO: a positive order and a reason that is required and within its column.
    /// </summary>
    public class StoreDeliveryFailedDTOValidator: AbstractValidator<StoreDeliveryFailedDTO>
    {
        /// <summary>
        /// Declares the rules of a failed delivery.
        /// </summary>
        public StoreDeliveryFailedDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreOrderIdDTOValidator());
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.StoreOrderReasonRequired)
                .MaximumLength(StoreLimits.DeliveryNoteMaxLength).WithMessage(ParishMessages.StoreDeliveryReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryReturnDTO: the rules of a step, at most 100 damaged items that are above 0 and not repeated, and a note when an item is damaged.
    /// </summary>
    public class StoreDeliveryReturnDTOValidator: AbstractValidator<StoreDeliveryReturnDTO>
    {
        /// <summary>
        /// Declares the rules of the return of a delivery order to the parish.
        /// </summary>
        public StoreDeliveryReturnDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new StoreDeliveryStepDTOValidator());
            RuleFor(input => input.DamagedItemIds).Must(items => items.Count <= StoreLimits.DamagedItemsMax && items.All(item => item > 0) && items.Distinct().Count() == items.Count).WithMessage(ParishMessages.StoreDamagedItemsInvalid);
            RuleFor(input => input.Note).NotEmpty().WithMessage(ParishMessages.StoreDamagedNoteRequired).When(input => input.DamagedItemIds.Count > 0);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryAddressDTO: the recipient, the phone number (5 to 30 digits and + ( ) . / - and spaces), the address lines, the city, the state, the
    /// ZIP code (3 to 10 letters, digits, spaces and hyphens) and the instructions, each within its column. Used by the placing of an order for delivery only.
    /// </summary>
    public class StoreDeliveryAddressDTOValidator: AbstractValidator<StoreDeliveryAddressDTO>
    {
        /// <summary>
        /// Declares the rules of a delivery address.
        /// </summary>
        public StoreDeliveryAddressDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.RecipientName).NotEmpty().WithMessage(ParishMessages.StoreRecipientNameRequired)
                .MaximumLength(StoreLimits.RecipientNameMaxLength).WithMessage(ParishMessages.StoreRecipientNameTooLong);
            RuleFor(input => input.Phone).Must(phone => !string.IsNullOrWhiteSpace(phone) && phone.Trim().Length is >= StoreLimits.PhoneMinLength and <= StoreLimits.PhoneMaxLength
                && phone.All(letter => char.IsAsciiDigit(letter) || StoreLimits.PhoneExtraCharacters.Contains(letter)))
                .WithMessage(ParishMessages.StoreDeliveryPhoneInvalid);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(ParishMessages.StoreAddressLine1Required)
                .MaximumLength(StoreLimits.AddressLineMaxLength).WithMessage(ParishMessages.StoreAddressLineTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(StoreLimits.AddressLineMaxLength).WithMessage(ParishMessages.StoreAddressLineTooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(ParishMessages.StoreDeliveryCityRequired)
                .MaximumLength(StoreLimits.DeliveryCityMaxLength).WithMessage(ParishMessages.StoreDeliveryCityTooLong);
            RuleFor(input => input.State).NotEmpty().WithMessage(ParishMessages.StoreDeliveryStateRequired)
                .MaximumLength(StoreLimits.DeliveryStateMaxLength).WithMessage(ParishMessages.StoreDeliveryStateTooLong);
            RuleFor(input => input.Zip).Must(zip => !string.IsNullOrWhiteSpace(zip) && zip.Trim().Length is >= StoreLimits.ZipMinLength and <= StoreLimits.ZipMaxLength
                && zip.All(letter => char.IsAsciiLetterOrDigit(letter) || letter is ' ' or '-'))
                .WithMessage(ParishMessages.StoreZipInvalid);
            RuleFor(input => input.Instructions).MaximumLength(StoreLimits.DeliveryInstructionsMaxLength).WithMessage(ParishMessages.StoreDeliveryInstructionsTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryFeeQueryDTO: the ZIP code is 3 to 10 letters, digits, spaces or hyphens.
    /// </summary>
    public class StoreDeliveryFeeQueryDTOValidator: AbstractValidator<StoreDeliveryFeeQueryDTO>
    {
        /// <summary>
        /// Declares the rule of the ZIP code of the fee query.
        /// </summary>
        public StoreDeliveryFeeQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Zip).Must(zip => !string.IsNullOrWhiteSpace(zip) && zip.Trim().Length is >= StoreLimits.ZipMinLength and <= StoreLimits.ZipMaxLength
                && zip.All(letter => char.IsAsciiLetterOrDigit(letter) || letter is ' ' or '-'))
                .WithMessage(ParishMessages.StoreZipInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreDeliveryReportQueryDTO: the last day is not before the first.
    /// </summary>
    public class StoreDeliveryReportQueryDTOValidator: AbstractValidator<StoreDeliveryReportQueryDTO>
    {
        /// <summary>
        /// Declares the rule of the report days.
        /// </summary>
        public StoreDeliveryReportQueryDTOValidator()
        {
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.StoreDateRangeInvalid).When(input => input.DateFrom is not null && input.DateTo is not null);
        }
    }
}
