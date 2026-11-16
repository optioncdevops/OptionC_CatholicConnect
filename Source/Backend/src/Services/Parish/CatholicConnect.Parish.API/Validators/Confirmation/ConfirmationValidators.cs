namespace CatholicConnect.Parish.API.Validators.Confirmation
{
    /// <summary>
    /// FluentValidation validator for ConfirmationDTO (add): the shared register, person and optional parents rules, the typed code, the confirmation name and the
    /// sponsor within their columns, and the date of the confirmation required and not in the future. The sponsor is optional (canon 892: "insofar as possible";
    /// optional in the legacy form). Whether the code is required and free, whether the member already has an entry and whether the member is baptised (P31) are
    /// rules of the procedure.
    /// </summary>
    public class ConfirmationDTOValidator: AbstractValidator<ConfirmationDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public ConfirmationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SacramentParentsDTOValidator());
            RuleFor(input => input.Code).MaximumLength(SacramentLimits.CodeMaxLength).WithMessage(ParishMessages.ConfirmationCodeTooLong);
            RuleFor(input => input.ConfirmationName).MaximumLength(SacramentLimits.NameMaxLength).WithMessage(ParishMessages.ConfirmationNameTooLong);
            RuleFor(input => input.ConfirmationDate).NotNull().WithMessage(ParishMessages.ConfirmationDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.ConfirmationDateInFuture);
            RuleFor(input => input.SponsorName).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.SponsorNameTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ConfirmationUpdateDTO (update): the add rules and the identifier.
    /// </summary>
    public class ConfirmationUpdateDTOValidator: AbstractValidator<ConfirmationUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public ConfirmationUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ConfirmationDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.ConfirmationInvalid);
        }
    }
}
