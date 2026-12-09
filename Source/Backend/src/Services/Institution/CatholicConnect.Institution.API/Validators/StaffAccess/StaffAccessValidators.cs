namespace CatholicConnect.Institution.API.Validators.StaffAccess
{
    /// <summary>
    /// FluentValidation validator for StaffAccessQueryDTO: the staff row.
    /// </summary>
    public class StaffAccessQueryDTOValidator: AbstractValidator<StaffAccessQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Access tab query.
        /// </summary>
        public StaffAccessQueryDTOValidator()
        {
            RuleFor(input => input.StaffId).GreaterThan(0).WithMessage(StaffMessages.StaffRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffAccessDTO: the staff row and, per feature, a feature id and an access of None, View or Manage.
    /// </summary>
    public class StaffAccessDTOValidator: AbstractValidator<StaffAccessDTO>
    {
        /// <summary>
        /// Declares the rules of the Access tab save.
        /// </summary>
        public StaffAccessDTOValidator()
        {
            RuleFor(input => input.StaffId).GreaterThan(0).WithMessage(StaffMessages.StaffRequired);
            RuleFor(input => input.Features).NotNull().WithMessage(StaffMessages.FeatureRequired);
            RuleForEach(input => input.Features).ChildRules(item =>
            {
                item.RuleFor(feature => feature.FeatureId).GreaterThan(0).WithMessage(StaffMessages.FeatureRequired);
                item.RuleFor(feature => feature.AccessLevel).InclusiveBetween((int)StaffAccessLevel.None, (int)StaffAccessLevel.Manage).WithMessage(StaffMessages.AccessLevelInvalid);
            });
        }
    }
}
