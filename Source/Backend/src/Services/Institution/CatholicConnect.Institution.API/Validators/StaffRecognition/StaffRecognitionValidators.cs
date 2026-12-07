namespace CatholicConnect.Institution.API.Validators.StaffRecognition
{
    /// <summary>
    /// FluentValidation validator for StaffRecognitionFieldsDTO: the title is required and at most 150 characters, who gave it at most 150, the date required and not in the
    /// future (UTC date), the milestone 5, 10 or 25 when given and the note at most 500.
    /// </summary>
    public class StaffRecognitionFieldsDTOValidator: AbstractValidator<StaffRecognitionFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the fields.
        /// </summary>
        public StaffRecognitionFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(StaffTrackingMessages.TitleRequired).MaximumLength(StaffTrackingLimits.TitleMaxLength).WithMessage(StaffTrackingMessages.TitleTooLong);
            RuleFor(input => input.AwardedBy).MaximumLength(StaffTrackingLimits.AwardedByMaxLength).WithMessage(StaffTrackingMessages.AwardedByTooLong);
            RuleFor(input => input.AwardedOn).NotNull().WithMessage(StaffTrackingMessages.AwardedOnRequired).Must(value => value!.Value.Date <= DateTime.UtcNow.Date).WithMessage(StaffTrackingMessages.AwardedOnFuture);
            RuleFor(input => input.MilestoneYears).Must(value => value is StaffTrackingLimits.Milestone5 or StaffTrackingLimits.Milestone10 or StaffTrackingLimits.Milestone25).WithMessage(StaffTrackingMessages.MilestoneInvalid).When(input => input.MilestoneYears.HasValue);
            RuleFor(input => input.Note).MaximumLength(StaffTrackingLimits.NotesMaxLength).WithMessage(StaffTrackingMessages.NoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffRecognitionDTO (a new award): a staff row and the fields.
    /// </summary>
    public class StaffRecognitionDTOValidator: AbstractValidator<StaffRecognitionDTO>
    {
        /// <summary>
        /// Declares the rules of the add.
        /// </summary>
        public StaffRecognitionDTOValidator()
        {
            RuleFor(input => input.StaffId).GreaterThan(0).WithMessage(StaffTrackingMessages.StaffRequired);
            Include(new StaffRecognitionFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffRecognitionUpdateDTO (an existing award): the award and the fields.
    /// </summary>
    public class StaffRecognitionUpdateDTOValidator: AbstractValidator<StaffRecognitionUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the update.
        /// </summary>
        public StaffRecognitionUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(StaffTrackingMessages.RecordRequired);
            Include(new StaffRecognitionFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffRecognitionQueryDTO: the shared paging rules, a staff row and a sort column of the whitelist (title, awardedOn).
    /// </summary>
    public class StaffRecognitionQueryDTOValidator: AbstractValidator<StaffRecognitionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public StaffRecognitionQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.StaffId).GreaterThan(0).WithMessage(StaffTrackingMessages.StaffRequired);
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StaffTrackingLimits.SortByTitle or StaffTrackingLimits.SortByAwardedOn).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
