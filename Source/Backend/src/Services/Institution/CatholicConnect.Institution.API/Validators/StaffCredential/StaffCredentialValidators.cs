namespace CatholicConnect.Institution.API.Validators.StaffCredential
{
    /// <summary>
    /// FluentValidation validator for StaffCredentialFieldsDTO: a type is chosen, the number at most 50 characters, the issuer at most 150, the level at most 50, the hours from
    /// 0 to 99999.9, the issue date not in the future (UTC date), the expiry not before the issue and the notes at most 500. Whether the type is active and of the kind is a
    /// rule of the procedure (-6).
    /// </summary>
    public class StaffCredentialFieldsDTOValidator: AbstractValidator<StaffCredentialFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the described fields.
        /// </summary>
        public StaffCredentialFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CredentialTypeId).GreaterThan(0).WithMessage(StaffTrackingMessages.CredentialTypeRequired);
            RuleFor(input => input.Number).MaximumLength(StaffTrackingLimits.NumberMaxLength).WithMessage(StaffTrackingMessages.NumberTooLong);
            RuleFor(input => input.IssuedBy).MaximumLength(StaffTrackingLimits.IssuedByMaxLength).WithMessage(StaffTrackingMessages.IssuedByTooLong);
            RuleFor(input => input.Level).MaximumLength(StaffTrackingLimits.LevelMaxLength).WithMessage(StaffTrackingMessages.LevelTooLong);
            RuleFor(input => input.Hours).InclusiveBetween(0m, StaffTrackingLimits.HoursMax).WithMessage(StaffTrackingMessages.HoursInvalid).When(input => input.Hours.HasValue);
            RuleFor(input => input.IssuedOn).Must(value => value!.Value.Date <= DateTime.UtcNow.Date).WithMessage(StaffTrackingMessages.IssuedOnFuture).When(input => input.IssuedOn.HasValue);
            RuleFor(input => input.ExpiresOn).GreaterThanOrEqualTo(input => input.IssuedOn).WithMessage(StaffTrackingMessages.ExpiresBeforeIssued).When(input => input.ExpiresOn.HasValue && input.IssuedOn.HasValue);
            RuleFor(input => input.Notes).MaximumLength(StaffTrackingLimits.NotesMaxLength).WithMessage(StaffTrackingMessages.NotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffCredentialDTO (a new record): a staff row, a kind of 1 Licence, 2 Certification or 3 Catechist, the described fields and, when
    /// sent, a valid copy.
    /// </summary>
    public class StaffCredentialDTOValidator: AbstractValidator<StaffCredentialDTO>
    {
        /// <summary>
        /// Declares the rules of the add.
        /// </summary>
        public StaffCredentialDTOValidator()
        {
            RuleFor(input => input.StaffId).GreaterThan(0).WithMessage(StaffTrackingMessages.StaffRequired);
            RuleFor(input => input.CredentialKind).Must(kind => kind is (byte)CredentialKind.Licence or (byte)CredentialKind.Certification or (byte)CredentialKind.Catechist).WithMessage(StaffTrackingMessages.CredentialKindInvalid);
            Include(new StaffCredentialFieldsDTOValidator());
            RuleFor(input => input.File!).SetValidator(new StaffTrackingFileValidator()).When(input => input.File is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffCredentialUpdateDTO (an existing record): a record, the described fields and, when sent, a valid new copy.
    /// </summary>
    public class StaffCredentialUpdateDTOValidator: AbstractValidator<StaffCredentialUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the update.
        /// </summary>
        public StaffCredentialUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(StaffTrackingMessages.RecordRequired);
            Include(new StaffCredentialFieldsDTOValidator());
            RuleFor(input => input.File!).SetValidator(new StaffTrackingFileValidator()).When(input => input.File is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffCredentialQueryDTO: the shared paging rules, a staff row, a kind of 1 to 3 when given and a sort column of the whitelist (type,
    /// number, issuedOn, expiresOn).
    /// </summary>
    public class StaffCredentialQueryDTOValidator: AbstractValidator<StaffCredentialQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public StaffCredentialQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.StaffId).GreaterThan(0).WithMessage(StaffTrackingMessages.StaffRequired);
            RuleFor(input => input.CredentialKind).Must(kind => kind is (byte)CredentialKind.Licence or (byte)CredentialKind.Certification or (byte)CredentialKind.Catechist).WithMessage(StaffTrackingMessages.CredentialKindInvalid).When(input => input.CredentialKind.HasValue);
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StaffTrackingLimits.SortByType or StaffTrackingLimits.SortByNumber or StaffTrackingLimits.SortByIssuedOn or StaffTrackingLimits.SortByExpiresOn).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
