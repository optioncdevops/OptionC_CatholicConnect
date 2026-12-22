namespace CatholicConnect.Diocese.API.Validators.SupportData
{
    /// <summary>
    /// FluentValidation validator for SupportDataKeyDTO (read, delete): the list is one of the ten lists and the row identifier is given. Whether the row belongs to the diocese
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
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.UserRole, (int)SupportDataNode.CircularCategory).WithMessage(DioceseMessages.SupportDataNodeInvalid);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.SupportDataIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SupportDataDTO (add): the list is one of the ten lists and the name is given and, trimmed as the procedure stores it, at most
    /// SupportDataLimits.RoleNameMaxLength characters for a user role ("Name Must Be At Most 50 Characters.") or SupportDataLimits.GeneralListNameMaxLength for a news
    /// or event category, a newsletter publication, a circular issuer or a circular category ("Name Must Be At Most 100 Characters."), and it carries no HTML tag
    /// ("Name Cannot Contain HTML Tags."). Whether the list may be written and whether the name is free are business rules of the service and the procedure.
    /// </summary>
    public class SupportDataDTOValidator: AbstractValidator<SupportDataDTO>
    {
        /// <summary>
        /// Declares the rules of an add.
        /// </summary>
        public SupportDataDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.UserRole, (int)SupportDataNode.CircularCategory).WithMessage(DioceseMessages.SupportDataNodeInvalid);
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.SupportDataNameRequired).Must(name => name.Trim().Length <= SupportDataLimits.RoleNameMaxLength).WithMessage(DioceseMessages.SupportDataNameTooLong).Must(value => !ConversionHelper.HasMarkup(value)).WithMessage(DioceseMessages.NameHasMarkup).When(input => input.SupportDataId == (int)SupportDataNode.UserRole);
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.SupportDataNameRequired).Must(name => name.Trim().Length <= SupportDataLimits.GeneralListNameMaxLength).WithMessage(ReportSettingMessages.SupportDataListNameTooLong).Must(value => !ConversionHelper.HasMarkup(value)).WithMessage(DioceseMessages.NameHasMarkup).When(input => input.SupportDataId != (int)SupportDataNode.UserRole);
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
    /// FluentValidation validator for SupportDataQueryDTO (list): the paging rules of every list and the list is one of the ten lists.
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
            RuleFor(input => input.SupportDataId).InclusiveBetween((int)SupportDataNode.UserRole, (int)SupportDataNode.CircularCategory).WithMessage(DioceseMessages.SupportDataNodeInvalid);
        }
    }
}
