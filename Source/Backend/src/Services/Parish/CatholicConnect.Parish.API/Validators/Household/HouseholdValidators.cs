namespace CatholicConnect.Parish.API.Validators.Household
{
    /// <summary>
    /// FluentValidation validator for HouseholdBaseDTO (through the add and the edit form): the name and the household's address (the rules of
    /// PhysicalAddressDTOValidator). Whether a state belongs to the country and is required is a business rule of the procedure.
    /// </summary>
    public class HouseholdBaseDTOValidator: AbstractValidator<HouseholdBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public HouseholdBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.HouseholdNameRequired).MaximumLength(HouseholdLimits.NameMaxLength).WithMessage(ParishMessages.HouseholdNameTooLong);
            Include(new PhysicalAddressDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for HouseholdDTO (the add form): the shared rules, at least one family (each a positive id, at most
    /// HouseholdLimits.NewHouseholdMaxFamilies) and a Head of Household. Whether the families are free and the head is eligible is a business rule of the procedure.
    /// </summary>
    public class HouseholdDTOValidator: AbstractValidator<HouseholdDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public HouseholdDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new HouseholdBaseDTOValidator());
            RuleFor(input => input.FamilyIds).NotEmpty().WithMessage(ParishMessages.HouseholdFamiliesRequired)
                .Must(ids => ids.Distinct().Count() <= HouseholdLimits.NewHouseholdMaxFamilies).WithMessage(ParishMessages.HouseholdTooManyFamilies)
                .Must(ids => ids.TrueForAll(id => id > 0)).WithMessage(ParishMessages.FamilyInvalid);
            RuleFor(input => input.HeadMemberId).GreaterThan(0).WithMessage(ParishMessages.HouseholdHeadRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for HouseholdUpdateDTO (the edit form): the household and the shared rules.
    /// </summary>
    public class HouseholdUpdateDTOValidator: AbstractValidator<HouseholdUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public HouseholdUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new HouseholdBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.HouseholdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for HouseholdQueryDTO (the household list): the shared paging, search and sort rules.
    /// </summary>
    public class HouseholdQueryDTOValidator: AbstractValidator<HouseholdQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public HouseholdQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for HouseholdFamilyChoiceQueryDTO (the families picker): the shared paging, search and sort rules.
    /// </summary>
    public class HouseholdFamilyChoiceQueryDTOValidator: AbstractValidator<HouseholdFamilyChoiceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the picker query.
        /// </summary>
        public HouseholdFamilyChoiceQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for HouseholdHeadCandidateQueryDTO (the Head of Household choices): a positive household when given, positive family ids, at
    /// most HouseholdLimits.NewHouseholdMaxFamilies of them.
    /// </summary>
    public class HouseholdHeadCandidateQueryDTOValidator: AbstractValidator<HouseholdHeadCandidateQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the candidates query.
        /// </summary>
        public HouseholdHeadCandidateQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.HouseholdId).GreaterThan(0).WithMessage(ParishMessages.HouseholdInvalid).When(input => input.HouseholdId is not null);
            RuleFor(input => input.FamilyIds)
                .Must(ids => ids.Distinct().Count() <= HouseholdLimits.NewHouseholdMaxFamilies).WithMessage(ParishMessages.HouseholdTooManyFamilies)
                .Must(ids => ids.TrueForAll(id => id > 0)).WithMessage(ParishMessages.FamilyInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for HouseholdFamilyDTO (the Associate Family dialog): a household and a family.
    /// </summary>
    public class HouseholdFamilyDTOValidator: AbstractValidator<HouseholdFamilyDTO>
    {
        /// <summary>
        /// Declares the rules of the dialog.
        /// </summary>
        public HouseholdFamilyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.HouseholdId).GreaterThan(0).WithMessage(ParishMessages.HouseholdInvalid);
            RuleFor(input => input.FamilyId).GreaterThan(0).WithMessage(ParishMessages.FamilyInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for HouseholdFamilyRemoveDTO (the Remove Family Association dialog): the household, the family and the reason.
    /// </summary>
    public class HouseholdFamilyRemoveDTOValidator: AbstractValidator<HouseholdFamilyRemoveDTO>
    {
        /// <summary>
        /// Declares the rules of the dialog.
        /// </summary>
        public HouseholdFamilyRemoveDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new HouseholdFamilyDTOValidator());
            RuleFor(input => input.Reason).Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage(ParishMessages.HouseholdRemoveReasonRequired)
                .MaximumLength(HouseholdLimits.RemoveReasonMaxLength).WithMessage(ParishMessages.HouseholdRemoveReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for HouseholdHeadChangeDTO (the Change Head Of Household dialog): the household and the new head. Whether the member is
    /// eligible is a business rule of the procedure.
    /// </summary>
    public class HouseholdHeadChangeDTOValidator: AbstractValidator<HouseholdHeadChangeDTO>
    {
        /// <summary>
        /// Declares the rules of the dialog.
        /// </summary>
        public HouseholdHeadChangeDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.HouseholdId).GreaterThan(0).WithMessage(ParishMessages.HouseholdInvalid);
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(ParishMessages.HouseholdHeadRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for HouseholdStatusDTO (the Activate and Deactivate actions): the household.
    /// </summary>
    public class HouseholdStatusDTOValidator: AbstractValidator<HouseholdStatusDTO>
    {
        /// <summary>
        /// Declares the rules of the action.
        /// </summary>
        public HouseholdStatusDTOValidator()
        {
            RuleFor(input => input.HouseholdId).GreaterThan(0).WithMessage(ParishMessages.HouseholdInvalid);
        }
    }
}
