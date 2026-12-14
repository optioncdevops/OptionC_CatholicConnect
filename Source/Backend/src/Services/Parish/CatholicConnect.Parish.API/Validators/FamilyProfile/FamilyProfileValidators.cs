namespace CatholicConnect.Parish.API.Validators.FamilyProfile
{
    /// <summary>
    /// FluentValidation validator for FamilyProfileUpdateDTO (the Edit Family Info dialog of the Family Profile, script 885): the rules of FamilyAddressDTOValidator,
    /// the same as the family form without the name. Whether the caller may change the family, whether a state belongs to its country and whether the e-mail is
    /// free are business rules of the procedure.
    /// </summary>
    public class FamilyProfileUpdateDTOValidator: AbstractValidator<FamilyProfileUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Family Info dialog.
        /// </summary>
        public FamilyProfileUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new FamilyAddressDTOValidator());
        }
    }
}
