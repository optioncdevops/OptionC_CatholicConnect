namespace CatholicConnect.Parish.Infrastructure.Models.Output.PersonSearch
{
    /// <summary>
    /// One person of the picker (Parish.usp_Person_Search): the identifier, the name and a detail that tells two people of the same name apart (the member code
    /// or the e-mail).
    /// </summary>
    public class PersonSearchResult
    {
        /// <summary>Gets or sets the identifier of the person of the searched kind.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name ("Last, First").</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the member code or the e-mail, or null.</summary>
        public string? Detail { get; set; }
    }
}
