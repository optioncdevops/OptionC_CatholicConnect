namespace CatholicConnect.Diocese.API.Validators.News
{
    /// <summary>
    /// Diocese-only FluentValidation validator for NewsDTO (add). It runs every shared rule of NewsDTOValidator (DPCommon) and adds the two rules of the Diocese portal:
    /// the title may not carry HTML markup, and a new item may not already be expired (ExpiresAt not after now). Registered after the DPCommon validators, so the
    /// Diocese API resolves this one; the Parish and Congregation services keep the shared validator unchanged.
    /// </summary>
    public class DioceseNewsDTOValidator: AbstractValidator<NewsDTO>
    {
        /// <summary>
        /// Declares the shared rules of the news form and the Diocese-only title and expiry rules.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the shared rules).</param>
        public DioceseNewsDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new NewsDTOValidator(userContext));
            RuleFor(input => input.Title).Must(title => !ConversionHelper.HasMarkup(title)).WithMessage(DioceseMessages.TitleHasMarkup);
            RuleFor(input => input.ExpiresAt).Must(expiresAt => expiresAt > DateTimeOffset.UtcNow).WithMessage(DioceseMessages.ExpiresAtInPast).When(input => input.ExpiresAt is not null);
        }
    }

    /// <summary>
    /// Diocese-only FluentValidation validator for NewsUpdateDTO (update): every shared rule of NewsUpdateDTOValidator (DPCommon) and the Diocese title rule. The expiry
    /// rule is not applied on update, so an item that has already expired can still be edited.
    /// </summary>
    public class DioceseNewsUpdateDTOValidator: AbstractValidator<NewsUpdateDTO>
    {
        /// <summary>
        /// Declares the shared rules of the edit form and the Diocese-only title rule.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the shared rules).</param>
        public DioceseNewsUpdateDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new NewsUpdateDTOValidator(userContext));
            RuleFor(input => input.Title).Must(title => !ConversionHelper.HasMarkup(title)).WithMessage(DioceseMessages.TitleHasMarkup);
        }
    }
}
