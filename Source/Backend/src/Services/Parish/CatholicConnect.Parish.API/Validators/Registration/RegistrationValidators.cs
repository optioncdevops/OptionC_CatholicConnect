namespace CatholicConnect.Parish.API.Validators.Registration
{
    /// <summary>
    /// FluentValidation validator for PublicFamilyRegistrationDTO: the registration key, the contact rules of the family form, at least one and at most fifty people,
    /// each with the profile rules of the Add Member dialog, and at most one head. Whether the parish is open, the lookups are valid and the e-mail is free are
    /// business rules of the procedure.
    /// </summary>
    public class PublicFamilyRegistrationDTOValidator: AbstractValidator<PublicFamilyRegistrationDTO>
    {
        /// <summary>
        /// Declares the rules of the public family form.
        /// </summary>
        public PublicFamilyRegistrationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Key).NotEmpty().WithMessage(ParishMessages.RegistrationLinkInvalid);
            Include(new FamilyContactDTOValidator());
            RuleFor(input => input.Members).NotEmpty().WithMessage(ParishMessages.NoMember).Must(members => members.Count <= FamilyLimits.NewFamilyMaxMembers).WithMessage(ParishMessages.TooManyMembers).Must(members => members.Count(member => member.IsHead) <= 1).WithMessage(ParishMessages.OneHeadOnly);
            RuleForEach(input => input.Members).SetValidator(new FamilyMemberProfileDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PublicMemberRegistrationDTO: the registration key, the profile rules of the Add Member dialog, a required e-mail (the
    /// parish answers by it), the physical address rules of the family form (PhysicalAddressDTOValidator), a positive study level, program and occupation when
    /// given and the annual income range of the member form. Whether the country, state, study level, program and occupation are valid for the parish is a
    /// business rule of the procedure.
    /// </summary>
    public class PublicMemberRegistrationDTOValidator: AbstractValidator<PublicMemberRegistrationDTO>
    {
        /// <summary>
        /// Declares the rules of the public member form.
        /// </summary>
        public PublicMemberRegistrationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Key).NotEmpty().WithMessage(ParishMessages.RegistrationLinkInvalid);
            Include(new FamilyMemberProfileDTOValidator());
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishMessages.RegistrationEmailRequired);
            Include(new PhysicalAddressDTOValidator());
            RuleFor(input => input.StudyLevelId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.StudyLevelId is not null);
            RuleFor(input => input.ProgramId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.ProgramId is not null);
            RuleFor(input => input.OccupationId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.OccupationId is not null);
            RuleFor(input => input.AnnualIncome).InclusiveBetween(0, MemberLimits.AnnualIncomeMax).WithMessage(ParishMessages.AnnualIncomeInvalid).When(input => input.AnnualIncome is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for RegistrationQueryDTO: the shared paging, search and sort rules, and the kind and status within their ranges.
    /// </summary>
    public class RegistrationQueryDTOValidator: AbstractValidator<RegistrationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the registration list query.
        /// </summary>
        public RegistrationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Kind).InclusiveBetween((byte)RegistrationKind.Family, RegistrationLimits.KindMax).WithMessage(ParishMessages.RegistrationKindInvalid).When(input => input.Kind is not null);
            RuleFor(input => input.Status).InclusiveBetween((byte)RegistrationState.Submitted, RegistrationLimits.StatusMax).WithMessage(ParishMessages.RequestStatusInvalid).When(input => input.Status is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for RegistrationFamilyQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class RegistrationFamilyQueryDTOValidator: AbstractValidator<RegistrationFamilyQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the family picker query.
        /// </summary>
        public RegistrationFamilyQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for RegistrationApproveDTO: the registration and, when given, a valid family. The family is optional (without it a member
    /// registration becomes a one-person family, P61); whether the family is of the parish, and whether a member registration without a family has an address,
    /// are business rules of the procedure (a family registration ignores the family).
    /// </summary>
    public class RegistrationApproveDTOValidator: AbstractValidator<RegistrationApproveDTO>
    {
        /// <summary>
        /// Declares the rules of an approval.
        /// </summary>
        public RegistrationApproveDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.RegistrationInvalid);
            RuleFor(input => input.FamilyId).GreaterThan(0).WithMessage(ParishMessages.FamilyInvalid).When(input => input.FamilyId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for RegistrationRejectDTO: the registration and the reason (required, column size).
    /// </summary>
    public class RegistrationRejectDTOValidator: AbstractValidator<RegistrationRejectDTO>
    {
        /// <summary>
        /// Declares the rules of a rejection.
        /// </summary>
        public RegistrationRejectDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.RegistrationInvalid);
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.RejectionReasonRequired).MaximumLength(RegistrationLimits.ReasonMaxLength).WithMessage(ParishMessages.RegistrationReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for RegistrationLinkDTO: the switch value is required (a missing value is refused, never read as off).
    /// </summary>
    public class RegistrationLinkDTOValidator: AbstractValidator<RegistrationLinkDTO>
    {
        /// <summary>
        /// Declares the rule of the switch.
        /// </summary>
        public RegistrationLinkDTOValidator()
        {
            RuleFor(input => input.IsOpen).NotNull().WithMessage(ParishMessages.RegistrationLinkSwitchRequired);
        }
    }
}
