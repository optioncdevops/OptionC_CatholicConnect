namespace CatholicConnect.Donor.API.Validators.Feedback
{
    /// <summary>
    /// FluentValidation validator for FeedbackOrganizationKeyDTO (the Events select): a positive organisation when given. That the organisation is
    /// one of the donor's is checked by the procedure; an Admin's value is ignored.
    /// </summary>
    public class FeedbackOrganizationKeyDTOValidator: AbstractValidator<FeedbackOrganizationKeyDTO>
    {
        /// <summary>
        /// Declares the rule of the Events select.
        /// </summary>
        public FeedbackOrganizationKeyDTOValidator()
        {
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.FeedbackOrganizationRequired).When(input => input.OrganizationId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for FeedbackDTO, the server's rule set (the legacy checked only "required" in the browser and truncated at 500):
    /// the organisation; an optional positive event; the type 1 to 3; the text 1 to 500 characters.
    /// </summary>
    public class FeedbackDTOValidator: AbstractValidator<FeedbackDTO>
    {
        /// <summary>
        /// Declares the rules of a feedback save.
        /// </summary>
        public FeedbackDTOValidator()
        {
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.FeedbackOrganizationRequired);
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.FeedbackEventInvalid).When(input => input.EventId.HasValue);
            RuleFor(input => input.FeedbackTypeId).InclusiveBetween(FeedbackLimits.TypeMin, FeedbackLimits.TypeMax).WithMessage(DonorMessages.FeedbackTypeInvalid);
            RuleFor(input => input.Feedback).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(DonorMessages.FeedbackRequired).Must(text => text.Trim().Length <= FeedbackLimits.TextMaxLength).WithMessage(DonorMessages.FeedbackTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MyFeedbackQueryDTO: the paging rules and a positive organisation when given.
    /// </summary>
    public class MyFeedbackQueryDTOValidator: AbstractValidator<MyFeedbackQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the donor's feedback list.
        /// </summary>
        public MyFeedbackQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.FeedbackOrganizationRequired).When(input => input.OrganizationId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for FeedbackFilterQueryDTO (the Admin's filters): the paging rules; positive donor and event ids when given; a
    /// type 1 to 3 when given; an end date not before the start date (legacy "End Date can not be less than Start Date.", browser only).
    /// </summary>
    public class FeedbackFilterQueryDTOValidator: AbstractValidator<FeedbackFilterQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Admin's feedback filters.
        /// </summary>
        public FeedbackFilterQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.DonorId).GreaterThan(0).WithMessage(DonorMessages.FeedbackDonorInvalid).When(input => input.DonorId.HasValue);
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.FeedbackEventInvalid).When(input => input.EventId.HasValue);
            RuleFor(input => input.FeedbackTypeId).InclusiveBetween(FeedbackLimits.TypeMin, FeedbackLimits.TypeMax).WithMessage(DonorMessages.FeedbackTypeInvalid).When(input => input.FeedbackTypeId.HasValue);
            RuleFor(input => input.EndDate).Must((input, end) => end!.Value.Date >= input.StartDate!.Value.Date).WithMessage(DonorMessages.FeedbackEndDateBeforeStart).When(input => input.StartDate.HasValue && input.EndDate.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for FeedbackReplyDTO: the feedback and a reply of 1 to 500 characters (legacy: required in the browser only).
    /// </summary>
    public class FeedbackReplyDTOValidator: AbstractValidator<FeedbackReplyDTO>
    {
        /// <summary>
        /// Declares the rules of a reply.
        /// </summary>
        public FeedbackReplyDTOValidator()
        {
            RuleFor(input => input.FeedbackId).GreaterThan(0).WithMessage(DonorMessages.FeedbackSelectRequired);
            RuleFor(input => input.Response).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(DonorMessages.FeedbackReplyRequired).Must(text => text.Trim().Length <= FeedbackLimits.ReplyMaxLength).WithMessage(DonorMessages.FeedbackReplyTooLong);
        }
    }
}
