namespace CatholicConnect.Diocese.API.Validators.ParishNotification
{
    /// <summary>
    /// FluentValidation validator for ParishNotificationDTO (send): the title required within the Diocese.ParishNotification column, the plain text required within 2,000 characters, both dates (the end date not before the start date and not before today on the server clock: a notification is only sent, never edited, so it may not be over already), the title without HTML markup, at least
    /// one of the administrators and the staff, the scope 1 to 3, the vicariate for scope 2 and one to 500 parishes for scope 3. Whether the vicariate and the parishes are the diocese's and
    /// whether any user matches are business rules of the procedure.
    /// </summary>
    public class ParishNotificationDTOValidator: AbstractValidator<ParishNotificationDTO>
    {
        /// <summary>
        /// Declares the rules of the send form.
        /// </summary>
        public ParishNotificationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(DioceseMessages.ParishNotificationTitleRequired).MaximumLength(ParishNotificationLimits.TitleMaxLength).WithMessage(DioceseMessages.ParishNotificationTitleTooLong).Must(value => !ConversionHelper.HasMarkup(value)).WithMessage(DioceseMessages.TitleHasMarkup);
            RuleFor(input => input.Content).NotEmpty().WithMessage(DioceseMessages.ParishNotificationContentRequired).MaximumLength(ParishNotificationLimits.ContentMaxLength).WithMessage(DioceseMessages.ParishNotificationContentTooLong);
            RuleFor(input => input.StartDate).NotNull().WithMessage(DioceseMessages.ParishNotificationStartDateRequired);
            RuleFor(input => input.EndDate).NotNull().WithMessage(DioceseMessages.ParishNotificationEndDateRequired)
                .Must((input, endDate) => endDate is null || input.StartDate is null || endDate.Value.Date >= input.StartDate.Value.Date).WithMessage(DioceseMessages.ParishNotificationEndBeforeStart)
                .Must(endDate => endDate is null || endDate.Value.Date >= DateTime.Today).WithMessage(DioceseMessages.ParishNotificationAlreadyExpired);
            RuleFor(input => input.ToStaff).Must((input, toStaff) => toStaff || input.ToAdministrators).WithMessage(DioceseMessages.ParishNotificationRecipientsRequired);
            RuleFor(input => input.Scope).IsInEnum().WithMessage(DioceseMessages.ParishNotificationScopeInvalid);
            RuleFor(input => input.VicariateId).NotNull().WithMessage(DioceseMessages.VicariateIdRequired).GreaterThan(0).WithMessage(DioceseMessages.VicariateIdRequired).When(input => input.Scope == ParishNotificationScope.Vicariate);
            RuleFor(input => input.ParishIds).NotNull().WithMessage(DioceseMessages.ParishNotificationParishesRequired).Must(ids => ids.Count > 0).WithMessage(DioceseMessages.ParishNotificationParishesRequired)
                .Must(ids => ids.Count <= ParishNotificationLimits.MaxParishes).WithMessage(DioceseMessages.ParishNotificationParishesTooMany).When(input => input.Scope == ParishNotificationScope.ChosenParishes);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishNotificationCancelDTO (cancel): the identifier.
    /// </summary>
    public class ParishNotificationCancelDTOValidator: AbstractValidator<ParishNotificationCancelDTO>
    {
        /// <summary>
        /// Declares the rule of the cancel body.
        /// </summary>
        public ParishNotificationCancelDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.ParishNotificationIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishNotificationQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class ParishNotificationQueryDTOValidator: AbstractValidator<ParishNotificationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ParishNotificationQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }
}
