namespace CatholicConnect.Parish.API.Validators.Ministry
{
    /// <summary>
    /// FluentValidation validator for MinistryDTO: the rules an add and an update of a council, association or community share (the name required and within
    /// its column, the establishment date required and not in the future, the three texts within their columns). Whether the name is free for the kind in the
    /// parish is a rule of the procedure.
    /// </summary>
    public class MinistryDTOValidator: AbstractValidator<MinistryDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public MinistryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.MinistryNameRequired).MaximumLength(MinistryLimits.NameMaxLength).WithMessage(ParishMessages.MinistryNameTooLong);
            RuleFor(input => input.EstablishedOn).NotNull().WithMessage(ParishMessages.EstablishmentDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.EstablishmentDateInFuture);
            RuleFor(input => input.Vision).MaximumLength(MinistryLimits.TextMaxLength).WithMessage(ParishMessages.VisionTooLong);
            RuleFor(input => input.Mission).MaximumLength(MinistryLimits.TextMaxLength).WithMessage(ParishMessages.MissionTooLong);
            RuleFor(input => input.Description).MaximumLength(MinistryLimits.TextMaxLength).WithMessage(ParishMessages.DescriptionTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MinistryUpdateDTO: the shared rules and the identifier.
    /// </summary>
    public class MinistryUpdateDTOValidator: AbstractValidator<MinistryUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public MinistryUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MinistryDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.MinistryInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MinistryQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class MinistryQueryDTOValidator: AbstractValidator<MinistryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public MinistryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for MinistryMemberQueryDTO: the ministry and the shared paging, search and sort rules (used by the ministry controllers of the
    /// three kinds and by MyMinistryController.GetMyMinistryMembers).
    /// </summary>
    public class MinistryMemberQueryDTOValidator: AbstractValidator<MinistryMemberQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the members query.
        /// </summary>
        public MinistryMemberQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.MinistryId).GreaterThan(0).WithMessage(ParishMessages.MinistryInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MinistryMemberBaseDTO: the rules an add and an update of a member share (a member type of the list, a person, a role, the date
    /// of joining required and not in the future, the status 1 to 3, the exit date required with the Exit status and only then, not in the future and not before the
    /// date of joining). Whether the person is of the type in the parish, the role is active, the joining is not before the establishment date and the role is free
    /// are rules of the procedure.
    /// </summary>
    public class MinistryMemberBaseDTOValidator: AbstractValidator<MinistryMemberBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public MinistryMemberBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PersonType).Must(type => InstitutionPersonType.All.Contains(type)).WithMessage(ParishMessages.PersonTypeInvalid);
            RuleFor(input => input.PersonId).GreaterThan(0).WithMessage(ParishMessages.PersonRequired);
            RuleFor(input => input.ManagementRoleId).GreaterThan(0).WithMessage(ParishMessages.ManagementRoleRequired);
            RuleFor(input => input.DateFrom).NotNull().WithMessage(ParishMessages.JoiningDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.JoiningDateInFuture);
            RuleFor(input => input.Status).InclusiveBetween(MinistryMemberStatus.Active, MinistryMemberStatus.Exit).WithMessage(ParishMessages.RequestStatusInvalid);
            RuleFor(input => input.DateTo).NotNull().WithMessage(ParishMessages.ExitDateRequired).When(input => input.Status == MinistryMemberStatus.Exit);
            RuleFor(input => input.DateTo).Null().WithMessage(ParishMessages.ExitDateNotAllowed).When(input => input.Status != MinistryMemberStatus.Exit);
            RuleFor(input => input.DateTo).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.ExitDateInFuture).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.ExitBeforeJoining).When(input => input.DateTo is not null && input.Status == MinistryMemberStatus.Exit);
        }
    }

    /// <summary>
    /// FluentValidation validator for MinistryMemberDTO (add): the shared rules and the ministry.
    /// </summary>
    public class MinistryMemberDTOValidator: AbstractValidator<MinistryMemberDTO>
    {
        /// <summary>
        /// Declares the rules of the add dialog.
        /// </summary>
        public MinistryMemberDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MinistryMemberBaseDTOValidator());
            RuleFor(input => input.MinistryId).GreaterThan(0).WithMessage(ParishMessages.MinistryInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MinistryMemberUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class MinistryMemberUpdateDTOValidator: AbstractValidator<MinistryMemberUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit dialog.
        /// </summary>
        public MinistryMemberUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MinistryMemberBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.MinistryMemberInvalid);
        }
    }
}
