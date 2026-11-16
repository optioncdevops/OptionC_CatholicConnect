namespace CatholicConnect.Parish.Infrastructure.Models.Output.InstitutionMember
{
    /// <summary>
    /// One office bearer of an institution (Parish.usp_InstitutionMember_Manage ActionId 4 and 5): the person and role with their names, the dates and the status.
    /// </summary>
    public class InstitutionMemberResult
    {
        /// <summary>Gets or sets the identifier of the office bearer row.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the institution.</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the kind of person (6, 8, 9, 10).</summary>
        public int PersonType { get; set; }

        /// <summary>Gets or sets the name of the kind of person (the role name).</summary>
        public string PersonTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the person of that kind.</summary>
        public int PersonId { get; set; }

        /// <summary>Gets or sets the person's name ("Last, First").</summary>
        public string PersonName { get; set; } = string.Empty;

        /// <summary>Gets or sets the office.</summary>
        public int ManagementRoleId { get; set; }

        /// <summary>Gets or sets the office name.</summary>
        public string ManagementRoleName { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day of the office.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day of the office, or null.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets a value indicating whether the office is active.</summary>
        public bool IsActive { get; set; }
    }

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

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_InstitutionMember_Manage.
    /// </summary>
    public class InstitutionMemberSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or an InstitutionMemberSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_InstitutionMember_Manage (an add returns the new id when positive).
    /// </summary>
    public enum InstitutionMemberSaveStatus
    {
        /// <summary>The person already holds this office in the institution.</summary>
        RoleTaken = -99,

        /// <summary>Date To is before Date From.</summary>
        DateToBeforeDateFrom = -5,

        /// <summary>Date From is before the establishment date of the institution.</summary>
        DateFromBeforeEstablishment = -4,

        /// <summary>The management role is not valid.</summary>
        RoleInvalid = -3,

        /// <summary>The person is not of the kind in the parish (a pastor: in the diocese).</summary>
        PersonInvalid = -2,

        /// <summary>Not found (the institution or the row is not of the parish).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
