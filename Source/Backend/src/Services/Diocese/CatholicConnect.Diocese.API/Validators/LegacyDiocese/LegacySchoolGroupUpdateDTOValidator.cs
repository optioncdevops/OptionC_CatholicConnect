namespace CatholicConnect.Diocese.API.Validators.LegacyDiocese
{
    /// <summary>
    /// FluentValidation validator for LegacySchoolGroupUpdateDTO (the body of the legacy SchoolGroup/UpdateSchoolGroup) in the Diocese microservice:
    /// the rules of LegacySchoolGroupSaveDTOValidator and a group id above zero.
    /// </summary>
    public class LegacySchoolGroupUpdateDTOValidator: AbstractValidator<LegacySchoolGroupUpdateDTO>
    {
        /// <summary>
        /// Initializes the rules of the school group update body.
        /// </summary>
        public LegacySchoolGroupUpdateDTOValidator()
        {
            Include(new LegacySchoolGroupSaveDTOValidator());
            RuleFor(input => input.SchoolGroupId).GreaterThan(0).WithMessage(LegacyDioceseMessages.SchoolGroupIdRequired);
        }
    }
}
