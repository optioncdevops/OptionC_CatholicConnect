namespace CatholicConnect.Parish.API.Validators.InstitutionMember
{
    /// <summary>
    /// FluentValidation validator for InstitutionMemberBaseDTO: the rules an add and an update of an office bearer share (a member type of the list, a person, a
    /// role, Date From required and not in the future, Date To not before Date From and not in the future). Whether the person is of the type in the parish,
    /// the role is active, Date From is not before the establishment date and the office is free are rules of the procedure.
    /// </summary>
    public class InstitutionMemberBaseDTOValidator: AbstractValidator<InstitutionMemberBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public InstitutionMemberBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PersonType).Must(type => InstitutionPersonType.All.Contains(type)).WithMessage(ParishMessages.PersonTypeInvalid);
            RuleFor(input => input.PersonId).GreaterThan(0).WithMessage(ParishMessages.PersonRequired);
            RuleFor(input => input.ManagementRoleId).GreaterThan(0).WithMessage(ParishMessages.ManagementRoleRequired);
            RuleFor(input => input.DateFrom).NotNull().WithMessage(ParishMessages.DateFromRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.DateFromInFuture);
            RuleFor(input => input.DateTo).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.DateToInFuture).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.DateToBeforeDateFrom).When(input => input.DateTo is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionMemberDTO (add): the shared rules and the institution.
    /// </summary>
    public class InstitutionMemberDTOValidator: AbstractValidator<InstitutionMemberDTO>
    {
        /// <summary>
        /// Declares the rules of the add dialog.
        /// </summary>
        public InstitutionMemberDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new InstitutionMemberBaseDTOValidator());
            RuleFor(input => input.InstitutionId).GreaterThan(0).WithMessage(ParishMessages.InstitutionInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionMemberUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class InstitutionMemberUpdateDTOValidator: AbstractValidator<InstitutionMemberUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit dialog.
        /// </summary>
        public InstitutionMemberUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new InstitutionMemberBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.InstitutionMemberInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PersonSearchQueryDTO: the shared paging and search rules and a member type of the list.
    /// </summary>
    public class PersonSearchQueryDTOValidator: AbstractValidator<PersonSearchQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the picker query.
        /// </summary>
        public PersonSearchQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PersonType).Must(type => InstitutionPersonType.All.Contains(type)).WithMessage(ParishMessages.PersonTypeInvalid);
        }
    }
}
