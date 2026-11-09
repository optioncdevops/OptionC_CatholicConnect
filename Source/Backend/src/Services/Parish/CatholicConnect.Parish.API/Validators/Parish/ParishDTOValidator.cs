namespace CatholicConnect.Parish.API.Validators.Parish
{
    /// <summary>
    /// FluentValidation validator for ParishDTO in the Parish microservice.
    /// Rules are added per property; it runs before the controller action.
    /// </summary>
    public class ParishDTOValidator: AbstractValidator<ParishDTO>
    {
    }
}
