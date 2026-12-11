namespace CatholicConnect.Parish.API.Validators.SacramentalRecord
{
    /// <summary>
    /// FluentValidation validator for SacramentalRecordQueryDTO (the Sacramental Records page): a member filter, when given, is a positive identifier. Whether
    /// the caller may see that member is decided by the procedure.
    /// </summary>
    public class SacramentalRecordQueryDTOValidator: AbstractValidator<SacramentalRecordQueryDTO>
    {
        /// <summary>
        /// Declares the rule of the member filter.
        /// </summary>
        public SacramentalRecordQueryDTOValidator()
        {
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(ParishMessages.MemberInvalid).When(input => input.MemberId is not null);
        }
    }
}
