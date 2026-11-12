namespace CatholicConnect.Parish.Infrastructure.Models.Input.InstitutionMember
{
    /// <summary>
    /// The columns every office bearer save sends (add and update): the kind of person, the person, the management role, the dates and the status. The narrowest
    /// base of the office bearer input DTOs.
    /// </summary>
    public class InstitutionMemberBaseDTO
    {
        /// <summary>Gets or sets the kind of person (InstitutionPersonType: 6 pastor, 8 religious man, 9 religious woman, 10 member).</summary>
        public int PersonType { get; set; }

        /// <summary>Gets or sets the person of that kind (Parish.Member.Id, dbo.UserDetails.Id or dbo.ReligiousPerson.Id).</summary>
        public int PersonId { get; set; }

        /// <summary>Gets or sets the office (dbo.ManagementRole.Id).</summary>
        public int ManagementRoleId { get; set; }

        /// <summary>Gets or sets the first day of the office (required, not before the establishment date, not in the future).</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the office, or null (not before Date From, not in the future).</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets a value indicating whether the office is active (legacy Status: Active / Inactive).</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Input DTO to add an office bearer to an institution of the signed-in user's parish. Bound from the JSON body of InstitutionMemberController.SaveInstitutionMember.
    /// </summary>
    public class InstitutionMemberDTO: InstitutionMemberBaseDTO
    {
        /// <summary>Gets or sets the institution (Parish.Institution.Id of the parish).</summary>
        public int InstitutionId { get; set; }
    }

    /// <summary>
    /// Input DTO to update an office bearer: the same columns plus the identifier (the institution is the row's and never changes). Bound from the JSON body of
    /// InstitutionMemberController.UpdateInstitutionMember.
    /// </summary>
    public class InstitutionMemberUpdateDTO: InstitutionMemberBaseDTO
    {
        /// <summary>Gets or sets the identifier of the office bearer row to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the person picker of the office bearer dialog: the kind of person, the paging and the search (prefix of the last or first name). Bound from the
    /// query string of InstitutionMemberController.SearchPeople.
    /// </summary>
    public class PersonSearchQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the kind of person to search (InstitutionPersonType).</summary>
        public int PersonType { get; set; }
    }
}
