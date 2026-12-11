namespace CatholicConnect.ParishAcutis.API.Validators.Organization
{
    /// <summary>
    /// FluentValidation validator for the EDCommon CfrOrganizationDTO (OrganizationCfrSyncController): the organisation must be a positive id (the service answers 404
    /// when it does not exist). The rules and texts are Donor's (its CfrSyncValidators), because the same EDCommon service runs behind both.
    /// </summary>
    public class OrganizationCfrOrganizationDTOValidator: AbstractValidator<EdCfrOrganizationDTO>
    {
        /// <summary>
        /// Declares the rule of every CFR sync request.
        /// </summary>
        public OrganizationCfrOrganizationDTOValidator()
        {
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(EdCommonMessages.CfrSyncOrganizationInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for the EDCommon CfrEnableDTO: the organisation rule of OrganizationCfrOrganizationDTOValidator; the switch is a boolean and needs no rule; the
    /// product, when given, must be Event or Donor (an absent product means both).
    /// </summary>
    public class OrganizationCfrEnableDTOValidator: AbstractValidator<EdCfrEnableDTO>
    {
        /// <summary>
        /// Includes the organisation rule and declares the product rule.
        /// </summary>
        public OrganizationCfrEnableDTOValidator()
        {
            Include(new OrganizationCfrOrganizationDTOValidator());
            RuleFor(input => input.ProductId).Must(productId => Enum.IsDefined((EdApp)productId!.Value)).WithMessage(EdCommonMessages.CfrSyncProductInvalid).When(input => input.ProductId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for the EDCommon CfrSyncRunDTO: the organisation rule, and the chosen users, when given, are positive ids and at most
    /// CfrSyncLimits.MaxUserIdsPerRun.
    /// </summary>
    public class OrganizationCfrSyncRunDTOValidator: AbstractValidator<EdCfrSyncRunDTO>
    {
        /// <summary>
        /// Includes the organisation rule and declares the rules of the user list.
        /// </summary>
        public OrganizationCfrSyncRunDTOValidator()
        {
            Include(new OrganizationCfrOrganizationDTOValidator());
            RuleFor(input => input.UserIds).Must(ids => ids!.Count <= EdCfrSyncLimits.MaxUserIdsPerRun && ids.All(id => id > 0)).WithMessage(EdCommonMessages.CfrSyncUsersInvalid).When(input => input.UserIds is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for the EDCommon CfrSyncListQueryDTO: the paging, search and sort rules of PagedQueryDTOValidator, the organisation must be a positive id
    /// and the status tab, when given, must be a known status.
    /// </summary>
    public class OrganizationCfrSyncListQueryDTOValidator: AbstractValidator<EdCfrSyncListQueryDTO>
    {
        /// <summary>
        /// Includes the paging rules and declares the organisation and status rules.
        /// </summary>
        public OrganizationCfrSyncListQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(EdCommonMessages.CfrSyncOrganizationInvalid);
            RuleFor(input => input.Status).IsInEnum().WithMessage(EdCommonMessages.CfrSyncStatusInvalid).When(input => input.Status is not null);
        }
    }
}
