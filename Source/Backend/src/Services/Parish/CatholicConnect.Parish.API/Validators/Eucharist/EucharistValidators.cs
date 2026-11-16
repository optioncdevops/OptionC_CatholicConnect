namespace CatholicConnect.Parish.API.Validators.Eucharist
{
    /// <summary>
    /// FluentValidation validator for EucharistDTO (add): the shared register, person and optional parents rules, the typed code within its column, the date of the
    /// holy eucharist required and not in the future, and the date of the first reconciliation not after it (the legacy form rule). Whether the code is required
    /// and free, whether the member already has an entry and whether the member is baptised (P31) are rules of the procedure.
    /// </summary>
    public class EucharistDTOValidator: AbstractValidator<EucharistDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public EucharistDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SacramentParentsDTOValidator());
            RuleFor(input => input.Code).MaximumLength(SacramentLimits.CodeMaxLength).WithMessage(ParishMessages.EucharistCodeTooLong);
            RuleFor(input => input.EucharistDate).NotNull().WithMessage(ParishMessages.EucharistDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.EucharistDateInFuture);
            RuleFor(input => input.ReconciliationDate).LessThanOrEqualTo(input => input.EucharistDate).WithMessage(ParishMessages.ReconciliationAfterEucharist).When(input => input.ReconciliationDate is not null && input.EucharistDate is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for EucharistUpdateDTO (update): the add rules and the identifier.
    /// </summary>
    public class EucharistUpdateDTOValidator: AbstractValidator<EucharistUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public EucharistUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new EucharistDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.EucharistInvalid);
        }
    }
}
