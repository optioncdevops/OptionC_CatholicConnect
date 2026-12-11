namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for PrayerRequestQueryDTO: the shared paging rules and known values for the audience, category and status filters.
    /// </summary>
    public class PrayerRequestQueryDTOValidator: AbstractValidator<PrayerRequestQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the staff list query.
        /// </summary>
        public PrayerRequestQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Audience).IsInEnum().WithMessage(ParishMessages.PrayerAudienceInvalid).When(input => input.Audience is not null);
            RuleFor(input => input.Category).IsInEnum().WithMessage(ParishMessages.PrayerCategoryInvalid).When(input => input.Category is not null);
            RuleFor(input => input.Status).IsInEnum().WithMessage(ParishMessages.PrayerStatusInvalid).When(input => input.Status is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for PrayerRequestStatusDTO: a valid identifier and a known status.
    /// </summary>
    public class PrayerRequestStatusDTOValidator: AbstractValidator<PrayerRequestStatusDTO>
    {
        /// <summary>
        /// Declares the rules of the status change.
        /// </summary>
        public PrayerRequestStatusDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.PrayerRequestInvalid);
            RuleFor(input => input.Status).IsInEnum().WithMessage(ParishMessages.PrayerStatusInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PrayerRequestMassIntentionDTO: a valid identifier.
    /// </summary>
    public class PrayerRequestMassIntentionDTOValidator: AbstractValidator<PrayerRequestMassIntentionDTO>
    {
        /// <summary>
        /// Declares the rules of the Mass intention flag.
        /// </summary>
        public PrayerRequestMassIntentionDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.PrayerRequestInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PrayerChainQueryDTO: the shared paging rules.
    /// </summary>
    public class PrayerChainQueryDTOValidator: AbstractValidator<PrayerChainQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the prayer chain list query.
        /// </summary>
        public PrayerChainQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PrayerChainMemberDTO: a valid member identifier. Whether the member belongs to the parish is a rule of the procedure.
    /// </summary>
    public class PrayerChainMemberDTOValidator: AbstractValidator<PrayerChainMemberDTO>
    {
        /// <summary>
        /// Declares the rules of the add to the prayer chain.
        /// </summary>
        public PrayerChainMemberDTOValidator()
        {
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(ParishMessages.PrayerMemberInvalid);
        }
    }
}
