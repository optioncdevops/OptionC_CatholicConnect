namespace CatholicConnect.Diocese.API.Validators.ChurchEvent
{
    /// <summary>
    /// Diocese-only FluentValidation validator for ChurchEventDTO (add). It runs every shared rule of ChurchEventDTOValidator (DPCommon) and adds the two rules of the
    /// Diocese portal: the title may not carry HTML markup, and a new event may not already be expired (ExpiresAt not after now). Registered after the DPCommon
    /// validators, so the Diocese API resolves this one; the Parish and Congregation services keep the shared validator unchanged.
    /// </summary>
    public class DioceseChurchEventDTOValidator: AbstractValidator<ChurchEventDTO>
    {
        /// <summary>
        /// Declares the shared rules of the event form and the Diocese-only title and expiry rules.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the shared rules).</param>
        public DioceseChurchEventDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ChurchEventDTOValidator(userContext));
            RuleFor(input => input.Title).Must(title => !ConversionHelper.HasMarkup(title)).WithMessage(DioceseMessages.TitleHasMarkup);
            RuleFor(input => input.ExpiresAt).Must(expiresAt => expiresAt > DateTimeOffset.UtcNow).WithMessage(DioceseMessages.ExpiresAtInPast).When(input => input.ExpiresAt is not null);
        }
    }

    /// <summary>
    /// Diocese-only FluentValidation validator for ChurchEventUpdateDTO (update): every shared rule of ChurchEventUpdateDTOValidator (DPCommon) and the Diocese title rule.
    /// The expiry rule is not applied on update, so an event that has already expired can still be edited.
    /// </summary>
    public class DioceseChurchEventUpdateDTOValidator: AbstractValidator<ChurchEventUpdateDTO>
    {
        /// <summary>
        /// Declares the shared rules of the edit form and the Diocese-only title rule.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the shared rules).</param>
        public DioceseChurchEventUpdateDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ChurchEventUpdateDTOValidator(userContext));
            RuleFor(input => input.Title).Must(title => !ConversionHelper.HasMarkup(title)).WithMessage(DioceseMessages.TitleHasMarkup);
        }
    }
}
