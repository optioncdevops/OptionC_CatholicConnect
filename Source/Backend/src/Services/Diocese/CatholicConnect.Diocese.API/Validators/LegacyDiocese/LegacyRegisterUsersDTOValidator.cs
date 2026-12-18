namespace CatholicConnect.Diocese.API.Validators.LegacyDiocese
{
    /// <summary>
    /// FluentValidation validator for LegacyRegisterUsersDTO (the body of the legacy Training/RegisterUsers) in the Diocese microservice: an event id
    /// above zero; a user list of at most 1000 characters (the legacy @UsersList cuts silently beyond) made only of positive whole numbers
    /// separated by commas.
    /// </summary>
    public class LegacyRegisterUsersDTOValidator: AbstractValidator<LegacyRegisterUsersDTO>
    {
        /// <summary>
        /// Initializes the rules of the registration body.
        /// </summary>
        public LegacyRegisterUsersDTOValidator()
        {
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(LegacyDioceseMessages.TrainingEventRequired);
            RuleFor(input => input.UsersList).Cascade(CascadeMode.Stop).Must(list => !string.IsNullOrWhiteSpace(list)).WithMessage(LegacyDioceseMessages.TrainingUsersRequired)
                .MaximumLength(LegacyDioceseWriteLimits.TrainingUsersListMaxLength).WithMessage(LegacyDioceseMessages.TrainingUsersTooMany)
                .Must(list => list.Split(',').All(id => ConversionHelper.TryToWholeNumber(id, out long value) && value is > 0 and <= int.MaxValue)).WithMessage(LegacyDioceseMessages.TrainingUsersInvalid);
        }
    }
}
