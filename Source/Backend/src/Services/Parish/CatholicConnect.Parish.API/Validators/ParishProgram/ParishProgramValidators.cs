namespace CatholicConnect.Parish.API.Validators.ParishProgram
{
    /// <summary>
    /// FluentValidation validator for ParishProgramDTO: the rules an add and an update share (the name required and within its column, the establishment date
    /// required (a pending program may start later, as in the legacy form), the status 1 to 3, the three texts within their columns). Whether the name is free in
    /// the parish is a rule of the procedure.
    /// </summary>
    public class ParishProgramDTOValidator: AbstractValidator<ParishProgramDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public ParishProgramDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.ProgramNameRequired).MaximumLength(ParishProgramLimits.NameMaxLength).WithMessage(ParishMessages.ProgramNameTooLong);
            RuleFor(input => input.EstablishedOn).NotNull().WithMessage(ParishMessages.EstablishmentDateRequired);
            RuleFor(input => input.Status).InclusiveBetween(ParishProgramStatus.Pending, ParishProgramStatus.Completed).WithMessage(ParishMessages.RequestStatusInvalid);
            RuleFor(input => input.Vision).MaximumLength(ParishProgramLimits.TextMaxLength).WithMessage(ParishMessages.VisionTooLong);
            RuleFor(input => input.Mission).MaximumLength(ParishProgramLimits.TextMaxLength).WithMessage(ParishMessages.MissionTooLong);
            RuleFor(input => input.Description).MaximumLength(ParishProgramLimits.TextMaxLength).WithMessage(ParishMessages.DescriptionTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishProgramUpdateDTO: the shared rules and the identifier.
    /// </summary>
    public class ParishProgramUpdateDTOValidator: AbstractValidator<ParishProgramUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public ParishProgramUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ParishProgramDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.ProgramInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishProgramQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class ParishProgramQueryDTOValidator: AbstractValidator<ParishProgramQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ParishProgramQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
