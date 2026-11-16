namespace CatholicConnect.Diocese.API.Validators.Authentication
{
    /// <summary>
    /// FluentValidation validator for ConsumeLoginTransferDTO in the Diocese microservice: the transfer id must not be empty.
    /// Whether the transfer exists, is unused, unexpired and for this portal is decided in the database, with one answer for every failure.
    /// </summary>
    public class ConsumeLoginTransferDTOValidator: AbstractValidator<ConsumeLoginTransferDTO>
    {
        /// <summary>
        /// Initializes the rules of the sign-in-as body.
        /// </summary>
        public ConsumeLoginTransferDTOValidator()
        {
            RuleFor(input => input.TransferId).NotEmpty().WithMessage(DioceseMessages.TransferIdRequired);
        }
    }
}
