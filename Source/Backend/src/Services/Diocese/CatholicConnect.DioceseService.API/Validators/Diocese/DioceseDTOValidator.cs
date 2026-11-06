namespace CatholicConnect.Diocese.API.Validators.Diocese
{
    /// <summary>
    /// FluentValidation validator for DioceseDTO in the Diocese microservice.
    /// Rules are added per property; it runs before the controller action.
    /// </summary>
    public class DioceseDTOValidator: AbstractValidator<DioceseDTO>
    {
    }
}
