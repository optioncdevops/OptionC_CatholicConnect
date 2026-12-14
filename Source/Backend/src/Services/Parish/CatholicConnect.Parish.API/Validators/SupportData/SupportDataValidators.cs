namespace CatholicConnect.Parish.API.Validators.SupportData
{
    /// <summary>
    /// FluentValidation validator for SupportDataKeyDTO (get by id and delete): the node is one of the eight lists and the identifier is given.
    /// </summary>
    public class SupportDataKeyDTOValidator: AbstractValidator<SupportDataKeyDTO>
    {
        /// <summary>
        /// Declares the rules of the key.
        /// </summary>
        public SupportDataKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.SongCategory, (int)SupportDataNode.NewsletterCategory).WithMessage(ParishMessages.SupportDataNodeInvalid);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.SupportDataIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupportDataDTO (add): the node, the name (required, at most the column size of the node: 50 for a role, 100 for
    /// the other lists) and, for a program, the study level. Whether the name is free and the study level belongs to the parish are business rules of
    /// the procedure.
    /// </summary>
    public class SupportDataDTOValidator: AbstractValidator<SupportDataDTO>
    {
        /// <summary>
        /// Declares the rules of the add modal.
        /// </summary>
        public SupportDataDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.SongCategory, (int)SupportDataNode.NewsletterCategory).WithMessage(ParishMessages.SupportDataNodeInvalid);
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.SupportDataNameRequired);
            RuleFor(input => input.Name).MaximumLength(SupportDataLimits.RoleNameMaxLength).WithMessage(ParishMessages.SupportDataNameTooLong).When(input => input.SupportDataId == (int)SupportDataNode.UserRole);
            RuleFor(input => input.Name).MaximumLength(SupportDataLimits.NameMaxLength).WithMessage(ParishMessages.SupportDataNameTooLong).When(input => input.SupportDataId != (int)SupportDataNode.UserRole);
            RuleFor(input => input.StudyLevelId).NotNull().WithMessage(ParishMessages.ProgramStudyLevelRequired).GreaterThan(0).WithMessage(ParishMessages.ProgramStudyLevelRequired).When(input => input.SupportDataId == (int)SupportDataNode.Program);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupportDataUpdateDTO (update): the rules of the add modal plus the identifier.
    /// </summary>
    public class SupportDataUpdateDTOValidator: AbstractValidator<SupportDataUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit modal.
        /// </summary>
        public SupportDataUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SupportDataDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.SupportDataIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupportDataQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator), the node and the
    /// optional study level filter.
    /// </summary>
    public class SupportDataQueryDTOValidator: AbstractValidator<SupportDataQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public SupportDataQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.SongCategory, (int)SupportDataNode.NewsletterCategory).WithMessage(ParishMessages.SupportDataNodeInvalid);
            RuleFor(input => input.StudyLevelId).GreaterThan(0).WithMessage(ParishMessages.ProgramStudyLevelRequired).When(input => input.StudyLevelId is not null);
        }
    }
}
