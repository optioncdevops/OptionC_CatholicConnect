namespace CatholicConnect.Diocese.API.Validators.Circular
{
    /// <summary>
    /// Diocese-only FluentValidation validator for CircularDTO (add). It runs every shared rule of CircularDTOValidator (DPCommon) and adds the two rules of the Diocese
    /// portal: the title may not carry HTML markup, and a new circular may not already be expired (ExpiresAt not after now). Registered after the DPCommon validators, so
    /// the Diocese API resolves this one; the Parish and Congregation services keep the shared validator unchanged.
    /// </summary>
    public class DioceseCircularDTOValidator: AbstractValidator<CircularDTO>
    {
        /// <summary>
        /// Declares the shared rules of the circular form and the Diocese-only title and expiry rules.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the shared rules).</param>
        public DioceseCircularDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CircularDTOValidator(userContext));
            RuleFor(input => input.Title).Must(title => !ConversionHelper.HasMarkup(title)).WithMessage(DioceseMessages.TitleHasMarkup);
            RuleFor(input => input.ExpiresAt).Must(expiresAt => expiresAt > DateTimeOffset.UtcNow).WithMessage(DioceseMessages.ExpiresAtInPast).When(input => input.ExpiresAt is not null);
        }
    }

    /// <summary>
    /// Diocese-only FluentValidation validator for CircularUpdateDTO (update): every shared rule of CircularUpdateDTOValidator (DPCommon) and the Diocese title rule. The
    /// expiry rule is not applied on update, so a circular that has already expired can still be edited.
    /// </summary>
    public class DioceseCircularUpdateDTOValidator: AbstractValidator<CircularUpdateDTO>
    {
        /// <summary>
        /// Declares the shared rules of the edit form and the Diocese-only title rule.
        /// </summary>
        /// <param name="userContext">The signed-in user (passed to the shared rules).</param>
        public DioceseCircularUpdateDTOValidator(UserContextData userContext)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CircularUpdateDTOValidator(userContext));
            RuleFor(input => input.Title).Must(title => !ConversionHelper.HasMarkup(title)).WithMessage(DioceseMessages.TitleHasMarkup);
        }
    }
}
