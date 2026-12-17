namespace CatholicConnect.Diocese.API.Validators.LegacyDiocese
{
    /// <summary>
    /// FluentValidation validator for LegacySchoolGroupSaveDTO (the body of the legacy SchoolGroup/InsertSchoolGroup) in the Diocese microservice: a
    /// name of 1 to 50 characters after trimming; at least one school; at most LegacyDioceseWriteLimits.SchoolGroupIdsMaxCount schools and members,
    /// so each joined id list fits the legacy varchar(8000); every id a positive whole number; no id twice (the legacy primary keys fail on a
    /// repeated or non-numeric id with a 500).
    /// </summary>
    public class LegacySchoolGroupSaveDTOValidator: AbstractValidator<LegacySchoolGroupSaveDTO>
    {
        /// <summary>
        /// Initializes the rules of the school group body.
        /// </summary>
        public LegacySchoolGroupSaveDTOValidator()
        {
            RuleFor(input => input.Name).Cascade(CascadeMode.Stop).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(LegacyDioceseMessages.SchoolGroupNameRequired).Must(name => name!.Trim().Length <= LegacyDioceseWriteLimits.SchoolGroupNameMaxLength).WithMessage(LegacyDioceseMessages.SchoolGroupNameTooLong);
            RuleFor(input => input.Schools).Cascade(CascadeMode.Stop).Must(ids => ids is { Count: > 0 }).WithMessage(LegacyDioceseMessages.SchoolGroupSchoolsRequired).Must(ids => ids!.Count <= LegacyDioceseWriteLimits.SchoolGroupIdsMaxCount).WithMessage(LegacyDioceseMessages.SchoolGroupSchoolsTooMany)
                .Must(ids => ids!.TrueForAll(id => ConversionHelper.TryToWholeNumber(id, out long value) && value is > 0 and <= int.MaxValue)).WithMessage(LegacyDioceseMessages.SchoolGroupSchoolInvalid)
                .Must(ids => ids!.Select(id => ConversionHelper.ToInt64(id)).Distinct().Count() == ids!.Count).WithMessage(LegacyDioceseMessages.SchoolGroupSchoolDuplicate);
            RuleFor(input => input.Members).Cascade(CascadeMode.Stop).Must(ids => (ids?.Count ?? 0) <= LegacyDioceseWriteLimits.SchoolGroupIdsMaxCount).WithMessage(LegacyDioceseMessages.SchoolGroupMembersTooMany)
                .Must(ids => ids is null || ids.TrueForAll(id => ConversionHelper.TryToWholeNumber(id, out long value) && value is > 0 and <= int.MaxValue)).WithMessage(LegacyDioceseMessages.SchoolGroupMemberInvalid)
                .Must(ids => ids is null || ids.Select(id => ConversionHelper.ToInt64(id)).Distinct().Count() == ids.Count).WithMessage(LegacyDioceseMessages.SchoolGroupMemberDuplicate);
        }
    }
}
