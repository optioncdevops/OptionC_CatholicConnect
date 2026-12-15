namespace CatholicConnect.Parish.Infrastructure.Models.Input.Registration
{
    /// <summary>
    /// What an online registration is (Parish.Registration.Kind).
    /// </summary>
    public enum RegistrationKind: byte
    {
        /// <summary>A family with its members.</summary>
        Family = 1,

        /// <summary>One member who joins a family the approver chooses, or becomes a one-person family when the approver chooses none (P61).</summary>
        Member = 2
    }

    /// <summary>
    /// The state of an online registration (Parish.Registration.Status).
    /// </summary>
    public enum RegistrationState: byte
    {
        /// <summary>Waiting for a decision.</summary>
        Submitted = 1,

        /// <summary>Approved: the family or the member exists.</summary>
        Approved = 2,

        /// <summary>Rejected.</summary>
        Rejected = 3
    }

    /// <summary>
    /// Input DTO of the public family registration: the registration key of the parish's link, the contact columns of the family and its people (at least one,
    /// at most fifty, at most one head). Bound from the JSON body of PublicRegistrationController.RegisterFamily. No code, mission parish, status or sign-in data:
    /// the parish gives them after the approval.
    /// </summary>
    public class PublicFamilyRegistrationDTO: FamilyContactDTO
    {
        /// <summary>Gets or sets the registration key of the parish (the public link).</summary>
        public Guid Key { get; set; }

        /// <summary>Gets or sets the people of the family.</summary>
        public List<FamilyMemberProfileDTO> Members { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of the public member registration: the registration key of the parish's link, the profile of the person (the e-mail is required, so the parish
    /// can answer), the person's own physical address (IPhysicalAddressDTO, used when the approval makes a one-person family, P61) and the study level, program,
    /// occupation and annual income of the legacy form (P62). Bound from the JSON body of PublicRegistrationController.RegisterMember.
    /// </summary>
    public class PublicMemberRegistrationDTO: FamilyMemberProfileDTO, IPhysicalAddressDTO
    {
        /// <summary>Gets or sets the registration key of the parish (the public link).</summary>
        public Guid Key { get; set; }

        /// <summary>Gets or sets the first line of the person's physical address (required).</summary>
        public string AddressLine1 { get; set; } = string.Empty;

        /// <summary>Gets or sets the second line of the person's physical address.</summary>
        public string? AddressLine2 { get; set; }

        /// <summary>Gets or sets the city of the person's physical address (required).</summary>
        public string City { get; set; } = string.Empty;

        /// <summary>Gets or sets the state of the person's physical address (dbo.State.Id); required when the country has states.</summary>
        public int? StateId { get; set; }

        /// <summary>Gets or sets the zip code of the person's physical address (required; the United States format for that country).</summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>Gets or sets the country of the person's physical address (dbo.Country.Id, required).</summary>
        public int CountryId { get; set; }

        /// <summary>Gets or sets the study level (Parish.StudyLevel.Id of the parish), or null.</summary>
        public int? StudyLevelId { get; set; }

        /// <summary>Gets or sets the program (Parish.Program.Id of the parish, of the study level when both are given), or null.</summary>
        public int? ProgramId { get; set; }

        /// <summary>Gets or sets the occupation (Parish.Occupation.Id of the parish), or null.</summary>
        public int? OccupationId { get; set; }

        /// <summary>Gets or sets the annual income (0 or more), or null.</summary>
        public decimal? AnnualIncome { get; set; }
    }

    /// <summary>
    /// Query of the online registrations of the parish: the shared paging, the search (prefix of the name or the e-mail), the sort (submittedAt, the default and
    /// the newest first, or name) and the optional kind and status. Bound from the query string of RegistrationController.GetRegistrations.
    /// </summary>
    public class RegistrationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the kind (1 family, 2 member), or null for both.</summary>
        public byte? Kind { get; set; }

        /// <summary>Gets or sets the status (1 submitted, 2 approved, 3 rejected), or null for every status.</summary>
        public byte? Status { get; set; }
    }

    /// <summary>
    /// Query of the family picker of a member registration: the shared paging and the search (prefix of the family name or code). Bound from the query string of
    /// RegistrationController.SearchRegistrationFamilies.
    /// </summary>
    public class RegistrationFamilyQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Input DTO of the approval of a registration: the registration and, for a member registration, the family the member joins (optional: without it the
    /// approval makes a one-person family named after the member, P61). Bound from the JSON body of RegistrationController.ApproveRegistration.
    /// </summary>
    public class RegistrationApproveDTO
    {
        /// <summary>Gets or sets the identifier of the registration.</summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the family a member registration joins (Parish.Family.Id), or null to make a one-person family from the member's own name, contacts and
        /// address (P61; a registration sent without an address then needs a family); ignored for a family registration.
        /// </summary>
        public int? FamilyId { get; set; }
    }

    /// <summary>
    /// Input DTO of the rejection of a registration: the registration and the reason (required). Bound from the JSON body of RegistrationController.RejectRegistration.
    /// </summary>
    public class RegistrationRejectDTO
    {
        /// <summary>Gets or sets the identifier of the registration.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the reason of the rejection.</summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO of the Enable Registration Link switch of New Registrations (owner request 2026-12-11: saved on every toggle, no Save button). Bound from the
    /// JSON body of RegistrationController.SetRegistrationLink.
    /// </summary>
    public class RegistrationLinkDTO
    {
        /// <summary>Gets or sets a value indicating whether the parish accepts online registrations (required: a body without it is refused, never read as off).</summary>
        public bool? IsOpen { get; set; }
    }
}
