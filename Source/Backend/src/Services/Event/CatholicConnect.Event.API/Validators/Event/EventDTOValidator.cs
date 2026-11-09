namespace CatholicConnect.Event.API.Validators.Event
{
    /// <summary>
    /// FluentValidation validator for EventDTO in the Event microservice.
    /// Rules are added per property; it runs before the controller action.
    /// </summary>
    public class EventDTOValidator: AbstractValidator<EventDTO>
    {
    }
}
