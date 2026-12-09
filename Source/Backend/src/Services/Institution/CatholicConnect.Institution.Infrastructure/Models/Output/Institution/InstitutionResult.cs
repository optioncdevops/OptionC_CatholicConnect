namespace CatholicConnect.Institution.Infrastructure.Models.Output.Institution
{
    /// <summary>
    /// The institution of the token as the Institution Profile page shows it (Institution.usp_InstitutionProfile_Manage ActionId 1, first result set): the owner fields, read only
    /// in the portal (IN22), with their names, and the institution's own fields. The stored logo name is never returned; HasLogo says whether GetInstitutionLogo has an image.
    /// </summary>
    public class InstitutionResult
    {
        /// <summary>Gets or sets the institution identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name (owner field).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner's code, or null (owner field).</summary>
        public string? Code { get; set; }

        /// <summary>Gets or sets the type (owner field).</summary>
        public int InstitutionTypeId { get; set; }

        /// <summary>Gets or sets the name of the type.</summary>
        public string InstitutionTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind of owner: 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic (owner field).</summary>
        public int SponsorKind { get; set; }

        /// <summary>Gets or sets the name of the owner.</summary>
        public string OwnerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the diocese (owner field).</summary>
        public int DioceseId { get; set; }

        /// <summary>Gets or sets the name of the diocese.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the parish the institution lies in, or null (owner field).</summary>
        public int? LocatedInParishId { get; set; }

        /// <summary>Gets or sets the name of the parish it lies in, or null.</summary>
        public string? LocatedInParishName { get; set; }

        /// <summary>Gets or sets the bishop's recognition date of an independent Catholic institution, or null (owner field).</summary>
        public DateTime? CatholicRecognitionOn { get; set; }

        /// <summary>Gets or sets the date of establishment, or null (owner field).</summary>
        public DateTime? EstablishedOn { get; set; }

        /// <summary>Gets or sets the closing date, or null (owner field).</summary>
        public DateTime? ClosedOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the institution is active (owner field).</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the first address line, or null.</summary>
        public string? AddressLine1 { get; set; }

        /// <summary>Gets or sets the second address line, or null.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city, or null.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state, or null.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the name of the state, or null.</summary>
        public string? StateName { get; set; }

        /// <summary>Gets or sets the zip code, or null.</summary>
        public string? ZipCode { get; set; }

        /// <summary>Gets or sets the country, or null.</summary>
        public int? CountryId { get; set; }

        /// <summary>Gets or sets the name of the country, or null.</summary>
        public string? CountryName { get; set; }

        /// <summary>Gets or sets the phone number, or null.</summary>
        public string? Phone { get; set; }

        /// <summary>Gets or sets the e-mail address, or null.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the website, or null.</summary>
        public string? Website { get; set; }

        /// <summary>Gets or sets the motto, or null.</summary>
        public string? Motto { get; set; }

        /// <summary>Gets or sets the vision statement, or null.</summary>
        public string? Vision { get; set; }

        /// <summary>Gets or sets the mission statement, or null.</summary>
        public string? Mission { get; set; }

        /// <summary>Gets or sets a value indicating whether a logo is stored.</summary>
        public bool HasLogo { get; set; }
    }

    /// <summary>
    /// An open supporting parish of the institution (IN12; Institution.usp_InstitutionProfile_Manage ActionId 1, second result set), read only in the portal.
    /// </summary>
    public class SupportingParishResult
    {
        /// <summary>Gets or sets the parish identifier.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the name of the parish.</summary>
        public string ParishName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date the support started.</summary>
        public DateTime StartedOn { get; set; }
    }

    /// <summary>
    /// The answer of InstitutionController.GetInstitutionProfile: the institution and its supporting parishes in one call.
    /// </summary>
    public class InstitutionDetailResult
    {
        /// <summary>Gets or sets the institution.</summary>
        public InstitutionResult Institution { get; set; } = new();

        /// <summary>Gets or sets the open supporting parishes, name order.</summary>
        public List<SupportingParishResult> SupportingParishes { get; set; } = [];
    }

    /// <summary>
    /// An active country of the profile form (Institution.usp_InstitutionProfile_Manage ActionId 3, first result set).
    /// </summary>
    public class CountryOptionResult
    {
        /// <summary>Gets or sets the country identifier.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the country name.</summary>
        public string CountryName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the country has states (a state is then required).</summary>
        public bool HasStates { get; set; }
    }

    /// <summary>
    /// An active state of the profile form (Institution.usp_InstitutionProfile_Manage ActionId 3, second result set).
    /// </summary>
    public class StateOptionResult
    {
        /// <summary>Gets or sets the state identifier.</summary>
        public int StateId { get; set; }

        /// <summary>Gets or sets the country of the state.</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the state name.</summary>
        public string StateName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of InstitutionController.GetInstitutionOptions: the countries and the states of the profile form in one call.
    /// </summary>
    public class InstitutionOptionsResult
    {
        /// <summary>Gets or sets the active countries, name order.</summary>
        public List<CountryOptionResult> Countries { get; set; } = [];

        /// <summary>Gets or sets the active states, name order.</summary>
        public List<StateOptionResult> States { get; set; } = [];
    }

    /// <summary>
    /// The answer of Institution.usp_InstitutionProfile_Manage ActionId 2 (update): the outcome and the logo file that was replaced or removed (for the service to delete).
    /// </summary>
    public class InstitutionSaveResult
    {
        /// <summary>Gets or sets the outcome (InstitutionProfileOutcome).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the stored name of the replaced or removed logo, or null when the logo was kept.</summary>
        public string? PreviousLogoFileName { get; set; }
    }
}
