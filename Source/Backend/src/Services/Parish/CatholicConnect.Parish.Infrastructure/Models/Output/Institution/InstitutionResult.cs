namespace CatholicConnect.Parish.Infrastructure.Models.Output.Institution
{
    /// <summary>
    /// One row of the institution list (Parish.usp_Institution_Manage ActionId 5): the columns of the grid. The narrowest base of the institution results.
    /// </summary>
    public class InstitutionBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the code.</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the parish manages the institution.</summary>
        public bool IsManagedByParish { get; set; }

        /// <summary>Gets or sets the establishment date.</summary>
        public DateTime EstablishedOn { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the mobile number.</summary>
        public string Mobile { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the institution list with the number of its active office bearers.
    /// </summary>
    public class InstitutionListResult: InstitutionBaseResult
    {
        /// <summary>Gets or sets the number of active office bearers.</summary>
        public int ActiveMemberCount { get; set; }
    }

    /// <summary>
    /// One institution for the edit form (Parish.usp_Institution_Manage ActionId 4): every column with the state and country names.
    /// </summary>
    public class InstitutionResult: InstitutionBaseResult
    {
        /// <summary>Gets or sets the start date.</summary>
        public DateTime StartedOn { get; set; }

        /// <summary>Gets or sets the motto.</summary>
        public string? Motto { get; set; }

        /// <summary>Gets or sets the vision.</summary>
        public string? Vision { get; set; }

        /// <summary>Gets or sets the mission.</summary>
        public string? Mission { get; set; }

        /// <summary>Gets or sets address line 1.</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets address line 2.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the state.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the state name.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code.</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the country name.</summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the landline.</summary>
        public string? Landline { get; set; }

        /// <summary>Gets or sets the e-mail address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the website.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the notes.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The parish's own country and state: the defaults of a new institution form.
    /// </summary>
    public class InstitutionDefaultsResult
    {
        /// <summary>Gets or sets the country of the parish.</summary>
        public int? ParishCountryId { get; set; }

        /// <summary>Gets or sets the state of the parish.</summary>
        public int? ParishStateId { get; set; }
    }

    /// <summary>
    /// The lists of the institution form and of the office bearer dialog (Parish.usp_Institution_Manage ActionId 6).
    /// </summary>
    public class InstitutionOptionsResult
    {
        /// <summary>Gets or sets the active countries with HasStates.</summary>
        public List<ProfileCountryOptionResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the active states.</summary>
        public List<ProfileStateOptionResult> States { get; set; } = [];

        /// <summary>Gets or sets the management roles (Director, President, ...).</summary>
        public List<LookupResult> ManagementRoles { get; set; } = [];

        /// <summary>Gets or sets the kinds of person an office bearer can be (dbo.Role 10, 6, 8, 9).</summary>
        public List<LookupResult> PersonTypes { get; set; } = [];

        /// <summary>Gets or sets the parish's country and state.</summary>
        public InstitutionDefaultsResult Defaults { get; set; } = new();
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_Institution_Manage.
    /// </summary>
    public class InstitutionSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or an InstitutionSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_Institution_Manage (an add returns the new id when positive).
    /// </summary>
    public enum InstitutionSaveStatus
    {
        /// <summary>The code is used by another live institution of the parish.</summary>
        CodeExists = -99,

        /// <summary>The e-mail is used by another live institution of the parish.</summary>
        EmailExists = -97,

        /// <summary>The country has states and none was chosen.</summary>
        StateRequired = -8,

        /// <summary>The state does not belong to the country.</summary>
        StateNotInCountry = -6,

        /// <summary>Not found in the parish (or the parish is gone).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
