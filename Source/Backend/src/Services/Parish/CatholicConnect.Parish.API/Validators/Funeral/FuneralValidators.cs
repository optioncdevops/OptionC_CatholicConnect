namespace CatholicConnect.Parish.API.Validators.Funeral
{
    /// <summary>
    /// FluentValidation validator for FuneralDTO (add): the shared register and person rules, the typed code within its column, the date of death required and not
    /// in the future, the place of death required, the cause of death, the spouse and the burial place within their columns, and the date of burial required, not
    /// in the future and not before the death (the legacy form rules). Whether the code is required and free and whether the member already has a funeral are
    /// rules of the procedure.
    /// </summary>
    public class FuneralDTOValidator: AbstractValidator<FuneralDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public FuneralDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SacramentEntryDTOValidator());
            RuleFor(input => input.Code).MaximumLength(SacramentLimits.CodeMaxLength).WithMessage(ParishMessages.FuneralCodeTooLong);
            RuleFor(input => input.DateOfDeath).NotNull().WithMessage(ParishMessages.DeathDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.DeathDateInFuture);
            RuleFor(input => input.PlaceOfDeath).NotEmpty().WithMessage(ParishMessages.PlaceOfDeathRequired).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.FuneralTextTooLong);
            RuleFor(input => input.CauseOfDeath).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.FuneralTextTooLong);
            RuleFor(input => input.SpouseName).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.FuneralTextTooLong);
            RuleFor(input => input.BurialPlace).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.FuneralTextTooLong);
            RuleFor(input => input.BurialDate).NotNull().WithMessage(ParishMessages.BurialDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.BurialDateInFuture);
            RuleFor(input => input.BurialDate).GreaterThanOrEqualTo(input => input.DateOfDeath).WithMessage(ParishMessages.BurialBeforeDeath).When(input => input.BurialDate is not null && input.DateOfDeath is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for FuneralUpdateDTO (update): the add rules and the identifier.
    /// </summary>
    public class FuneralUpdateDTOValidator: AbstractValidator<FuneralUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public FuneralUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new FuneralDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.FuneralInvalid);
        }
    }
}
