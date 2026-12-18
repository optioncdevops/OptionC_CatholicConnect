namespace CatholicConnect.Parish.API.Validators.MassRequest
{
    /// <summary>
    /// FluentValidation validator for MassRequestBaseDTO: the legacy form rules (Request By, Requested By for a family or member request, the visitor's names,
    /// e-mail and mobile, the intention, the first choice date, the second choice date after the first) and the column sizes of script 149. Whether the church,
    /// the member and the family belong to the parish, the duplicate date and the role 10 requester are rules of the procedure.
    /// </summary>
    public class MassRequestBaseDTOValidator: AbstractValidator<MassRequestBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the add and update forms.
        /// </summary>
        public MassRequestBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.RequesterKind).IsInEnum().WithMessage(ParishMessages.MassRequestKindInvalid);
            RuleFor(input => input.ChurchId).GreaterThan(0).WithMessage(ParishMessages.MassRequestChurchInvalid).When(input => input.ChurchId is not null);
            RuleFor(input => input.MemberId).NotNull().WithMessage(ParishMessages.MassRequestMemberRequired).GreaterThan(0).WithMessage(ParishMessages.MassRequestMemberRequired)
                .When(input => input.RequesterKind is MassRequestKind.Family or MassRequestKind.Member);
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(ParishMessages.FirstNameRequired).When(input => input.RequesterKind == MassRequestKind.Visitor);
            RuleFor(input => input.FirstName).MaximumLength(MassRequestLimits.NameMaxLength).WithMessage(ParishMessages.MassRequestFirstNameTooLong);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(ParishMessages.LastNameRequired).When(input => input.RequesterKind == MassRequestKind.Visitor);
            RuleFor(input => input.LastName).MaximumLength(MassRequestLimits.NameMaxLength).WithMessage(ParishMessages.MassRequestLastNameTooLong);
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishMessages.EmailRequired).When(input => input.RequesterKind == MassRequestKind.Visitor);
            RuleFor(input => input.Email).MaximumLength(MassRequestLimits.EmailMaxLength).WithMessage(ParishMessages.EmailTooLong).EmailAddress().WithMessage(ParishMessages.EmailInvalid)
                .When(input => !string.IsNullOrEmpty(input.Email));
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(ParishMessages.MobileRequired).When(input => input.RequesterKind == MassRequestKind.Visitor);
            RuleFor(input => input.Mobile).MaximumLength(MassRequestLimits.MobileMaxLength).WithMessage(ParishMessages.MobileInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.MobileInvalid)
                .Must(phone => phone is not null && phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.MobileInvalid).When(input => !string.IsNullOrEmpty(input.Mobile));
            RuleFor(input => input.DedicatedTo).MaximumLength(MassRequestLimits.DedicatedToMaxLength).WithMessage(ParishMessages.MassRequestDedicatedToTooLong);
            RuleFor(input => input.Intention).NotEmpty().WithMessage(ParishMessages.MassRequestIntentionRequired).MaximumLength(MassRequestLimits.IntentionMaxLength).WithMessage(ParishMessages.MassRequestIntentionTooLong);
            RuleFor(input => input.FirstChoiceDate).NotNull().WithMessage(ParishMessages.MassRequestFirstChoiceDateRequired);
            RuleFor(input => input.SecondChoiceDate).GreaterThan(input => input.FirstChoiceDate).WithMessage(ParishMessages.MassRequestSecondChoiceDateInvalid)
                .When(input => input.SecondChoiceDate is not null && input.FirstChoiceDate is not null);
            RuleFor(input => input.AdditionalInformation).MaximumLength(MassRequestLimits.AdditionalInformationMaxLength).WithMessage(ParishMessages.MassRequestAdditionalInformationTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MassRequestDTO (add): the shared rules, and a first choice date that is not in the past. The update does not have the date rule, so an
    /// older request whose date has passed can still be corrected. "Today" starts ParishPlaceLimits.EarliestUtcOffsetHours hours behind UTC, so no parish is refused its own day.
    /// </summary>
    public class MassRequestDTOValidator: AbstractValidator<MassRequestDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public MassRequestDTOValidator()
        {
            Include(new MassRequestBaseDTOValidator());
            RuleFor(input => input.FirstChoiceDate).GreaterThanOrEqualTo(_ => DateTime.UtcNow.AddHours(-ParishPlaceLimits.EarliestUtcOffsetHours).Date).WithMessage(ParishMessages.MassRequestFirstChoiceDatePast)
                .When(input => input.FirstChoiceDate is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for MassRequestUpdateDTO (update): the shared rules and a valid identifier.
    /// </summary>
    public class MassRequestUpdateDTOValidator: AbstractValidator<MassRequestUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the update form.
        /// </summary>
        public MassRequestUpdateDTOValidator()
        {
            Include(new MassRequestBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.MassRequestInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MassRequestDecisionDTO: a valid identifier (included by the approve and reject validators).
    /// </summary>
    public class MassRequestDecisionDTOValidator: AbstractValidator<MassRequestDecisionDTO>
    {
        /// <summary>
        /// Declares the rule of the request identifier.
        /// </summary>
        public MassRequestDecisionDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.MassRequestInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MassRequestApproveDTO: a valid identifier and the amount (required, zero or more, at most two decimals within decimal(18,2)).
    /// </summary>
    public class MassRequestApproveDTOValidator: AbstractValidator<MassRequestApproveDTO>
    {
        /// <summary>
        /// Declares the rules of the approval.
        /// </summary>
        public MassRequestApproveDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MassRequestDecisionDTOValidator());
            RuleFor(input => input.PaymentAmount).NotNull().WithMessage(ParishMessages.MassRequestAmountRequired)
                .GreaterThanOrEqualTo(0m).WithMessage(ParishMessages.MassRequestAmountInvalid)
                .PrecisionScale(MassRequestLimits.AmountPrecision, MassRequestLimits.AmountScale, true).WithMessage(ParishMessages.MassRequestAmountInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MassRequestRejectDTO: a valid identifier and the reason (required, at most 500 characters, the legacy dialog rule).
    /// </summary>
    public class MassRequestRejectDTOValidator: AbstractValidator<MassRequestRejectDTO>
    {
        /// <summary>
        /// Declares the rules of the rejection.
        /// </summary>
        public MassRequestRejectDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MassRequestDecisionDTOValidator());
            RuleFor(input => input.Reason).NotEmpty().WithMessage(ParishMessages.MassRequestReasonRequired).MaximumLength(MassRequestLimits.ReasonMaxLength).WithMessage(ParishMessages.MassRequestReasonTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MassRequestQueryDTO (the list and the report): the shared paging rules, a known status, a valid church and, when both are
    /// given, a last request date not before the first.
    /// </summary>
    public class MassRequestQueryDTOValidator: AbstractValidator<MassRequestQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list and report query.
        /// </summary>
        public MassRequestQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Status).IsInEnum().WithMessage(ParishMessages.MassRequestStatusInvalid).When(input => input.Status is not null);
            RuleFor(input => input.ChurchId).GreaterThan(0).WithMessage(ParishMessages.MassRequestChurchInvalid).When(input => input.ChurchId is not null);
            RuleFor(input => input.ToDate).GreaterThanOrEqualTo(input => input.FromDate).WithMessage(ParishMessages.DateToBeforeDateFrom).When(input => input.FromDate is not null && input.ToDate is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for MassRequestMemberQueryDTO: the shared paging rules.
    /// </summary>
    public class MassRequestMemberQueryDTOValidator: AbstractValidator<MassRequestMemberQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the member lookup query.
        /// </summary>
        public MassRequestMemberQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }
}
