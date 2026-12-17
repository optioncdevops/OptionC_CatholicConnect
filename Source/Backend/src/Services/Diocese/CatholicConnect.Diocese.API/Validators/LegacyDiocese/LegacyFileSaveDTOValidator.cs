namespace CatholicConnect.Diocese.API.Validators.LegacyDiocese
{
    /// <summary>
    /// FluentValidation validator for LegacyFileSaveDTO (the multipart body of the legacy FileLibrary/SaveFile) in the Diocese microservice. An add
    /// (Id empty or 0) needs exactly one file of an allowed type (LegacyDioceseWriteLimits.FileExtensions), of at most 5 MB, whose stored name (the
    /// name without spaces, as the legacy save keeps it) fits FilePath varchar(100); an edit may not send more than one (the legacy save ignores it).
    /// Title 1 to 50 characters; description at most 2000; start and end dates required, valid, end not before start; Target Schools one of
    /// LegacyDioceseWriteLimits.FileTargetSchools and Target Audience one of FileTargetAudiences (the legacy procedure stores any other value);
    /// Is Available true or false when sent.
    /// </summary>
    public class LegacyFileSaveDTOValidator: AbstractValidator<LegacyFileSaveDTO>
    {
        /// <summary>
        /// Initializes the rules of the file body.
        /// </summary>
        public LegacyFileSaveDTOValidator()
        {
            RuleFor(input => input.Id).Must(id => string.IsNullOrWhiteSpace(id) || (ConversionHelper.TryToWholeNumber(id, out long value) && value is >= 0 and <= int.MaxValue)).WithMessage(LegacyDioceseMessages.FileIdInvalid);
            RuleFor(input => input.FileCount).LessThanOrEqualTo(1).WithMessage(LegacyDioceseMessages.FileTooMany);
            When(input => ConversionHelper.ToInt64(input.Id) == 0, () =>
            {
                RuleFor(input => input.FileName).Cascade(CascadeMode.Stop).Must((input, name) => input.FileCount > 0 && input.FileLength > 0 && !string.IsNullOrWhiteSpace(name)).WithMessage(LegacyDioceseMessages.FileRequired)
                    .Must(name => LegacyDioceseWriteLimits.FileExtensions.Contains(Path.GetExtension(name!).TrimStart('.'))).WithMessage(LegacyDioceseMessages.FileTypeNotAllowed)
                    .Must(name => name!.Trim().Replace(" ", string.Empty, StringComparison.Ordinal).Length <= LegacyDioceseWriteLimits.FileNameMaxLength).WithMessage(LegacyDioceseMessages.FileNameTooLong);
                RuleFor(input => input.FileLength).LessThanOrEqualTo(LegacyDioceseWriteLimits.FileMaxSizeBytes).WithMessage(LegacyDioceseMessages.FileTooLarge);
            });
            RuleFor(input => input.Title).Cascade(CascadeMode.Stop).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(LegacyDioceseMessages.FileTitleRequired).Must(title => title!.Trim().Length <= LegacyDioceseWriteLimits.FileTitleMaxLength).WithMessage(LegacyDioceseMessages.FileTitleTooLong);
            RuleFor(input => input.Description).Must(description => (description ?? string.Empty).Trim().Length <= LegacyDioceseWriteLimits.FileDescriptionMaxLength).WithMessage(LegacyDioceseMessages.FileDescriptionTooLong);
            RuleFor(input => input.StartDate).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(LegacyDioceseMessages.FileStartDateRequired).Must(date => ConversionHelper.ToDateTimeNull(date) is not null).WithMessage(LegacyDioceseMessages.FileStartDateInvalid);
            RuleFor(input => input.EndDate).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(LegacyDioceseMessages.FileEndDateRequired).Must(date => ConversionHelper.ToDateTimeNull(date) is not null).WithMessage(LegacyDioceseMessages.FileEndDateInvalid)
                .Must((input, date) => ConversionHelper.ToDateTimeNull(input.StartDate) is not DateTime start || ConversionHelper.ToDateTimeNull(date)!.Value.Date >= start.Date).WithMessage(LegacyDioceseMessages.FileEndDateBeforeStart);
            RuleFor(input => input.TargetSchools).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(LegacyDioceseMessages.FileTargetSchoolsRequired).Must(value => ConversionHelper.TryToWholeNumber(value, out long number) && LegacyDioceseWriteLimits.FileTargetSchools.Contains(number)).WithMessage(LegacyDioceseMessages.FileTargetSchoolsInvalid);
            RuleFor(input => input.TargetAudience).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(LegacyDioceseMessages.FileTargetAudienceRequired).Must(value => ConversionHelper.TryToWholeNumber(value, out long number) && LegacyDioceseWriteLimits.FileTargetAudiences.Contains(number)).WithMessage(LegacyDioceseMessages.FileTargetAudienceInvalid);
            RuleFor(input => input.IsAvailable).Must(flag => string.IsNullOrWhiteSpace(flag) || ConversionHelper.TryToFlag(flag, out _)).WithMessage(LegacyDioceseMessages.FileIsAvailableInvalid);
        }
    }
}
