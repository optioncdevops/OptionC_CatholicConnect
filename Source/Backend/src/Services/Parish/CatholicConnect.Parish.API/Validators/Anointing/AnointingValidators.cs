namespace CatholicConnect.Parish.API.Validators.Anointing
{
    /// <summary>
    /// FluentValidation validator for AnointingDTO (add): the shared register and person rules, the typed code within its column, the date of the anointing
    /// required and not in the future, the parish or hospital within its column and the date of the Mass not in the future (the legacy form rules). Whether the code
    /// is required and free and whether the member is already anointed on that date are rules of the procedure.
    /// </summary>
    public class AnointingDTOValidator: AbstractValidator<AnointingDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public AnointingDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new SacramentEntryDTOValidator());
            RuleFor(input => input.Code).MaximumLength(SacramentLimits.CodeMaxLength).WithMessage(ParishMessages.AnointingCodeTooLong);
            RuleFor(input => input.AnointingDate).NotNull().WithMessage(ParishMessages.AnointingDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.AnointingDateInFuture);
            RuleFor(input => input.Location).MaximumLength(SacramentLimits.PersonNameMaxLength).WithMessage(ParishMessages.AnointingLocationTooLong);
            RuleFor(input => input.MassDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.MassDateInFuture).When(input => input.MassDate is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for AnointingUpdateDTO (update): the add rules and the identifier.
    /// </summary>
    public class AnointingUpdateDTOValidator: AbstractValidator<AnointingUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public AnointingUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AnointingDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.AnointingInvalid);
        }
    }
}
