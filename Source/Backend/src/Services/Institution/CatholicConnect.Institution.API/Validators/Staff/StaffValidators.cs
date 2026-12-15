namespace CatholicConnect.Institution.API.Validators.Staff
{
    /// <summary>
    /// FluentValidation validator for StaffBaseDTO: the shared fields of the add and edit forms (lengths equal dbo.InstitutionStaff, StaffLimits). A phone, when given,
    /// follows the rule of the institution profile (digits, spaces and + ( ) - . only, at least 10 digits); a zip code, when given, is 12345 or 12345-6789 unless another
    /// country than the United States is sent (the staff form sends none: a US address).
    /// </summary>
    public class StaffBaseDTOValidator: AbstractValidator<StaffBaseDTO>
    {
        /// <summary>
        /// Declares the rules of the shared staff fields.
        /// </summary>
        public StaffBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.JobRoleId).GreaterThan(0).WithMessage(StaffMessages.JobRoleRequired);
            RuleFor(input => input.DateFrom).NotNull().WithMessage(StaffMessages.DateFromRequired);
            RuleFor(input => input.Notes).MaximumLength(StaffLimits.NotesMaxLength).WithMessage(StaffMessages.NotesTooLong);
            RuleFor(input => input.FirstName).MaximumLength(StaffLimits.NameMaxLength).WithMessage(InstitutionMessages.FirstNameTooLong);
            RuleFor(input => input.LastName).MaximumLength(StaffLimits.NameMaxLength).WithMessage(InstitutionMessages.LastNameTooLong);
            RuleFor(input => input.Email).MaximumLength(StaffLimits.EmailMaxLength).WithMessage(StaffMessages.EmailTooLong).EmailAddress().WithMessage(InstitutionMessages.EmailInvalid).When(input => !string.IsNullOrWhiteSpace(input.Email));
            RuleFor(input => input.Phone).MaximumLength(StaffLimits.PhoneMaxLength).WithMessage(StaffMessages.PhoneTooLong).Matches(InstitutionProfileLimits.PhonePattern).WithMessage(InstitutionProfileMessages.PhoneInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= InstitutionProfileLimits.PhoneMinDigits).WithMessage(InstitutionProfileMessages.PhoneInvalid).When(input => !string.IsNullOrWhiteSpace(input.Phone));
            RuleFor(input => input.AddressLine1).MaximumLength(StaffLimits.AddressLineMaxLength).WithMessage(StaffMessages.AddressLineTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(StaffLimits.AddressLineMaxLength).WithMessage(StaffMessages.AddressLineTooLong);
            RuleFor(input => input.City).MaximumLength(StaffLimits.CityMaxLength).WithMessage(StaffMessages.CityTooLong);
            RuleFor(input => input.ZipCode).MaximumLength(StaffLimits.ZipCodeMaxLength).WithMessage(StaffMessages.ZipCodeTooLong).Matches(InstitutionProfileLimits.UnitedStatesZipPattern).WithMessage(InstitutionProfileMessages.ZipInvalidUnitedStates).When(input => !string.IsNullOrWhiteSpace(input.ZipCode) && (input.CountryId is null || input.CountryId == InstitutionProfileLimits.UnitedStatesCountryId));
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffDTO (Add Staff): the kind of person, the picked person or the entered names, then the shared fields.
    /// </summary>
    public class StaffDTOValidator: AbstractValidator<StaffDTO>
    {
        /// <summary>
        /// Declares the rules of Add Staff.
        /// </summary>
        public StaffDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PersonSource).Must(source => source is (int)StaffSource.Entered or (int)StaffSource.ParishMember or (int)StaffSource.Pastor or (int)StaffSource.Religious).WithMessage(StaffMessages.PersonSourceInvalid);
            RuleFor(input => input.PersonId).NotNull().WithMessage(StaffMessages.PersonRequired).GreaterThan(0).WithMessage(StaffMessages.PersonRequired).When(input => input.PersonSource != (int)StaffSource.Entered);
            RuleFor(input => input.FirstName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(InstitutionMessages.FirstNameRequired).When(input => input.PersonSource == (int)StaffSource.Entered);
            RuleFor(input => input.LastName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(InstitutionMessages.LastNameRequired).When(input => input.PersonSource == (int)StaffSource.Entered);
            Include(new StaffBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffUpdateDTO (Edit Staff): the row, the names (sent back as the form shows them), a Date From that is not in the future (a role
    /// change starts today at the latest; the procedure refuses a future one too, -19), then the shared fields.
    /// </summary>
    public class StaffUpdateDTOValidator: AbstractValidator<StaffUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of Edit Staff.
        /// </summary>
        public StaffUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(StaffMessages.StaffRequired);
            RuleFor(input => input.FirstName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(InstitutionMessages.FirstNameRequired);
            RuleFor(input => input.LastName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(InstitutionMessages.LastNameRequired);
            RuleFor(input => input.DateFrom).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.Date).WithMessage(StaffMessages.DateFromFuture);
            Include(new StaffBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffEndDTO: the row and a last day that is not in the future (server clock, UTC date).
    /// </summary>
    public class StaffEndDTOValidator: AbstractValidator<StaffEndDTO>
    {
        /// <summary>
        /// Declares the rules of End.
        /// </summary>
        public StaffEndDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(StaffMessages.StaffRequired);
            RuleFor(input => input.DateTo).NotNull().WithMessage(StaffMessages.DateToRequired).Must(date => date!.Value.Date <= DateTime.UtcNow.Date).WithMessage(StaffMessages.DateToFuture);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffSignInDTO: the row.
    /// </summary>
    public class StaffSignInDTOValidator: AbstractValidator<StaffSignInDTO>
    {
        /// <summary>
        /// Declares the rules of Can Sign In.
        /// </summary>
        public StaffSignInDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(StaffMessages.StaffRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffAdminDTO: the row.
    /// </summary>
    public class StaffAdminDTOValidator: AbstractValidator<StaffAdminDTO>
    {
        /// <summary>
        /// Declares the rules of the Admin flag.
        /// </summary>
        public StaffAdminDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(StaffMessages.StaffRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffQueryDTO: the shared paging, the sort whitelist and the filters.
    /// </summary>
    public class StaffQueryDTOValidator: AbstractValidator<StaffQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Staff list query.
        /// </summary>
        public StaffQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => StaffLimits.SortColumns.Contains(sortBy, StringComparer.Ordinal)).WithMessage(StaffMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.Status).Must(status => status is (int)StaffStatus.Current or (int)StaffStatus.Past).WithMessage(StaffMessages.StatusInvalid).When(input => input.Status.HasValue);
            RuleFor(input => input.Source).InclusiveBetween((int)StaffSource.Entered, (int)StaffSource.Religious).WithMessage(StaffMessages.SourceInvalid).When(input => input.Source.HasValue);
            RuleFor(input => input.JobRoleId).GreaterThan(0).WithMessage(StaffMessages.JobRoleRequired).When(input => input.JobRoleId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffPersonQueryDTO: the shared paging, the kind of person and a search of at least three characters (the picker reads a whole diocese).
    /// </summary>
    public class StaffPersonQueryDTOValidator: AbstractValidator<StaffPersonQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the person picker query.
        /// </summary>
        public StaffPersonQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PersonSource).Must(source => source is (int)StaffSource.ParishMember or (int)StaffSource.Pastor or (int)StaffSource.Religious).WithMessage(StaffMessages.PersonSourceInvalid);
            RuleFor(input => input.Search).Must(search => (search?.Trim().Length ?? 0) >= StaffLimits.PersonSearchMinLength).WithMessage(StaffMessages.PersonSearchTooShort);
        }
    }
}
