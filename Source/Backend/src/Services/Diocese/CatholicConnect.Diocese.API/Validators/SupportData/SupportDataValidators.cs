namespace CatholicConnect.Diocese.API.Validators.SupportData
{
    /// <summary>
    /// FluentValidation validator for SupportDataKeyDTO (read, delete): the list is one of the five lists and the row identifier is given. Whether the row belongs to the diocese
    /// is a business rule of the procedure.
    /// </summary>
    public class SupportDataKeyDTOValidator: AbstractValidator<SupportDataKeyDTO>
    {
        /// <summary>
        /// Declares the rules of the key of a row.
        /// </summary>
        public SupportDataKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.UserRole, (int)SupportDataNode.MinistriesRole).WithMessage(DioceseMessages.SupportDataNodeInvalid);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.SupportDataIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupportDataDTO (add): the list is one of the five lists and the name is given and at most SupportDataLimits.RoleNameMaxLength characters.
    /// Whether the list may be written and whether the name is free are business rules of the service and the procedure.
    /// </summary>
    public class SupportDataDTOValidator: AbstractValidator<SupportDataDTO>
    {
        /// <summary>
        /// Declares the rules of an add.
        /// </summary>
        public SupportDataDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.UserRole, (int)SupportDataNode.MinistriesRole).WithMessage(DioceseMessages.SupportDataNodeInvalid);
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.SupportDataNameRequired).MaximumLength(SupportDataLimits.RoleNameMaxLength).WithMessage(DioceseMessages.SupportDataNameTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupportDataUpdateDTO (rename): the rules of an add and the row identifier.
    /// </summary>
    public class SupportDataUpdateDTOValidator: AbstractValidator<SupportDataUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of a rename.
        /// </summary>
        public SupportDataUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SupportDataDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.SupportDataIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupportDataQueryDTO (list): the paging rules of every list and the list is one of the five lists.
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
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.UserRole, (int)SupportDataNode.MinistriesRole).WithMessage(DioceseMessages.SupportDataNodeInvalid);
        }
    }
}
