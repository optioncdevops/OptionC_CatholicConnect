namespace CatholicConnect.Donor.API.Validators.Event
{
    /// <summary>
    /// FluentValidation validator for EventBaseDTO, the base of EventCreateDTOValidator and EventUpdateDTOValidator (the EMS editor's limits, now on the server,
    /// PHASE.md 2.2): name 50, description 500 and location 50 required; start and end date and time required, the end not before the start
    /// (on the same day the end time after the start time); status 1 to 4; target 0 to 999,999,999.99 with two decimals, above 0 for a
    /// fund-raising event; at most 50 items with distinct names (case-insensitive, trimmed). The start-not-in-the-past rule is create only.
    /// </summary>
    public class EventBaseDTOValidator: AbstractValidator<EventBaseDTO>
    {
        /// <summary>
        /// Declares the rules the create and the update share.
        /// </summary>
        public EventBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EventName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DonorMessages.EventNameRequired).Must(name => name.Trim().Length <= EventLimits.NameMaxLength).WithMessage(DonorMessages.EventNameTooLong);
            RuleFor(input => input.Description).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(DonorMessages.DescriptionRequired).Must(text => text.Trim().Length <= EventLimits.DescriptionMaxLength).WithMessage(DonorMessages.DescriptionTooLong);
            RuleFor(input => input.StartDate).NotNull().WithMessage(DonorMessages.StartDateRequired);
            RuleFor(input => input.StartTime).NotNull().WithMessage(DonorMessages.StartTimeRequired);
            RuleFor(input => input.EndDate).NotNull().WithMessage(DonorMessages.EndDateRequired).Must((input, end) => end!.Value.Date >= input.StartDate!.Value.Date).WithMessage(DonorMessages.EndDateBeforeStartDate).When(input => input.StartDate.HasValue, ApplyConditionTo.CurrentValidator);
            RuleFor(input => input.EndTime).NotNull().WithMessage(DonorMessages.EndTimeRequired).Must((input, end) => end!.Value > input.StartTime!.Value).WithMessage(DonorMessages.EndTimeBeforeStartTime).When(input => input.StartTime.HasValue && input.StartDate.HasValue && input.EndDate.HasValue && input.StartDate.Value.Date == input.EndDate.Value.Date, ApplyConditionTo.CurrentValidator);
            RuleFor(input => input.Location).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(DonorMessages.LocationRequired).Must(text => text.Trim().Length <= EventLimits.LocationMaxLength).WithMessage(DonorMessages.LocationTooLong);
            RuleFor(input => input.StatusId).InclusiveBetween(EventLimits.StatusMin, EventLimits.StatusMax).WithMessage(DonorMessages.StatusInvalid);
            RuleFor(input => input.TargetAmount).InclusiveBetween(0m, EventLimits.TargetMax).WithMessage(DonorMessages.TargetAmountRange).Must(amount => decimal.Round(amount, EventLimits.MoneyDecimals) == amount).WithMessage(DonorMessages.TargetAmountDecimals).GreaterThan(0m).WithMessage(DonorMessages.TargetAmountRequired).When(input => input.IsFundRaising, ApplyConditionTo.CurrentValidator);
            RuleFor(input => input.Items).NotNull().WithMessage(DonorMessages.EventItemsTooMany).Must(items => items.Count <= EventLimits.ItemsMax).WithMessage(DonorMessages.EventItemsTooMany).Must(items => items.Select(item => (item.ItemName ?? string.Empty).Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == items.Count).WithMessage(DonorMessages.EventItemsDuplicate);
            RuleForEach(input => input.Items).SetValidator(new EventItemDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for EventCreateDTO (Add Event): the form rules, the start date not before today (EMS editor) and no item id.
    /// </summary>
    public class EventCreateDTOValidator: AbstractValidator<EventCreateDTO>
    {
        /// <summary>
        /// Declares the rules of an event create.
        /// </summary>
        public EventCreateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new EventBaseDTOValidator());
            RuleFor(input => input.StartDate).Must(start => start!.Value.Date >= DateTime.Today).WithMessage(DonorMessages.StartDateInPast).When(input => input.StartDate.HasValue);
            RuleFor(input => input.Items).Must(items => items.TrueForAll(item => item.ItemId is null)).WithMessage(DonorMessages.ItemInvalid).When(input => input.Items is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for EventUpdateDTO (Edit Event): the event id and the form rules (a past start date is kept: legacy events
    /// started long ago).
    /// </summary>
    public class EventUpdateDTOValidator: AbstractValidator<EventUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of an event update.
        /// </summary>
        public EventUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventRequired);
            Include(new EventBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for one item of the event form: name 50 required, required quantity 1 to 99,999, purpose 500, the date range,
    /// and an id greater than zero when given.
    /// </summary>
    public class EventItemDTOValidator: AbstractValidator<EventItemDTO>
    {
        /// <summary>
        /// Declares the rules of an item.
        /// </summary>
        public EventItemDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(item => item.ItemId).GreaterThan(0).WithMessage(DonorMessages.ItemInvalid).When(item => item.ItemId.HasValue);
            RuleFor(item => item.ItemName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DonorMessages.ItemNameRequired).Must(name => name.Trim().Length <= EventLimits.ItemNameMaxLength).WithMessage(DonorMessages.ItemNameTooLong);
            RuleFor(item => item.RequiredQuantity).InclusiveBetween(EventLimits.QuantityMin, EventLimits.QuantityMax).WithMessage(DonorMessages.RequiredQuantityInvalid);
            RuleFor(item => item.Purpose).Must(text => text!.Trim().Length <= EventLimits.PurposeMaxLength).WithMessage(DonorMessages.ItemPurposeTooLong).When(item => item.Purpose is not null);
            RuleFor(item => item.DateTo).Must((item, to) => to!.Value.Date >= item.DateFrom!.Value.Date).WithMessage(DonorMessages.ItemDateRangeInvalid).When(item => item.DateFrom.HasValue && item.DateTo.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for EventQueryDTO (the Event List): paging, a status 1 to 4 when given, the date range not ending before it starts.
    /// </summary>
    public class EventQueryDTOValidator: AbstractValidator<EventQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the event list query.
        /// </summary>
        public EventQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.StatusId).InclusiveBetween(EventLimits.StatusMin, EventLimits.StatusMax).WithMessage(DonorMessages.StatusInvalid).When(input => input.StatusId.HasValue);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(DonorMessages.DateRangeInvalid).When(input => input.DateFrom.HasValue && input.DateTo.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for EventImageDTO (the image upload, PHASE.md 2.2): the event id, and a file that is required, at most 1 MB, with
    /// the extension .png, .jpg or .jpeg and the content signature of that type (no GIF: the EMS editor took .jpg, .jpeg and .png).
    /// </summary>
    public class EventImageDTOValidator: AbstractValidator<EventImageDTO>
    {
        /// <summary>
        /// Declares the rules of an event image upload.
        /// </summary>
        public EventImageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventRequired);
            RuleFor(input => input.File).NotNull().WithMessage(DonorMessages.ImageRequired).Must(file => file is { Length: > 0 }).WithMessage(DonorMessages.ImageRequired).Must(file => file is not null && file.Length <= ImageUploadLimits.MaxBytes).WithMessage(DonorMessages.ImageTooLarge).Must(file =>
            {
                if (file is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(file.FileName);
                Span<byte> header = stackalloc byte[ImageUploadLimits.SignatureLength];
                using var stream = file.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(ImageUploadLimits.PngSignature) && string.Equals(extension, ImageUploadLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(ImageUploadLimits.JpegSignature) && (string.Equals(extension, ImageUploadLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ImageUploadLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(DonorMessages.EventImageInvalidType);
        }
    }
}
