using CatholicConnect.Core;

namespace CatholicConnect.DPCommon.Application.Validators.InstitutionCompliance
{
    /// <summary>
    /// FluentValidation validator for InstitutionComplianceQueryDTO: the shared paging rules, a sort column of the whitelist, an owner kind of 1 to 4, a positive type and a
    /// compliance filter of 1 to 3 when given.
    /// </summary>
    public class InstitutionComplianceQueryDTOValidator: AbstractValidator<InstitutionComplianceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the report query.
        /// </summary>
        public InstitutionComplianceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => InstitutionComplianceLimits.SortColumns.Contains(sortBy)).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.SponsorKind).Must(kind => kind is >= (byte)InstitutionSponsorKind.Diocese and <= (byte)InstitutionSponsorKind.IndependentCatholic).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.SponsorKind.HasValue);
            RuleFor(input => input.InstitutionTypeId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.InstitutionTypeId.HasValue);
            RuleFor(input => input.ComplianceStatus).Must(status => status is >= InstitutionComplianceLimits.MinComplianceStatus and <= InstitutionComplianceLimits.MaxComplianceStatus).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.ComplianceStatus.HasValue);
        }
    }
}
