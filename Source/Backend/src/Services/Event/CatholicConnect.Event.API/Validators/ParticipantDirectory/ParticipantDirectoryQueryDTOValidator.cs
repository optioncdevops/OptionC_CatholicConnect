namespace CatholicConnect.Event.API.Validators.ParticipantDirectory
{
    /// <summary>
    /// FluentValidation validator for ParticipantDirectoryQueryDTO (the Participants list): the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class ParticipantDirectoryQueryDTOValidator: AbstractValidator<ParticipantDirectoryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ParticipantDirectoryQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }
}
