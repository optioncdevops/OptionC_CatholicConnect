namespace CatholicConnect.Event.API.Validators.PublicEvent
{
    /// <summary>
    /// FluentValidation validator for PublicEventQueryDTO in the Event microservice: the shared paging and search rules (PagedQueryDTOValidator).
    /// </summary>
    public class PublicEventQueryDTOValidator: AbstractValidator<PublicEventQueryDTO>
    {
        /// <summary>
        /// Builds the paging and search rules of find events.
        /// </summary>
        public PublicEventQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }
}
