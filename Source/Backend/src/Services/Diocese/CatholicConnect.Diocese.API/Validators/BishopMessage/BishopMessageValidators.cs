namespace CatholicConnect.Diocese.API.Validators.BishopMessage
{
    /// <summary>
    /// FluentValidation validator for BishopMessageDTO in the Diocese microservice.
    /// </summary>
    public class BishopMessageDTOValidator: AbstractValidator<BishopMessageDTO>
    {
        /// <summary>
        /// Initializes the rules: the message is required (it must hold text once its tags are removed) and bounded (20,000 characters of HTML, 1,000 characters of
        /// text); the expected version is not negative.
        /// </summary>
        public BishopMessageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Message).NotEmpty().WithMessage(DioceseMessages.BishopMessageRequired).Must(message => ConversionHelper.ToSafeRichText(message) is not null).WithMessage(DioceseMessages.BishopMessageRequired).MaximumLength(BishopMessageLimits.MessageMaxLength).WithMessage(DioceseMessages.BishopMessageTooLong)
                .Must(message => ConversionHelper.RichTextLength(ConversionHelper.ToSafeRichText(message)) <= BishopMessageLimits.MessageTextMaxLength).WithMessage(DioceseMessages.BishopMessageTextTooLong);
            RuleFor(input => input.ExpectedVersionNo).NotNull().WithMessage(DioceseMessages.BishopMessageExpectedVersionRequired).GreaterThanOrEqualTo(0).WithMessage(DioceseMessages.BishopMessageExpectedVersionInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for BishopMessageHistoryQueryDTO: the shared paging rules, the length of the name filter and a date range that does not end before it starts.
    /// </summary>
    public class BishopMessageHistoryQueryDTOValidator: AbstractValidator<BishopMessageHistoryQueryDTO>
    {
        /// <summary>
        /// Initializes the rules.
        /// </summary>
        public BishopMessageHistoryQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.UpdatedByName).MaximumLength(BishopMessageLimits.UpdatedByNameMaxLength).WithMessage(DioceseMessages.BishopMessageHistoryNameTooLong);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).When(input => input.DateFrom.HasValue && input.DateTo.HasValue).WithMessage(DioceseMessages.BishopMessageHistoryDateRange);
            RuleFor(input => input.TimeZoneId).Must(zone => UsaTimeZones.TryGetTimeZone(zone, out _)).When(input => !string.IsNullOrEmpty(input.TimeZoneId)).WithMessage(DioceseMessages.BishopMessageHistoryTimeZoneInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for BishopMessageVersionQueryDTO: the version number is one or more.
    /// </summary>
    public class BishopMessageVersionQueryDTOValidator: AbstractValidator<BishopMessageVersionQueryDTO>
    {
        /// <summary>
        /// Initializes the rules.
        /// </summary>
        public BishopMessageVersionQueryDTOValidator()
        {
            RuleFor(input => input.VersionNo).GreaterThan(0).WithMessage(DioceseMessages.BishopMessageVersionRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for BishopMessageRestoreDTO: the version number rule of its base and a non-negative expected version.
    /// </summary>
    public class BishopMessageRestoreDTOValidator: AbstractValidator<BishopMessageRestoreDTO>
    {
        /// <summary>
        /// Initializes the rules.
        /// </summary>
        public BishopMessageRestoreDTOValidator()
        {
            Include(new BishopMessageVersionQueryDTOValidator());
            RuleFor(input => input.ExpectedVersionNo).GreaterThanOrEqualTo(0).When(input => input.ExpectedVersionNo.HasValue).WithMessage(DioceseMessages.BishopMessageExpectedVersionInvalid);
        }
    }
}
