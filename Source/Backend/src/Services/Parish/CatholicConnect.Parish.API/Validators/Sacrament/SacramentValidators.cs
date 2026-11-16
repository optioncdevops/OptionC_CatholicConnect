namespace CatholicConnect.Parish.API.Validators.Sacrament
{
    /// <summary>
    /// FluentValidation validator for SacramentRecordDTO: the rules every register save shares (the place and the minister required, the register book references,
    /// the notations and the remarks within their columns).
    /// </summary>
    public class SacramentRecordDTOValidator: AbstractValidator<SacramentRecordDTO>
    {
        /// <summary>
        /// Declares the shared register rules.
        /// </summary>
        public SacramentRecordDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Place).NotEmpty().WithMessage(ParishMessages.SacramentPlaceRequired).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.RegisterPlaceTooLong);
            RuleFor(input => input.MinisterName).NotEmpty().WithMessage(ParishMessages.MinisterNameRequired).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
            RuleFor(input => input.BookNumber).MaximumLength(SacramentLimits.BookMaxLength).WithMessage(ParishMessages.RegisterBookTooLong);
            RuleFor(input => input.BookPage).MaximumLength(SacramentLimits.BookMaxLength).WithMessage(ParishMessages.RegisterBookTooLong);
            RuleFor(input => input.EntryNumber).MaximumLength(SacramentLimits.BookMaxLength).WithMessage(ParishMessages.RegisterBookTooLong);
            RuleFor(input => input.Notations).MaximumLength(SacramentLimits.NotationsMaxLength).WithMessage(ParishMessages.NotationsTooLong);
            RuleFor(input => input.Remarks).MaximumLength(SacramentLimits.RemarksMaxLength).WithMessage(ParishMessages.RemarksTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SacramentEntryDTO: the shared register rules and the person (an optional member identifier, the first and last name required,
    /// the names within their columns). Whether the member is a live member of the parish is a rule of the procedure.
    /// </summary>
    public class SacramentEntryDTOValidator: AbstractValidator<SacramentEntryDTO>
    {
        /// <summary>
        /// Declares the person rules of a register entry.
        /// </summary>
        public SacramentEntryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SacramentRecordDTOValidator());
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(ParishMessages.MemberInvalid).When(input => input.MemberId is not null);
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(ParishMessages.FirstNameRequired).MaximumLength(SacramentLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.MiddleName).MaximumLength(SacramentLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(ParishMessages.LastNameRequired).MaximumLength(SacramentLimits.NameMaxLength).WithMessage(ParishMessages.PersonNameTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SacramentParentsDTO on the registers where the parents are optional (eucharist, confirmation): the person rules and the
    /// parents' names within their columns. The baptism requires them and has its own rules.
    /// </summary>
    public class SacramentParentsDTOValidator: AbstractValidator<SacramentParentsDTO>
    {
        /// <summary>
        /// Declares the person and optional parents rules of a register entry.
        /// </summary>
        public SacramentParentsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SacramentEntryDTOValidator());
            RuleFor(input => input.FatherName).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
            RuleFor(input => input.MotherName).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SacramentPersonNameTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SacramentQueryDTO: the shared paging, search and sort rules, and Date To not before Date From.
    /// </summary>
    public class SacramentQueryDTOValidator: AbstractValidator<SacramentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a register list query.
        /// </summary>
        public SacramentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.ToDate).GreaterThanOrEqualTo(input => input.FromDate).WithMessage(ParishMessages.DateToBeforeDateFrom).When(input => input.FromDate is not null && input.ToDate is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for SacramentMemberQueryDTO: the shared paging and search rules.
    /// </summary>
    public class SacramentMemberQueryDTOValidator: AbstractValidator<SacramentMemberQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the member picker query.
        /// </summary>
        public SacramentMemberQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
