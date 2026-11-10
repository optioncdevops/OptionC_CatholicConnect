namespace CatholicConnect.ParishAcutis.API.Validators.SupportData
{
    /// <summary>
    /// FluentValidation validator for SupportDataKeyDTO (get by id and delete): the node is one of the four lists and the identifier is given.
    /// </summary>
    public class SupportDataKeyDTOValidator: AbstractValidator<SupportDataKeyDTO>
    {
        /// <summary>
        /// Declares the rules of the key.
        /// </summary>
        public SupportDataKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.DioceseRole, (int)SupportDataNode.State).WithMessage(ParishAcutisMessages.SupportDataNodeInvalid);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.SupportDataIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupportDataDTO (add): the node, the name (required, at most the column size of the node: 50 for a role, 60 for a
    /// country or a state) and, for a state, the country. Whether the name is free and the country exists are business rules of the procedure.
    /// </summary>
    public class SupportDataDTOValidator: AbstractValidator<SupportDataDTO>
    {
        /// <summary>
        /// Declares the rules of the add modal.
        /// </summary>
        public SupportDataDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.DioceseRole, (int)SupportDataNode.State).WithMessage(ParishAcutisMessages.SupportDataNodeInvalid);
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishAcutisMessages.SupportDataNameRequired);
            RuleFor(input => input.Name).MaximumLength(SupportDataLimits.RoleNameMaxLength).WithMessage(ParishAcutisMessages.SupportDataNameTooLong).When(input => input.SupportDataId is (int)SupportDataNode.DioceseRole or (int)SupportDataNode.ParishRole);
            RuleFor(input => input.Name).MaximumLength(SupportDataLimits.CountryNameMaxLength).WithMessage(ParishAcutisMessages.SupportDataNameTooLong).When(input => input.SupportDataId == (int)SupportDataNode.Country);
            RuleFor(input => input.Name).MaximumLength(SupportDataLimits.StateNameMaxLength).WithMessage(ParishAcutisMessages.SupportDataNameTooLong).When(input => input.SupportDataId == (int)SupportDataNode.State);
            RuleFor(input => input.CountryId).NotNull().WithMessage(ParishAcutisMessages.StateCountryRequired).GreaterThan(0).WithMessage(ParishAcutisMessages.StateCountryRequired).When(input => input.SupportDataId == (int)SupportDataNode.State);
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
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.SupportDataIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupportDataQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator), the node and the
    /// optional country filter.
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
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.DioceseRole, (int)SupportDataNode.State).WithMessage(ParishAcutisMessages.SupportDataNodeInvalid);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(ParishAcutisMessages.CountryRequired).When(input => input.CountryId is not null);
        }
    }
}
