namespace CatholicConnect.Donor.API.Validators.Donor
{
    /// <summary>
    /// FluentValidation validator for DonorDTO in the Donor microservice.
    /// Rules are added per property; it runs before the controller action.
    /// </summary>
    public class DonorDTOValidator: AbstractValidator<DonorDTO>
    {
    }
}
