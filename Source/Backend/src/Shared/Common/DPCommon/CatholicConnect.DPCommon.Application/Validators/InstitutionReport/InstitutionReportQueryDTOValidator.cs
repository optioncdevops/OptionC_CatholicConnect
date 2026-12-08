using CatholicConnect.Core;

namespace CatholicConnect.DPCommon.Application.Validators.InstitutionReport
{
    /// <summary>
    /// FluentValidation validator for InstitutionReportQueryDTO (the Institutions report of the Diocese, Parish and Congregation portals, phase IN4): the shared paging, search and
    /// sort rules, the sort whitelist of dbo.usp_InstitutionReport_Get, an owner kind of 1 to 4, positive type and parish identifiers and a parish relation of 1 to 3.
    /// </summary>
    public class InstitutionReportQueryDTOValidator: AbstractValidator<InstitutionReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the report query.
        /// </summary>
        public InstitutionReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => InstitutionReportLimits.SortColumns.Contains(sortBy)).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.SponsorKind).Must(kind => kind is >= (byte)InstitutionSponsorKind.Diocese and <= (byte)InstitutionSponsorKind.IndependentCatholic).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.SponsorKind.HasValue);
            RuleFor(input => input.InstitutionTypeId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.InstitutionTypeId.HasValue);
            RuleFor(input => input.LocatedInParishId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.LocatedInParishId.HasValue);
            RuleFor(input => input.ParishRelation).Must(relation => relation is >= InstitutionReportLimits.MinParishRelation and <= InstitutionReportLimits.MaxParishRelation).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.ParishRelation.HasValue);
        }
    }
}
