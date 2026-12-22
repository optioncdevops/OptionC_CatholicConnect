namespace CatholicConnect.Diocese.API.Validators.Newsletter
{
    /// <summary>
    /// Diocese-only FluentValidation validator for NewsletterDTO (add). It runs every shared rule of NewsletterDTOValidator (DPCommon) and adds the two rules of the
    /// Diocese portal: the title may not carry HTML markup, and a new issue may not already be expired (ExpiresAt not after now). Registered after the DPCommon
    /// validators, so the Diocese API resolves this one; the Parish and Congregation services keep the shared validator unchanged.
    /// </summary>
    public class DioceseNewsletterDTOValidator: AbstractValidator<NewsletterDTO>
    {
        /// <summary>
        /// Declares the shared rules of the newsletter form and the Diocese-only title and expiry rules.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the shared rules).</param>
        public DioceseNewsletterDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new NewsletterDTOValidator(userContext));
            RuleFor(input => input.Title).Must(title => !ConversionHelper.HasMarkup(title)).WithMessage(DioceseMessages.TitleHasMarkup);
            RuleFor(input => input.ExpiresAt).Must(expiresAt => expiresAt > DateTimeOffset.UtcNow).WithMessage(DioceseMessages.ExpiresAtInPast).When(input => input.ExpiresAt is not null);
        }
    }

    /// <summary>
    /// Diocese-only FluentValidation validator for NewsletterUpdateDTO (update): every shared rule of NewsletterUpdateDTOValidator (DPCommon) and the Diocese title rule.
    /// The expiry rule is not applied on update, so an issue that has already expired can still be edited.
    /// </summary>
    public class DioceseNewsletterUpdateDTOValidator: AbstractValidator<NewsletterUpdateDTO>
    {
        /// <summary>
        /// Declares the shared rules of the edit form and the Diocese-only title rule.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the shared rules).</param>
        public DioceseNewsletterUpdateDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new NewsletterUpdateDTOValidator(userContext));
            RuleFor(input => input.Title).Must(title => !ConversionHelper.HasMarkup(title)).WithMessage(DioceseMessages.TitleHasMarkup);
        }
    }
}
