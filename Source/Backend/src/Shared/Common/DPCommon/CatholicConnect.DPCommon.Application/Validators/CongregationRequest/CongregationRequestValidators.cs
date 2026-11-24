namespace CatholicConnect.DPCommon.Application.Validators.CongregationRequest
{
    /// <summary>
    /// FluentValidation validator for CongregationRequestDTO (the Request New Congregation dialog): the name is required and every text fits its column; a website is
    /// an absolute http or https address; the canonical right and the form are required (1 or 2, the values of the Acutis CongregationBaseDTOValidator). Clerical Or
    /// Lay depends on the type, which comes from the menu and not from the body, so CongregationRequestService.AddAsync checks it (required for men, not allowed for
    /// women). A duplicate pending request and a congregation already present are business rules of the procedure (-99, -98).
    /// </summary>
    public class CongregationRequestDTOValidator: AbstractValidator<CongregationRequestDTO>
    {
        /// <summary>
        /// Declares the rules of the Request New Congregation dialog.
        /// </summary>
        public CongregationRequestDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DPCommonMessages.CongregationNameRequired).MaximumLength(CongregationLimits.NameMaxLength).WithMessage(DPCommonMessages.CongregationNameTooLong);
            RuleFor(input => input.Abbreviation).MaximumLength(CongregationLimits.AbbreviationMaxLength).WithMessage(DPCommonMessages.AbbreviationTooLong);
            RuleFor(input => input.ProvinceName).MaximumLength(CongregationLimits.ProvinceNameMaxLength).WithMessage(DPCommonMessages.ProvinceNameTooLong);
            RuleFor(input => input.Website).MaximumLength(CongregationLimits.WebsiteMaxLength).WithMessage(DPCommonMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(DPCommonMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
            RuleFor(input => input.Notes).MaximumLength(CongregationLimits.RequestNotesMaxLength).WithMessage(DPCommonMessages.RequestNotesTooLong);
            RuleFor(input => input.CanonicalRight).Must(right => right is (byte)CongregationCanonicalRight.Pontifical or (byte)CongregationCanonicalRight.Diocesan).WithMessage(DPCommonMessages.CanonicalRightRequired);
            RuleFor(input => input.InstituteForm).Must(form => form is (byte)CongregationInstituteForm.ReligiousInstitute or (byte)CongregationInstituteForm.SocietyOfApostolicLife).WithMessage(DPCommonMessages.InstituteFormRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationRequestIdDTO (the Withdraw action): the request is given. Whether it is the diocese's, of the menu's type and still
    /// pending are business rules of the procedure.
    /// </summary>
    public class CongregationRequestIdDTOValidator: AbstractValidator<CongregationRequestIdDTO>
    {
        /// <summary>
        /// Declares the rules of the withdrawal.
        /// </summary>
        public CongregationRequestIdDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.RequestIdRequired);
        }
    }
}
