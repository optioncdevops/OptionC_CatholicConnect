namespace CatholicConnect.Parish.Infrastructure.Models.Input.MyMinistry
{
    /// <summary>
    /// Query of the activities or the meetings of one of the signed-in user's ministries: the ministry and the shared paging, search (prefix of the title or the
    /// name) and sort (startsAt, the default latest first, and title for the activities or name for the meetings). Bound from the query string of
    /// MyMinistryController.GetMyMinistryActivities and GetMyMinistryMeetings.
    /// </summary>
    public class MyMinistryQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the ministry (a council, association or community the caller is an active member of).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the person picker of the member dialog opened from Groups: the ministry the office bearer edits, the kind of person, and the shared paging and
    /// search. Bound from the query string of MyMinistryController.SearchMyMinistryPeople.
    /// </summary>
    public class MyMinistryPeopleQueryDTO: PersonSearchQueryDTO
    {
        /// <summary>Gets or sets the ministry (a council, association or community the caller is an active office bearer of).</summary>
        public int MinistryId { get; set; }
    }
}
