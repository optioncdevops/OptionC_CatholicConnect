namespace CatholicConnect.Parish.API.Validators.Prayer
{
    /// <summary>
    /// FluentValidation validator for ReadingPlanItemDTO: the plan and the position are positive numbers.
    /// </summary>
    public class ReadingPlanItemDTOValidator: AbstractValidator<ReadingPlanItemDTO>
    {
        /// <summary>
        /// Declares the rules of the passage body.
        /// </summary>
        public ReadingPlanItemDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.ReadingPlanInvalid);
            RuleFor(input => input.Position).GreaterThan(0).WithMessage(ParishMessages.ReadingPositionInvalid);
        }
    }
}
