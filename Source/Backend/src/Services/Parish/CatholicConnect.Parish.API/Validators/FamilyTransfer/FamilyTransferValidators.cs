namespace CatholicConnect.Parish.API.Validators.FamilyTransfer
{
    /// <summary>
    /// FluentValidation validator for FamilyTransferDTO (the Transfer Family dialog): the family, the target parish and the pastor's feedback. Whether the
    /// target belongs to the diocese and the codes are free in it are business rules of the procedure.
    /// </summary>
    public class FamilyTransferDTOValidator: AbstractValidator<FamilyTransferDTO>
    {
        /// <summary>
        /// Declares the rules of the dialog.
        /// </summary>
        public FamilyTransferDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FamilyId).GreaterThan(0).WithMessage(ParishMessages.FamilyInvalid);
            RuleFor(input => input.ToParishId).GreaterThan(0).WithMessage(ParishMessages.TransferParishRequired);
            RuleFor(input => input.ToMissionParishId).GreaterThan(0).WithMessage(ParishMessages.ParishSelectionInvalid).When(input => input.ToMissionParishId is not null);
            RuleFor(input => input.PastorFeedback).NotEmpty().WithMessage(ParishMessages.PastorFeedbackRequired).MaximumLength(FamilyLimits.PastorFeedbackMaxLength).WithMessage(ParishMessages.PastorFeedbackTooLong);
        }
    }
}
