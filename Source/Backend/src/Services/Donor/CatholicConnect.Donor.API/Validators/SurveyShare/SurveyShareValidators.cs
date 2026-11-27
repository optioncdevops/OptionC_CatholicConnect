namespace CatholicConnect.Donor.API.Validators.SurveyShare
{
    /// <summary>
    /// FluentValidation validator for SurveySharePickerQueryDTO: the paging rules and a positive survey.
    /// </summary>
    public class SurveySharePickerQueryDTOValidator: AbstractValidator<SurveySharePickerQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Send Survey pickers.
        /// </summary>
        public SurveySharePickerQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SurveyId).GreaterThan(0).WithMessage(DonorMessages.SurveySelectRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for SurveyShareDTO: a positive survey; at least one donor or group; at most 100 distinct positive donors and
    /// 50 distinct positive groups. That they belong to the organisation is checked by the procedure.
    /// </summary>
    public class SurveyShareDTOValidator: AbstractValidator<SurveyShareDTO>
    {
        /// <summary>
        /// Declares the rules of Send Survey.
        /// </summary>
        public SurveyShareDTOValidator()
        {
            RuleFor(input => input.SurveyId).GreaterThan(0).WithMessage(DonorMessages.SurveySelectRequired);
            RuleFor(input => input).Must(input => (input.DonorIds?.Count ?? 0) + (input.GroupIds?.Count ?? 0) > 0).WithName(nameof(SurveyShareDTO.DonorIds)).WithMessage(DonorMessages.SurveyShareRecipientsRequired);
            RuleFor(input => input.DonorIds).Cascade(CascadeMode.Stop).Must(ids => ids.Count <= SurveyLimits.ShareDonorsMax).WithMessage(DonorMessages.SurveyShareDonorsTooMany).Must(ids => ids.Distinct().Count() == ids.Count).WithMessage(DonorMessages.SurveyShareDonorDuplicate).Must(ids => ids.TrueForAll(id => id > 0)).WithMessage(DonorMessages.FeedbackDonorInvalid).When(input => input.DonorIds is not null);
            RuleFor(input => input.GroupIds).Cascade(CascadeMode.Stop).Must(ids => ids.Count <= SurveyLimits.ShareGroupsMax).WithMessage(DonorMessages.SurveyShareGroupsTooMany).Must(ids => ids.Distinct().Count() == ids.Count).WithMessage(DonorMessages.ShareGroupsDuplicate).Must(ids => ids.TrueForAll(id => id > 0)).WithMessage(DonorMessages.ShareGroupsRange).When(input => input.GroupIds is not null);
        }
    }
}
