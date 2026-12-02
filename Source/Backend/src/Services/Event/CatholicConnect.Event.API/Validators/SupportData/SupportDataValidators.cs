namespace CatholicConnect.Event.API.Validators.SupportData
{
    /// <summary>
    /// FluentValidation validator for SupportDataKeyDTO (get by id and delete): the node is one of the nine lists and the identifier is given.
    /// </summary>
    public class SupportDataKeyDTOValidator: AbstractValidator<SupportDataKeyDTO>
    {
        /// <summary>
        /// Declares the rules of the key.
        /// </summary>
        public SupportDataKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.NodeId).InclusiveBetween((int)SupportDataNode.Location, (int)SupportDataNode.ContactCategory).WithMessage(EventMessages.SupportDataNodeInvalid);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(EventMessages.SupportDataIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupportDataDTO (add and update): the node and the name (required, at most the column size, letters, spaces and
    /// the apostrophe, hyphen, ampersand and period); the name messages name the node ("Location is required.", SupportDataNodeName). Whether the name is free is a business rule of the procedure.
    /// </summary>
    public class SupportDataDTOValidator: AbstractValidator<SupportDataDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SupportDataDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.NodeId).InclusiveBetween((int)SupportDataNode.Location, (int)SupportDataNode.ContactCategory).WithMessage(EventMessages.SupportDataNodeInvalid);
            RuleFor(input => input.Name).NotEmpty().WithMessage(input => string.Format(CultureInfo.InvariantCulture, EventMessages.SupportDataNameRequired, SupportDataNodeName.Map.GetValueOrDefault(input.NodeId, SupportDataNodeName.Default))).MaximumLength(SupportDataLimits.NameMaxLength).WithMessage(input => string.Format(CultureInfo.InvariantCulture, EventMessages.SupportDataNameTooLong, SupportDataNodeName.Map.GetValueOrDefault(input.NodeId, SupportDataNodeName.Default))).Matches(SupportDataLimits.NamePattern).WithMessage(input => string.Format(CultureInfo.InvariantCulture, EventMessages.SupportDataNameInvalid, SupportDataNodeName.Map.GetValueOrDefault(input.NodeId, SupportDataNodeName.Default)));
        }
    }

    /// <summary>
    /// FluentValidation validator for SupportDataQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator) and the node.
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
            RuleFor(input => input.NodeId).InclusiveBetween((int)SupportDataNode.Location, (int)SupportDataNode.ContactCategory).WithMessage(EventMessages.SupportDataNodeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CountryQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class CountryQueryDTOValidator: AbstractValidator<CountryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the country list query.
        /// </summary>
        public CountryQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for StateQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator) and the optional country filter.
    /// </summary>
    public class StateQueryDTOValidator: AbstractValidator<StateQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the state list query.
        /// </summary>
        public StateQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(EventMessages.CountryIdInvalid).When(input => input.CountryId is not null);
        }
    }
}
