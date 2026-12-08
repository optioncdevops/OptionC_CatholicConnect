namespace CatholicConnect.Seminary.API.Validators.Seminary
{
    /// <summary>
    /// FluentValidation validator for SeminaryDTO in the Seminary microservice.
    /// Rules are added per property; it runs before the controller action.
    /// </summary>
    public class SeminaryDTOValidator: AbstractValidator<SeminaryDTO>
    {
    }
}
